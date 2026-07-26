# LifeOS - End-to-End Execution Flow (By Page)

This document provides a deep, technical, step-by-step execution flow for every page in the LifeOS application.

---

## 1. Authentication Page (`AuthPage.jsx`)

### Purpose
Handles user login, registration, and password recovery. 

### User Journey
User lands on the app. If no valid user is found in `localStorage('lifeos_user')`, the `App.jsx` conditionally renders the `<AuthPage />`. The user can choose to Login, Register, or reset their password via Forgot Password.

### Complete Execution Flow: Login

**User Action:** User enters Email/Username and Password, clicks "Login"
↓
**Frontend (`AuthPage.jsx`):** 
`handleLogin` function is triggered.
It prevents default form submission and validates inputs (checking for empty fields).
If valid, it sends a `POST` request to the backend.
↓
**API Call:**
- **HTTP Method:** `POST`
- **Endpoint:** `http://localhost:5196/api/Auth/login`
- **Request Body (JSON):** `{"username": "john@lifeos.com", "password": "user123"}`
↓
**Backend Controller (`AuthController.cs`):**
The `Login` method receives the `LoginRequest` DTO.
It validates the `ModelState`.
↓
**Database Query (`ApplicationDbContext.cs`):**
Entity Framework Core translates the LINQ query: 
`_context.Users.SingleOrDefaultAsync(u => u.Email == request.Username || u.Username == request.Username)`
It accesses the `Users` table and retrieves the user record.
↓
**Validation & Verification:**
- Checks if the user exists. If not, returns `401 Unauthorized`.
- Uses `BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)` to check the password.
- *(Fallback Mechanism)*: If the password hash fails parsing (e.g., plain text seeded password), it checks for plain text equality, hashes it with BCrypt, updates the DB, and logs them in.
↓
**Service Layer (`JwtTokenService.cs`):**
If valid, it calls `_jwtTokenService.GenerateToken(user)`.
This creates a JWT using `SymmetricSecurityKey` with HMAC-SHA256, embedding claims (`Sub`, `Email`, `Role`, `Jti`).
↓
**Final Response:**
Returns `200 OK` with JSON:
`{ "message": "Login successful.", "token": "ey...", "user": { "id": 1, "email": "...", "username": "...", "role": "User" } }`
↓
**Frontend Updates (`AuthPage.jsx` → `App.jsx`):**
`AuthPage` receives the response, calls `onLoginSuccess(user)`.
`App.jsx` stores the user in `localStorage` (`lifeos_user`), updates `currentUser` state.
`App.jsx` establishes the SignalR WebSocket connection.
↓
**UI Refresh:**
React re-renders `App.jsx`, unmounts `<AuthPage />` and mounts `<UserDashboard />` (or whichever `activeTab` is saved in `localStorage`).

---

## 2. Dashboard Page (`UserDashboard.jsx`)

### Purpose
Provides a bird's-eye view of the user's life: task statistics, habit streaks, financial health, and an overall LifeOS score.

### User Journey
After login, the user lands here. They see greeting messages, dynamic insights (e.g., "⚠️ You have 2 overdue tasks"), and four main summary cards (Overall Score, Tasks, Habits, Finance).

### Complete Execution Flow: Loading Dashboard

**User Action:** User navigates to Dashboard tab.
↓
**Frontend (`UserDashboard.jsx`):**
`useEffect` hook triggers `fetchDashboardData()`.
↓
**API Call:**
- **HTTP Method:** `GET`
- **Endpoint:** `http://localhost:5196/api/Dashboard/user/1`
↓
**Backend Controller (`DashboardController.cs`):**
`GetDashboardData(int userId)` is invoked.
It immediately calls the Service layer.
↓
**Service Layer (`DashboardService.cs`):**
This is the most calculation-heavy service.
It fetches data from multiple tables simultaneously:
1. `Users` table for `CreatedAt` (used for active days).
2. `Tasks` table for total, completed, pending, and overdue tasks.
3. `Habits` & `HabitLogs` tables to calculate total habits, best streak, and today's completion count.
4. `Expenses` table to sum `Income`, `Expense`, `Savings`, `Investment`.
↓
**Calculations & Formulas (`DashboardService.cs`):**
- **Habit Score:** `(totalLogsCount / (totalHabits * activeDays)) * 100` (Max 100).
- **Task Score:** Evaluated Tasks only (completed or past deadline). `+10` points for completion > 4hrs before deadline, `+7` points for > 30mins, `+5` points for exact completion, `+3` points for late completion. Total points / max possible points * 100.
- **Financial Score (Savings Ratio):** `((totalIncome - totalExpense) / totalIncome) * 100`.
- **Overall Score:** `(HabitScore + TaskScore + FinancialScore) / 3`.
↓
**Final Response:**
Returns complex JSON containing `taskStats`, `upcomingTasks`, `habitStats`, `financeStats`, `scores`, and `insights`.
↓
**Frontend Updates (`UserDashboard.jsx`):**
Updates `dashboardData` state.
Renders sub-components: `<GreetingSection />`, `<OverallScoreCard />`, `<TaskCard />`, `<HabitTrackerCard />`, `<ExpenseCard />`.
↓
**UI Refresh:**
The dashboard populates with real-time statistics and colorful charts.

---

## 3. Tasks Page (`UserTasks.jsx`)

### Purpose
Manage the daily to-do list. Allows creating, completing, updating, deleting tasks, and running a focus timer.

### User Journey
User views the task list (sorted by incomplete first, then by deadline). User can filter tasks by category or priority, toggle completion, or start a Pomodoro timer for a specific task.

### Complete Execution Flow: Create Task

**User Action:** User fills out the task form in `<TaskSidebar />` and clicks "Add Task".
↓
**Frontend (`TaskSidebar.jsx` → `UserTasks.jsx`):**
`handleAddTask` prevents default, validates inputs.
Sends `POST` request.
↓
**API Call:**
- **HTTP Method:** `POST`
- **Endpoint:** `http://localhost:5196/api/Task`
- **Request Body:** `{"title": "Read Book", "deadline": "2026-07-01...", "priority": "High", "userId": 1, ...}`
↓
**Backend Controller (`TaskController.cs`):**
`CreateTask` method receives `TaskItem` model.
Calls `_taskService.CreateTaskAsync(task)`.
↓
**Service Layer (`TaskService.cs`):**
Sets `ReminderSent = false`.
↓
**Database Execution (`ApplicationDbContext.cs`):**
`_context.Tasks.Add(task); await _context.SaveChangesAsync();`
Inserts record into `Tasks` table.
↓
**Final Response:**
Returns `200 OK` with the created task object (including generated `Id`).
↓
**Frontend Updates (`UserTasks.jsx`):**
Calls `fetchTasks()` to reload the list or appends the new task to state.
Shows success toast via `react-hot-toast`.
↓
**UI Refresh:**
The new task appears in the middle list, sorted appropriately.

### Background Execution: Deadline Reminders
**File Involved:** `DeadlineReminderService.cs`
- This is an `IHostedService` (Background Service) registered in `Program.cs`.
- **Execution Flow:** Runs every 1 minute.
- Queries the `Tasks` table for incomplete tasks where `Deadline <= DateTime.UtcNow.AddMinutes(30)` and `ReminderSent == false`.
- If found, it creates a `Notification` in the database.
- It then uses SignalR (`IHubContext<NotificationHub>`) to push a real-time web socket message to the specific `UserId`.
- Marks `ReminderSent = true` and saves to DB.
- **Frontend Effect:** The `App.jsx` SignalR listener receives it, increments the red bell counter, and shows the notification.

---

## 4. Habits Page (`UserHabits.jsx`)

### Purpose
Track daily habits and build streaks. Gamifies consistency.

### Complete Execution Flow: Toggle Habit Completion

**User Action:** User clicks the checkmark icon on a habit for today.
↓
**Frontend (`UserHabits.jsx`):**
`handleToggleHabit` is triggered.
Sends a `PATCH` request.
↓
**API Call:**
- **HTTP Method:** `PATCH`
- **Endpoint:** `http://localhost:5196/api/Habit/{id}/toggle-log`
↓
**Backend Controller (`HabitController.cs`):**
Calls `_habitService.ToggleLogAsync(id)`.
↓
**Service Layer (`HabitService.cs`):**
This function handles complex logic:
1. Queries `Habits` table for the specific habit.
2. Queries `HabitLogs` table to see if a log exists for `DateTime.UtcNow.Date`.
3. **If Log Exists (Unchecking):** Deletes the log from `HabitLogs`. Decrements the `Streak` on `Habits` table.
4. **If Log Does Not Exist (Checking):** Creates a new `HabitLog` for today. Queries `HabitLogs` to check if a log exists for *yesterday*. 
   - If yes, increments `Streak`.
   - If no, sets `Streak = 1` (streak broken, started fresh).
5. Updates `MaxStreak` if `Streak > MaxStreak`.
↓
**Database Execution:**
`await _context.SaveChangesAsync()` updates both `Habits` and `HabitLogs` tables in a single transaction.
↓
**Final Response:**
Returns the updated Habit stats (`Streak`, `MaxStreak`, `IsCompletedToday`).
↓
**Frontend Updates:**
Updates the specific habit in the React state. Shows a success toast if checked. UI immediately reflects the new streak and green checkmark.

---

## 5. Finance Page (`UserFinance.jsx`)

### Purpose
Manage income, expenses, savings, investments, and track monthly budgets.

### Complete Execution Flow: Fetching Financial Summary & Chart

**User Action:** User visits the Finance tab.
↓
**Frontend (`UserFinance.jsx`):**
`fetchSummary` is called.
↓
**API Call:**
- **HTTP Method:** `GET`
- **Endpoint:** `http://localhost:5196/api/Expense/summary/{userId}`
↓
**Backend Controller (`ExpenseController.cs`):**
Calls `_expenseService.GetSummaryAsync(userId)`.
↓
**Service Layer (`ExpenseService.cs`):**
Queries `Expenses` table.
- Sums up all amounts grouped by `Type` (`Income`, `Expense`, `Savings`, `Investment`).
- Calculates `NetBalance = TotalIncome - TotalExpense - TotalSavings - TotalInvestment`.
- Uses LINQ `GroupBy` to aggregate expenses by `Category` (e.g., Food, Travel) for the donut chart.
- Calculates a 6-month historical trend by filtering dates `>= DateTime.UtcNow.AddMonths(-6)`, grouping by Year and Month.
↓
**Final Response:**
JSON containing `totalIncome`, `categoryBreakdown`, and `monthlyTrends`.
↓
**Frontend Updates:**
Passes `categoryBreakdown` into the `<DonutChart />` component.
The donut chart dynamically renders SVG circles with `strokeDasharray` calculated based on percentage of total expenses.

---

## 6. Decisions Page (`UserDecisions.jsx`)

### Purpose
Mental models for difficult choices (Pros/Cons, Decision Matrix, 5 Whys, SWOT, 10-10-10).

### Complete Execution Flow: Saving a Decision Model

**User Action:** User uses the "Decision Matrix Tool", fills out criteria, evaluates options, and clicks "Save to Journal".
↓
**Frontend (`DecisionMatrixTool.jsx` → `UserDecisions.jsx`):**
The tool aggregates the resulting scores into text strings (e.g., `ExpectedOutcome` = "Option A scored highest...").
Triggers `onSave` callback.
↓
**API Call:**
- **HTTP Method:** `POST`
- **Endpoint:** `http://localhost:5196/api/Decision`
- **Request Body:** Contains the textual breakdown of the decision matrix.
↓
**Backend Controller & Service (`DecisionController.cs` & `DecisionService.cs`):**
Saves the `Decision` model to the `Decisions` database table. 
All mental models are normalized into the unified `Decision` schema (Title, Pros, Cons, ExpectedOutcome, Category).
↓
**Final Response:**
Returns created decision.
↓
**Frontend Updates:**
Decision is added to the Decision Journal feed on the right side of the page.

---

## 7. URL and Routing Explanation

### Why is the URL always `http://localhost:5173/`?

**Explanation:**
The LifeOS application does **NOT** use a traditional URL-based routing library like `react-router-dom` (e.g., `BrowserRouter`, `HashRouter`, or `MemoryRouter`). 

Instead, it implements **State-Based Navigation (Conditional Rendering)**.

**Detailed Breakdown:**
In `App.jsx`, there is a React state variable:
```javascript
const [activeTab, setActiveTab] = useState(() => {
  return localStorage.getItem('lifeos_active_tab') || 'dashboard';
});
```

The Navigation buttons in the Sidebar simply update this state:
```javascript
<button onClick={() => setActiveTab('habits')}>Habits</button>
```

And the main content area uses conditional rendering to mount the correct component:
```javascript
{activeTab === 'dashboard' && <UserDashboard />}
{activeTab === 'tasks' && <UserTasks />}
{activeTab === 'habits' && <UserHabits />}
```

**Why it behaves this way:**
1. **Speed & State Preservation:** Since it's just a state flip, switching pages is instantaneous. 
2. **Local Storage Persistence:** By saving `activeTab` to `localStorage` inside a `useEffect`, the app "remembers" where the user was if they refresh the browser, simulating routing without touching the browser's History API.
3. **Simplicity:** For highly dashboard-centric web apps, state-based tabs avoid the overhead of complex routing configurations.

**How to change it (If desired):**
To make URLs reflect the page (e.g., `/dashboard`, `/habits`), you would need to:
1. `npm install react-router-dom`
2. Wrap `<App />` in a `<BrowserRouter>` inside `main.jsx`.
3. Replace the `activeTab` state logic with `<Routes>` and `<Route path="/dashboard" element={<UserDashboard />} />`.
4. Replace `<button onClick={setActiveTab}>` with React Router's `<Link to="/dashboard">` or `useNavigate()`.
