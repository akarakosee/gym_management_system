# Gym Management System

Full-stack **ASP.NET Core MVC (.NET 9)** web application for fitness center operations, built with **Entity Framework Core**, **PostgreSQL**, REST APIs, and **Groq LLM** recommendations.

## Architecture

```mermaid
flowchart LR
    UI["MVC Razor Views"] --> Ctrl["MVC & API Controllers"]
    Client["API Clients"] --> Ctrl
    Ctrl --> Svc["Domain Services"]
    Svc --> EF["FitnessDbContext (EF Core)"]
    EF --> PG[("PostgreSQL")]
    Svc --> Groq["Groq API (Chat & Vision)"]
```

## Key Features

- **Role-based portals:** Separate workflows for Member, Trainer, and Admin accounts (`AccountController`, `MemberController`, `AdminController`, `HomeController`).
- **Appointment scheduling & notifications:** Booking, status tracking, and user notifications (`AppointmentController`, `NotificationController`).
- **AI fitness recommendations:** Text and image-based recommendations via Groq's OpenAI-compatible API (`Helpers/GroqApiClient.cs` using `llama-3.3-70b-versatile` and `llama-3.2-11b-vision-preview`, exposed through `AIController`).
- **REST API endpoints:** JSON endpoints for querying trainers and appointments.

## REST API Endpoints

| Method | Endpoint | Controller |
| --- | --- | --- |
| `GET` | `/api/AppointmentsApi/user/{memberId}` | `AppointmentsApiController` |
| `GET` | `/api/AppointmentsApi/date?date=...` | `AppointmentsApiController` |
| `GET` | `/api/AppointmentsApi/status/{status}` | `AppointmentsApiController` |
| `GET` | `/api/AppointmentsApi/stats` | `AppointmentsApiController` |
| `GET` | `/api/TrainersApi` | `TrainersApiController` |
| `GET` | `/api/TrainersApi/available?date=...` | `TrainersApiController` |
| `GET` | `/api/TrainersApi/{id}` | `TrainersApiController` |
| `GET` | `/api/TrainersApi/specialty/{specialty}` | `TrainersApiController` |

## Project Structure

```text
Fitness_Management_System/FitnessCenter.Web/
├── Controllers/       # AI, Account, Admin, Appointment(sApi), Home, Member, Notification, TrainersApi
├── Data/
│   ├── Entities/      # AIRecommendation, Appointment, Gym, Notification, Service, Trainer, TrainerSpecialty, User
│   ├── DataSeeder.cs
│   └── FitnessDbContext.cs
├── Helpers/
│   └── GroqApiClient.cs
└── Services/          # AIService, AppointmentService, GymService, NotificationService, ServiceService, TrainerService, UserService
```

## Prerequisites

- .NET 9 SDK
- PostgreSQL
- Groq API key *(optional — required only for AI recommendation endpoints)*

## Configuration

Update placeholders in `Fitness_Management_System/FitnessCenter.Web/appsettings.json` (or override via environment variables / User Secrets):

| Key | Placeholder | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `Host=localhost;Port=5432;Database=fitness_db;Username=YOUR_DB_USERNAME;Password=YOUR_DB_PASSWORD` | PostgreSQL connection string |
| `GROQ_API_KEY` | `YOUR_GROQ_API_KEY` | Groq API key for `AIController` |

Never commit real credentials or API keys to version control.

## Running Locally

```bash
cd Fitness_Management_System/FitnessCenter.Web
dotnet restore
dotnet run
```

By default, ASP.NET Core serves on `http://localhost:5000` / `https://localhost:5001` depending on your launch profile.
