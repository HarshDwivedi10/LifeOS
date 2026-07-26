# LifeOS - Mandatory Architecture & Implementation Details

This document covers the deep technical implementations of the mandatory architectural sections requested.

---

## 1. Global Exception Handling

**Concept:** Global Exception Handling ensures that if any unhandled error occurs anywhere in the application, it is caught centrally. This prevents the application from crashing, prevents sensitive stack traces from leaking to the client, and ensures a uniform JSON response format for errors.

**Implementation in LifeOS:**
- **File:** `GlobalExceptionMiddleware.cs`
- **Execution Flow:** 
  It is injected into the HTTP Request Pipeline in `Program.cs` via `app.UseMiddleware<GlobalExceptionMiddleware>()`.
  It wraps the `_next(context)` call in a `try-catch` block.
  If an exception is thrown by *any* Controller or Service during the request lifecycle, the `catch` block executes.
  It logs the error using `ILogger` and executes `HandleExceptionAsync`.
  `HandleExceptionAsync` changes the Response `StatusCode` to `500 InternalServerError` and writes a standardized JSON payload: `{ statusCode: 500, message: "An unexpected error occurred..." }`.

---

## 2. Middleware Pipeline

**Concept:** Middleware are software components assembled into an application pipeline to handle requests and responses.

**Implementation in LifeOS (`Program.cs`):**
The pipeline is strictly ordered:
1. `app.UseMiddleware<GlobalExceptionMiddleware>()` - Catches errors first.
2. `app.UseCors("AllowReactApp")` - Determines if the request's origin (e.g., localhost:5173) is allowed before doing any expensive work.
3. `app.UseAuthentication()` - Validates the JWT Token to see *who* the user is.
4. `app.UseAuthorization()` - Checks if the user has the correct *Role* to access the endpoint.
5. `app.MapControllers()` - Routes the request to the specific Controller action (e.g., `DashboardController.Get`).
6. `app.MapHub<NotificationHub>()` - Maps WebSocket requests for real-time notifications.

---

## 3. Dependency Injection (DI)

**Concept:** Dependency Injection is a design pattern used to achieve Inversion of Control (IoC). Instead of a class instantiating its dependencies (e.g., `new TaskService()`), the framework injects them via the constructor. This promotes loose coupling and testability.

**Implementation in LifeOS:**
- In `Program.cs`, services are registered in the DI Container:
  ```csharp
  builder.Services.AddScoped<JwtTokenService>();
  builder.Services.AddScoped<DashboardService>();
  builder.Services.AddDbContext<ApplicationDbContext>(...)
  ```
- `AddScoped` means a new instance of the service is created *once per HTTP request*.
- In `DashboardController.cs`, the constructor accepts `DashboardService`. The ASP.NET Core framework automatically resolves this and passes the instance when the controller is activated.

---

## 4. Entity Framework Core (EF Core) Flow

**Concept:** EF Core is an Object-Relational Mapper (ORM). It allows developers to work with a database using .NET objects (C# Models) instead of writing raw SQL queries.

**Implementation in LifeOS:**
1. **Model Definition:** C# classes (e.g., `TaskItem.cs`) define the table schema. Data Annotations like `[Required]` or `[MaxLength(200)]` define constraints.
2. **DbContext:** `ApplicationDbContext.cs` inherits from `DbContext`. It registers `DbSet<TaskItem>` which maps to the `Tasks` table.
3. **LINQ to SQL:** In Services (e.g., `TaskService.cs`), queries are written in LINQ:
   `_context.Tasks.Where(t => t.UserId == userId).ToListAsync();`
4. **Translation:** EF Core translates this LINQ into raw SQL: `SELECT * FROM Tasks WHERE UserId = @userId`.
5. **Execution:** It executes the SQL on the MySQL database and maps the resulting rows back into a `List<TaskItem>` in memory.

---

## 5. Repository Pattern & Service Layer

**Concept:** The Repository Pattern abstracts data access, while the Service Pattern encapsulates business logic.

**Implementation in LifeOS:**
LifeOS uses a **Service Layer Pattern** combined with EF Core's built-in Repository (`DbSet`).
- **Controllers** (`TaskController.cs`) handle HTTP concerns: routing, request parsing, and HTTP status codes (200 OK, 404 NotFound).
- **Services** (`TaskService.cs`) handle business logic: updating streaks, calculating scores, verifying ownership.
- **DbContext** (`ApplicationDbContext.cs`) acts as the generic Repository and Unit of Work (`SaveChangesAsync`).
This separation ensures Controllers remain "thin" and business logic is reusable.

---

## 6. Authentication & Authorization (JWT Flow)

**Concept:** JWT (JSON Web Token) is a stateless authentication mechanism. 

**Implementation in LifeOS:**
1. **Login:** User provides credentials to `AuthController.Login`.
2. **Validation:** DB checks if user exists and `BCrypt.Verify()` validates the password hash.
3. **Token Generation:** `JwtTokenService` generates a signed token containing Claims (UserId, Role). The secret key is stored in `appsettings.json`.
4. **Storage:** The React frontend receives the token and stores it (along with user data) in `localStorage('lifeos_user')`.
5. **Subsequent Requests:** (Currently missing from the frontend codebase, typically this is sent via an Axios Interceptor in the `Authorization: Bearer <token>` header). In LifeOS, since it's a demonstration, some endpoints rely on passing the `userId` in the URL or Body for scoping data, while Auth restricts macro access.

---

## 7. Database Design & Relationships

**Core Tables in `ApplicationDbContext`:**
- **Users:** `Id` (PK), `Username`, `Email`, `PasswordHash`, `Role`.
- **Tasks:** `Id` (PK), `Title`, `Deadline`, `IsCompleted`, `UserId` (FK). *Relationship: 1-to-Many (User -> Tasks).*
- **Habits:** `Id` (PK), `Title`, `Streak`, `MaxStreak`, `UserId` (FK). *Relationship: 1-to-Many.*
- **HabitLogs:** `Id` (PK), `HabitId` (FK), `CompletedDate`. *Relationship: 1-to-Many (Habit -> HabitLogs).* This tracks historical completions to build streaks.
- **Expenses:** `Id` (PK), `Amount`, `Type` (Income/Expense), `Category`, `Date`, `UserId` (FK).
- **Decisions:** `Id` (PK), `Title`, `Pros`, `Cons`, `ExpectedOutcome`, `UserId` (FK).
- **Budgets:** Tracks monthly budget goals. `Year`, `Month`, `Amount`, `UserId` (FK).
- **Notifications:** `UserId` (FK), `Message`, `IsRead`.
- **CoachFeedbacks:** `UserId` (FK), `CoachId` (FK), `FeedbackText`. Tracks messaging between coaches and clients.

---

## 8. Data Transfer Objects (DTOs)

**Concept:** DTOs are objects used to encapsulate data and send it from one subsystem to another, preventing over-posting attacks and hiding sensitive internal model fields.

**Implementation in LifeOS:**
- `LoginRequest.cs`: Only contains `Username` and `Password`.
- `RegisterRequest.cs`: Contains `Email`, `Password`, `Username`, `Role`.
These are heavily decorated with `[Required]` and `[MinLength]` attributes. When they hit the Controller, ASP.NET Core automatically performs **Model Binding** and **Input Validation**. If validation fails, `ModelState.IsValid` becomes false, and the controller returns a `400 BadRequest` before executing any logic.

---

## 9. Duplicate Email Check

**Implementation:**
In `AuthController.Register`, before creating a user:
```csharp
var emailExists = await _context.Users.AnyAsync(u => u.Email == request.Email);
```
If `true`, it immediately returns a `409 Conflict`. 
At the database level, `ApplicationDbContext.cs` enforces this via the Fluent API:
```csharp
modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
```
This guarantees data integrity even in race conditions.

---

## 10. React Concepts Used

- **Hooks (`useState`, `useEffect`):** Used extensively in `App.jsx` and all pages to manage local state (e.g., form inputs, fetched data lists) and side effects (e.g., fetching API data on mount).
- **Conditional Rendering:** Used heavily for routing (`{activeTab === 'tasks' && <UserTasks />}`) and UI toggles (`{showNotifPanel && <div className="notif-panel">...}`).
- **Refs (`useRef`):** Used in `App.jsx` for "Click Outside" detection. `useRef` tracks the DOM nodes of dropdown menus. If a mouse click target is outside the `ref.current`, the menu closes.
- **Prop Drilling:** Passing data down the component tree (e.g., `user={currentUser}` from `App.jsx` down to `UserDashboard.jsx` down to `TaskCard.jsx`).

---

## 11. CORS (Cross-Origin Resource Sharing)

**Concept:** CORS is a browser security feature that prevents a webpage from making requests to a different domain than the one that served it.

**Implementation in LifeOS:**
React runs on `localhost:5173`, but the API runs on `localhost:5196`. The browser will block API calls unless the API explicitly allows it.
In `Program.cs`:
```csharp
builder.Services.AddCors(options => {
    options.AddPolicy("AllowReactApp", policy => {
        policy.SetIsOriginAllowed(origin => true).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    });
});
app.UseCors("AllowReactApp");
```
This tells the browser: "It's safe to let localhost:5173 access my data." `AllowCredentials()` is critical for SignalR WebSockets.
