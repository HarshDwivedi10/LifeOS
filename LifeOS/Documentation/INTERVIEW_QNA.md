# Viva & Interview Q&A (LifeOS)

This document directly answers your 13 specific questions in a mix of Hindi and English so you can easily explain them during your viva or project demonstration.

---

### 1. How is login working?
**Backend flow:** Jab user login pe click karta hai, frontend se `POST /api/Auth/login` call hoti hai. Backend me `AuthController` me request aati hai. System database (`Users` table) me email ya username se user ko dhundhta hai. Phir **BCrypt** use karke hashed password ko verify karta hai. Agar match hota hai, toh `JwtTokenService` ek **JWT (JSON Web Token)** generate karta hai.
**Frontend flow:** React us token aur user data ko `localStorage` me save kar leta hai (`lifeos_user`). Phir `App.jsx` user ko Dashboard render karke dikha deta hai bina page reload kiye.

### 2. How many tables do we have? What kind of relationships we have, each purpose?
LifeOS uses **9 tables** (Entity Framework Core manages this):
1. **Users:** User details (Email, PasswordHash, Role - User/Coach/Admin).
2. **Tasks:** To-Do list items. *Relationship: 1-to-Many (1 User has Many Tasks).*
3. **Habits:** Habit titles and current/max streaks. *Relationship: 1-to-Many (User -> Habits).*
4. **HabitLogs:** Tracks dates when a habit was checked. *Relationship: 1-to-Many (Habit -> HabitLogs).*
5. **Expenses:** Income, expense, and investments. *Relationship: 1-to-Many.*
6. **Budgets:** Monthly expense limits per user.
7. **Decisions:** Mental model records (Pros/Cons, Decision Matrix results).
8. **Notifications:** Alerts for deadlines or coach messages.
9. **CoachFeedbacks:** Messages sent from a Coach to a User. *Relationship: 1-to-Many.*

### 3. How is communication between coach and user working? (And Coach role applying)
**Coach Applying:** Registration form me dropdown hota hai jahan user "Coach" role select karta hai. Jab wo register karta hai, DB me user create hota hai but `IsApproved = false` set hota hai. Admin apne dashboard se `ApproveCoach` API call karta hai tab jaake wo valid Coach banta hai.
**Communication:** 
1. Client `Decisions` page se "Ask Coach for Suggestions" button dabata hai. Ye Coach ke paas ek notification bhejta hai.
2. Coach apne UI me Client ka data view karta hai aur uske paas ek "Send Feedback" ka textarea hota hai.
3. Jaise hi coach submit karta hai, `CoachFeedbacks` table me entry hoti hai, aur `SignalR` (WebSockets) ke through Client ko instant bell notification chali jaati hai.

### 4. What is global exception and how is it working?
**What is it:** Agar backend ke kisi bhi function me (e.g. database error, null pointer) koi system error aaye jo handle na kiya ho, toh application crash ho sakti hai.
**How it works:** Maine `GlobalExceptionMiddleware.cs` banaya hai. Ye pipeline me sabse pehle run hota hai aur saari requests ko ek `try-catch` block me wrap kar deta hai. Agar koi bhi error aata hai, toh backend crash hone ke bajaye ye catch karke ek standard `500 Internal Server Error` ka JSON response bhej deta hai frontend ko. Isse code clean rehta hai kyunki har controller me try-catch likhne ki zarurat nahi padti.

### 5. Form validation : frontend and backend dono pe kari hai kya? Kis type ki?
**Yes, dono jagah kari hai!**
- **Frontend (React):** Forms me manually empty state checks (`title.trim() === ''`) aur length checks kiye hain. Jaise Expense me `parseFloat(amount) <= 0` allow nahi kiya hai. Ye ensure karta hai ki galat data ka API call hi na jaye.
- **Backend (.NET):** DTOs (Data Transfer Objects) use kiye hain. Model pe attributes lagaye hain like `[Required]`, `[MaxLength(150)]`, `[EmailAddress]`. ASP.NET apne aap **Model Binding** ke time ye check karta hai, aur agar fail ho toh Controller run hone se pehle hi `400 Bad Request` wapas bhej deta hai.

### 6. Input validation?
Ye Point 5 se directly related hai. Input validation explicitly DTOs me ki gayi hai. Jaise `RegisterRequest.cs` me `Password` pe `[MinLength(6)]` laga hai. `Expense.cs` me `Category` sirif 50 characters ki ho sakti hai. Ye database ko injection aur bad data se bachata hai.

### 7. Email checking if already existing?
Register karte waqt, DB query run hoti hai: `_context.Users.AnyAsync(u => u.Email == request.Email)`. Agar ye True hai, toh `409 Conflict` return hota hai (User already exists). 
Sath hi, database schema level pe EF Core ki Fluent API me `HasIndex(u => u.Email).IsUnique()` set hai, taaki concurrency issue me bhi 2 same email kabhi save na ho sakein.

### 8. How is notification system working?
Ye **Real-Time** kaam karta hai `SignalR` (WebSockets) aur `Background Service` ko mila kar.
- **Background Job:** `DeadlineReminderService.cs` ek infinite background thread hai jo har 1 minute me chalti hai. Ye check karti hai ki kya kisi task ki deadline next 30 minutes me hai.
- **SignalR:** Jab notification milta hai, toh backend SignalR hub (`NotificationHub`) ke through specific user ki frontend screen (React) par instantly event push kar deta hai, aur bell icon ka red counter `+1` ho jata hai bina page reload kiye.

### 9. Browser me URL change kyun nahi ho raha (humesha http://localhost:5173/ hi dikhta hai)?
Kyunki LifeOS ek **Single Page Application (SPA)** hai jo **State-Based Navigation (Conditional Rendering)** use karti hai, na ki URL-based routing (like `react-router-dom`).
`App.jsx` me ek state variable hai `const [activeTab, setActiveTab] = useState('dashboard')`. Jab tum 'Tasks' button pe click karte ho, toh ye state badal ke 'tasks' ho jati hai, aur React URL change kiye bina hi turant `<UserTasks />` component screen pe render kar deta hai. Isko SPA (Single Page App) architecture bolte hain jahan saara navigation memory me hota hai, address bar me nahi.

### 10. Calculations kaha aur kaise ho rahi hain? Formula parameters kya hain?
Saari heavy calculation **Backend Services** me ho rahi hai (Frontend sirif display karta hai).
- **Dashboard Score (`DashboardService.cs`):** 
  - **Habit Score:** Total completed logs ko total habits aur "active days" se divide karke percentage (0-100) banayi hai.
  - **Task Score:** Ye time-based weightage pe hai. Agar deadline se 4 ghante pehle kaam khatam kiya toh +10 points, 30 min pehle +7 points, exact time pe +5 points, aur late par +3 points. Uska average liya jata hai.
  - **Finance Score:** `(Savings / Total Income) * 100`.
- **Expense page (`ExpenseService.cs`):** 
  - `GroupBy` LINQ method use ki hai jo saare expenses ko "Category" (Food, Travel) ke hisaab se group karke unka `Sum()` nikal leta hai donut chart ke liye.

### 11. Filtering kaise kaam kar rahi hai? (Task calendar, Expense date range)
- **Frontend Filtering:** Tasks page pe, saara data backend se ek baar array me aa jata hai (`const [tasks, setTasks]`). Uske baad JavaScript ka `.filter()` method use kiya gaya hai. 
  Jaise agar Calendar pe "Date 15" click kari, toh React array filter karta hai: `tasks.filter(t => new Date(t.deadline).getDate() === 15)`.
- **Backend Filtering:** Expenses me "This date to this date" frontend se start and end date as query parameter (e.g., `?from=2026-07-01&to=2026-07-31`) backend pe jaati hai. Phir EF Core LINQ query chalata hai: `Where(e => e.Date >= from && e.Date <= to)` aur sirf wahi transactions wapas bhejta hai taaki network bandwidth bache.

### 12. Decision page uski har ek chiz ko explain karo kya kaise hai
Decision page "Mental Models" ka gamified version hai. 
- **Left Sidebar:** User ke purane decisions ki list hoti hai.
- **Center Canvas:** Ek flow-chart type SVG UI hai (Decision Map). Isme `EditableNode` component use hua hai jo click karne pe textarea ban jata hai aur `onBlur` (bahar click karne) par automatic backend pe Data save kar deta hai (autosave).
- **Lower Left (Decision Tools):** Yahan Pros/Cons, SWOT, Decision Matrix hain. Matrix kaise kaam karti hai? Frontend me columns aur rows create kiye gaye hain. Jab user options ko 1 se 5 ke beech rate karta hai, JavaScript `.reduce()` array function se total score nikal kar "Expected Outcome" generat karta hai.
- **Coach Integration:** Button hai jo seedha Coach ko trigger karta hai.

### 13. Forget password kaise kaam kar raha hai?
1. Frontend pe Forgot Password form me Email aur "Security Answer" (What is your first pet's name?) manga jata hai, aur new password enter karne ko kaha jata hai.
2. Ye `POST /api/Auth/forgot-password` endpoint pe jata hai.
3. Backend `AuthController` check karta hai ki wo Email DB me hai ya nahi.
4. Agar hai, toh user ne jo security answer form me daala hai usko **BCrypt** se hash karke database me store hue `SecurityAnswerHash` se compare kiya jata hai.
5. Agar answer match kar gaya, toh user ke naye password ko hash karke DB me update (save) kar diya jata hai. Bina email verification link ke, yahan security question based recovery implement ki gayi hai.
