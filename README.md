# LifeOS

## Overview

LifeOS is a full-stack life management and productivity platform built using **ASP.NET Core, Entity Framework Core, SignalR, React, and MySQL**. The application helps users organize daily tasks, build habits, track finances, analyze decisions, and monitor personal growth through a unified dashboard.

The platform supports **real-time notifications**, **role-based access control**, and a **coach feedback system**, enabling personalized guidance and accountability. Its modular architecture allows additional domains such as student and corporate productivity management to be integrated with minimal changes.

---

## Features

### Productivity
- Personalized dashboard
- Task and deadline management
- Priority-based task scheduling
- Countdown timers
- Email and in-app reminders

### Habit Tracking
- Daily habit management
- Streak tracking
- Progress monitoring
- Performance scoring

### Decision Tracking
- Record decisions with pros and cons
- Compare expected vs actual outcomes
- Store lessons learned

### Finance Management
- Income and expense tracking
- Savings monitoring
- Spending analytics

### Coaching System
- Role-based access (Admin, Coach, User)
- Coach assignment by administrators
- Personalized coach feedback
- Real-time feedback notifications

### Analytics
- Productivity insights
- Habit performance reports
- Progress summaries
- Activity analytics

---

## Technology Stack

### Backend
- ASP.NET Core Web API
- Entity Framework Core
- SignalR
- JWT Authentication
- ASP.NET Identity

### Frontend
- React
- JavaScript
- HTML
- CSS

### Database
- MySQL

---

## Architecture

LifeOS follows a modern **N-Tier Architecture** that separates presentation, business logic, and data access.

```
React Client
      │
REST APIs + JWT
      │
ASP.NET Core Controllers
      │
Business Services
      │
Entity Framework Core
      │
MySQL Database
      │
SignalR Hub (Real-Time Notifications)
```

This architecture ensures scalability, maintainability, and clear separation of concerns while enabling real-time communication between users and coaches.

---

## Project Structure

```
LifeOS.Client/
│── src/
│   ├── components/
│   ├── pages/
│   ├── services/
│   └── utils/

LifeOS.API/
│── Controllers/
│── Models/
│── Services/
│── Data/
│── Hubs/
│── Middleware/
│── Security/
│── DTOs/
│── Configurations/
```

---

## Key Technologies

- ASP.NET Core Web API
- Entity Framework Core
- React
- SignalR
- JWT Authentication
- MySQL
- RESTful APIs

---

## Future Enhancements

- Student productivity module
- Corporate workspace management
- Health monitoring
- AI-powered productivity recommendations
- Subscription and payment integration
- Advanced analytics dashboard

---

## License

This project was developed for educational and learning purposes.
