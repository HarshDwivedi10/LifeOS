# LifeOS - Explanation By File (Frontend - React)

This document provides a deep, file-by-file breakdown of the React Client.

---

## 1. Core Architecture & Setup

### `package.json`
**Purpose:** Defines project metadata, scripts, and npm dependencies.
**Execution Flow:** `npm run dev` executes Vite.
**Detailed Explanation:** Uses `vite` for fast HMR (Hot Module Replacement) and bundling. Key dependencies: `react`, `react-dom`, `@microsoft/signalr` (for real-time WebSockets), and `react-hot-toast` (for UI notifications).

### `index.html`
**Purpose:** The single HTML file served to the browser.
**Execution Flow:** Browser loads this, which then loads `<script type="module" src="/src/main.jsx"></script>`.
**Detailed Explanation:** Contains the root `div` (`<div id="root"></div>`) where React mounts the entire application tree. Includes Google Fonts (Outfit) which gives LifeOS its premium typography.

### `src/main.jsx`
**Purpose:** Bootstraps the React application.
**Execution Flow:** Calls `createRoot(document.getElementById('root')).render(...)`.
**Detailed Explanation:** Wraps `<App />` inside `<StrictMode>`, which helps identify potential problems in the app (e.g., deprecated lifecycle methods) by double-invoking components in development mode.

### `src/index.css` & `src/App.css`
**Purpose:** Global styling, CSS variables (Design Tokens), and base resets.
**Execution Flow:** Imported into `main.jsx` and `App.jsx`.
**Detailed Explanation:** LifeOS relies exclusively on pure CSS (no Tailwind). `index.css` defines root CSS variables for colors (`--accent-green`, `--bg-color`, `--text-primary`), shadows, and typography. `App.css` manages layout rules for the sidebar, headers, and grids.

---

## 2. Main Application Component

### `src/App.jsx`
**Purpose:** The central controller of the UI. Manages global state, authentication checks, and routing.
**Execution Flow:** 
1. Checks `localStorage` for `lifeos_user`. If missing, renders `<AuthPage />`.
2. If authenticated, establishes a SignalR WebSocket connection to `localhost:5196/hubs/notifications`.
3. Checks `activeTab` state and conditionally renders the corresponding Page component (e.g., `<UserDashboard />`, `<UserTasks />`).
**Detailed Explanation:** 
- **State Management:** Uses `useState` for `currentUser`, `activeTab`, `notifications`, `unreadCount`.
- **WebSocket:** Uses `useEffect` to instantiate `@microsoft/signalr.HubConnectionBuilder`. Listens to `ReceiveNotification` events to update the `unreadCount` badge in real-time.
- **Routing:** Does *not* use React Router. Implements state-based navigation for instantaneous tab switching.

---

## 3. Pages

### `src/pages/AuthPage.jsx`
**Purpose:** Handles Login, Registration, and Forgot Password UI.
**Execution Flow:** Renders a form. On submit, calls `fetch` to `POST /api/Auth/login` (or register).
**Detailed Explanation:** 
- Contains toggles to switch between "Login", "Register", and "Forgot Password" views.
- **Form Validation:** Validates passwords length and checks if fields are empty before sending API calls.
- **Success:** Calls `onLoginSuccess(user)` passed down as a prop from `App.jsx`.

### `src/pages/UserDashboard.jsx`
**Purpose:** The main overview page.
**Execution Flow:** Uses `useEffect` to fetch `GET /api/Dashboard/user/{userId}` on mount. 
**Detailed Explanation:** Passes the deeply nested JSON response down to child components as props (`<OverallScoreCard scores={dashboardData.scores} />`).

### `src/pages/UserTasks.jsx`
**Purpose:** Task management interface.
**Execution Flow:** Fetches tasks. Maintains a local list state.
**Detailed Explanation:** Implements filtering (`activeFilter`: All/Completed/Pending) and category sorting. Provides a Pomodoro timer by rendering `<TaskTimer />` in the right sidebar when a task is selected.

### `src/pages/UserHabits.jsx`
**Purpose:** Habit tracking interface.
**Execution Flow:** Fetches user habits and 7-day historical logs.
**Detailed Explanation:** Implements the `handleToggleHabit` function which sends a `PATCH` request to the backend. Updates local state instantly upon success. Renders `<HabitLeaderboard />` to gamify the experience.

### `src/pages/UserFinance.jsx`
**Purpose:** Financial tracking interface.
**Execution Flow:** Fetches expenses, budgets, and summary stats.
**Detailed Explanation:** Passes grouped category data to `<DonutChart />`. Uses `<AddExpenseModal />` for data entry.

### `src/pages/UserDecisions.jsx`
**Purpose:** The most complex page; manages mental models and decision mapping.
**Execution Flow:** Fetches user decisions. Renders a left sidebar list. The center pane renders an interactive, flowchart-like SVG map. The lower pane renders specific tools.
**Detailed Explanation:**
- **Interactive Map:** Uses the custom `<EditableNode />` component. Clicking a node turns it into a `<textarea>` that autosaves via a `PUT` request `onBlur`.
- **Coach Integration:** Contains an "Ask Coach for Suggestions" button which triggers a backend notification to the user's assigned Coach.

---

## 4. Components

### `src/components/SVGIcons.jsx`
**Purpose:** A centralized repository of inline SVG icons.
**Detailed Explanation:** Exported as an object (`SVGIcons.Dashboard`, `SVGIcons.Bell`). Prevents cluttering JSX with massive `<svg>` tags.

### `src/components/TaskTimer.jsx`
**Purpose:** A built-in Pomodoro focus timer.
**Detailed Explanation:** Uses `setInterval` within a `useEffect` to countdown seconds. Manages `timeLeft` and `isRunning` states. Converts seconds to `MM:SS` format.

### Dashboard Components (`TaskCard.jsx`, `HabitTrackerCard.jsx`, `ExpenseCard.jsx`)
**Purpose:** Small, reusable widgets that display aggregate data on the Dashboard.
**Detailed Explanation:** They accept raw props (e.g., `stats={dashboardData.taskStats}`) and render beautiful UI cards with progress bars and dynamic text.

### Decision Tools (`ProsConsTool.jsx`, `DecisionMatrixTool.jsx`, `FiveWhysTool.jsx`)
**Purpose:** Modular mental models injected into `UserDecisions.jsx`.
**Detailed Explanation:** 
- `DecisionMatrixTool.jsx`: Dynamically generates a scoring table based on user-defined criteria arrays. Uses a `.reduce` function to calculate total row scores.
- `FiveWhysTool.jsx`: Creates a cascading list of inputs, forcing the user to ask "Why?" repeatedly to find root causes.

### Finance Components (`DonutChart.jsx`)
**Purpose:** Data visualization without heavy libraries.
**Detailed Explanation:** Instead of using `Chart.js`, it renders an SVG `<circle>` and calculates `strokeDasharray` and `strokeDashoffset` to draw perfect proportional donut slices based on category percentages.

---

## 5. Coach Views (`ClientTasksView.jsx`, etc.)

**Purpose:** Read-only (or feedback-only) views for coaches.
**Execution Flow:** Rendered in `App.jsx` when `currentUser.role === 'Coach'`.
**Detailed Explanation:** Similar to the User views, but instead of allowing the creation of tasks/habits, they provide a dropdown to select a Client, view their data, and render a `<HabitCoachFeedback />` box to send text messages to the client.
