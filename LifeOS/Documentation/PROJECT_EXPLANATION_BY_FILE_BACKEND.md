# LifeOS - Explanation By File (Backend - .NET)

This document provides a deep, file-by-file breakdown of the `.NET Web API` backend.

---

## 1. Root & Configuration

### `Program.cs`
**Purpose:** The entry point of the application. It configures the WebApplicationBuilder, registers dependencies into the DI container, configures the HTTP request pipeline, and starts the server.
**Execution Flow:** Called when the application process starts. It sequentially sets up CORS, Database Connections, JWT Authentication, Swagger (OpenAPI), SignalR WebSockets, and Global Middleware. Before `app.Run()`, it executes a Database Seeding script to populate default data.
**Detailed Explanation:**
- **Services:** `builder.Services.AddScoped<JwtTokenService>()` - Registers services so they can be injected into Controllers.
- **Middleware:** `app.UseMiddleware<GlobalExceptionMiddleware>()` - Ensures all errors are caught and formatted as JSON.
- **Why used:** Required by modern ASP.NET Core as the singular startup script. If removed or misconfigured, the app will fail to start or reject API calls (due to missing CORS/Auth).

### `appsettings.json` / `appsettings.Development.json`
**Purpose:** Stores application configuration values safely outside the codebase (often replaced by environment variables in production).
**Execution Flow:** Read by `Program.cs` using `builder.Configuration`.
**Detailed Explanation:** Contains the `DefaultConnection` (MySQL connection string) and `JwtSettings` (SecretKey, Issuer, Audience, Expiry). 

### `LifeOS.API.csproj`
**Purpose:** The MSBuild project file.
**Execution Flow:** Read by the compiler (`dotnet build` or `dotnet run`) to determine target frameworks (e.g., `net8.0`), implicit usings, nullability settings, and all NuGet package dependencies (e.g., `Microsoft.EntityFrameworkCore.Tools`, `Pomelo.EntityFrameworkCore.MySql`, `BCrypt.Net-Next`).

---

## 2. Data Layer

### `ApplicationDbContext.cs`
**Purpose:** Acts as the bridge between the C# Models and the MySQL database.
**Execution Flow:** Inherits from `DbContext`. Injected into Services. When a Service queries `_context.Tasks`, this class translates it into SQL.
**Detailed Explanation:**
- Contains `DbSet<User>`, `DbSet<TaskItem>`, etc.
- **`OnModelCreating` Method:** Uses the Fluent API to enforce constraints (e.g., `modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique()`).
- **Seeding:** Also inside `OnModelCreating`, uses `HasData` to generate thousands of lines of seed data (users, habits, logs, expenses) so the dashboard isn't empty upon fresh install.

### `DbSeeder.cs`
**Purpose:** A utility to ensure the database schema is created and seeded.
**Execution Flow:** Called once in `Program.cs` immediately after `builder.Build()`.
**Detailed Explanation:** Runs `context.Database.EnsureCreated()`. Alternatively, it could run `context.Database.Migrate()` if using Migrations.

---

## 3. Models (Entities)

### `User.cs`
**Purpose:** Represents a registered user. Maps to `Users` table.
**Detailed Explanation:** Uses `[Required]`, `[EmailAddress]` attributes for EF Core validation. Stores `PasswordHash` (BCrypt). Contains a `Role` string (User, Coach, Admin).

### `TaskItem.cs`
**Purpose:** Represents a To-Do item. Maps to `Tasks` table.
**Detailed Explanation:** Contains `Title`, `Deadline`, `Priority`, and `IsCompleted`. Links back to the user via `UserId`. Contains a boolean `ReminderSent` to track if the background job has already pinged the user.

### `Habit.cs` & `HabitLog.cs`
**Purpose:** Represents habits and their completion history.
**Detailed Explanation:** `Habit.cs` stores the `Title`, current `Streak`, and `MaxStreak`. `HabitLog.cs` stores every single date the habit was checked off. `HabitService` cross-references these two tables to dynamically calculate weekly completion maps.

### `Expense.cs` & `Budget.cs`
**Purpose:** Represents financial transactions and monthly goals.
**Detailed Explanation:** Uses `[Column(TypeName = "decimal(18, 2)")]` to ensure SQL Server/MySQL stores currency without floating-point precision errors.

### `Decision.cs`
**Purpose:** Represents mental model outcomes.
**Detailed Explanation:** Stores `Pros`, `Cons`, `ExpectedOutcome`, `ActualOutcome`, and `LessonsLearned` as large text fields.

### `Notification.cs`
**Purpose:** Represents system alerts and coach messages.
**Detailed Explanation:** Tracks `Message`, `IsRead`, and `Type` (e.g., CoachFeedback, General).

---

## 4. DTOs (Data Transfer Objects)

### `Auth` DTOs (`LoginRequest.cs`, `RegisterRequest.cs`, `ForgotPasswordRequest.cs`, `AdminAuthRequests.cs`)
**Purpose:** Strictly defines what JSON payload the client can send to the API endpoints.
**Execution Flow:** Used as parameters in `AuthController`.
**Detailed Explanation:** Uses Data Annotations (`[Required]`, `[MinLength(6)]`). If the client sends `"password": "123"`, ASP.NET Core catches it before it even hits the controller logic and returns a `400 Bad Request` because of the `MinLength(6)` rule. Prevents over-posting (where a user might maliciously pass `"Role": "Admin"` into a model if we bound directly to `User.cs`).

---

## 5. Controllers (API Endpoints)

### `AuthController.cs`
**Purpose:** Handles all identity operations.
**Execution Flow:** Called by Frontend (`AuthPage.jsx`).
**Detailed Explanation:** 
- `Register`: Checks for duplicate email -> Hashes password via BCrypt -> Saves User -> Seeds default tasks/habits for the new user.
- `Login`: Finds user -> Verifies BCrypt hash -> Calls `JwtTokenService` -> Returns Token.
- `ForgotPassword`: Verifies `SecurityAnswerHash` against the provided answer. If valid, hashes new password and saves.
- Also contains Admin routes: `GetUsers`, `ApproveCoach`, `AssignUser`.

### `DashboardController.cs`
**Purpose:** Provides aggregated data for the main overview.
**Execution Flow:** Routes `GET /api/Dashboard/user/{userId}` to `_dashboardService.GetDashboardSummaryAsync`.

### `TaskController.cs`, `HabitController.cs`, `ExpenseController.cs`, `DecisionController.cs`
**Purpose:** Standard RESTful endpoints.
**Execution Flow:** Maps HTTP Verbs (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`) to corresponding Service layer methods.
**Detailed Explanation:** Controllers are kept extremely thin. They inject their respective service, pass the data, and return `Ok()` or `NotFound()`.

---

## 6. Services (Business Logic)

### `DashboardService.cs`
**Purpose:** Aggregates, calculates, and generates insights.
**Execution Flow:** Pulls data from `Tasks`, `Habits`, `HabitLogs`, `Expenses` simultaneously.
**Calculations & Formulas:**
- **Habit Score:** `(totalLogs / (totalHabits * activeDays)) * 100`
- **Task Score:** Weight-based depending on completion speed.
- **Financial Score:** `(Savings / Income) * 100`
- **Overall Score:** Average of the three.
**Why it matters:** If removed, the dashboard will fail to load, removing the core value proposition of LifeOS (unified tracking).

### `TaskService.cs`
**Purpose:** Handles Task CRUD.
**Execution Flow:** Maps inputs to `TaskItem` object.
**Detailed Explanation:** When updating a task (`UpdateTaskAsync`), it explicitly checks if `IsCompleted` changed. If it did, it sets `CompletedAt = DateTime.UtcNow`. If `Deadline` changed, it resets `ReminderSent = false`.

### `HabitService.cs`
**Purpose:** Handles Habit logic and Streaks.
**Detailed Explanation:** `ToggleLogAsync` contains the core algorithm for Streaks. If you uncheck a habit, it decrements the streak. If you check it, it checks if a log exists for *yesterday*. If yes, `Streak++`. If no, `Streak = 1`.

### `ExpenseService.cs`
**Purpose:** Financial calculations.
**Detailed Explanation:** `GetSummaryAsync` uses `GroupBy` to aggregate expenses by Category for the donut chart. It also calculates a trailing 6-month array for the bar charts.

### `JwtTokenService.cs`
**Purpose:** Generates secure access tokens.
**Detailed Explanation:** Uses `JwtSecurityTokenHandler` and `SymmetricSecurityKey`. The secret key must be large enough (32+ bytes) for HMAC-SHA256.

### `DeadlineReminderService.cs` (Background Service)
**Purpose:** Real-time push notifications.
**Execution Flow:** Runs continuously in a background thread via `IHostedService`. 
**Detailed Explanation:** Uses `Task.Delay(TimeSpan.FromMinutes(1))` to poll the DB every 60 seconds. Checks for tasks due in <= 30 mins. Pushes a message via SignalR to the client so the UI instantly updates without a page refresh.

---

## 7. Hubs & Middleware

### `NotificationHub.cs`
**Purpose:** Manages WebSocket connections via SignalR.
**Detailed Explanation:** Contains `JoinUserGroup(string userId)`. When a client connects, they are placed in a group matching their ID. This allows `DeadlineReminderService` to send a notification only to the specific user instead of broadcasting to everyone.

### `GlobalExceptionMiddleware.cs`
**Purpose:** Intercepts unhandled errors. (Detailed in Mandatory Sections doc).
