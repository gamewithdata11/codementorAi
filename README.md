# CodeMentorAI – AI-Powered Coding Mentorship Platform

<p align="center">
  <strong>Practice. Learn. Improve. With AI.</strong>
</p>

CodeMentorAI is an AI-powered coding mentorship platform designed to help students improve their programming skills through hands-on coding practice, code execution, intelligent code reviews, and personalized performance tracking.

The platform combines an Angular frontend with an ASP.NET Core Web API backend, SQL Server database, and Google's Gemini AI to provide an interactive programming learning experience.

Students can write and execute code, submit programming solutions, receive AI-generated feedback, understand coding mistakes, monitor their skill development, and analyze their overall performance through a centralized dashboard.

---

## Table of Contents

1. Project Overview
2. Problem Statement
3. Project Objectives
4. Key Features
5. Technology Stack
6. System Architecture
7. Application Workflow
8. Backend Architecture
9. Frontend Architecture
10. Database Architecture
11. API Modules
12. AI Code Review Process
13. Authentication and Security
14. Installation and Setup
15. Configuration
16. Running the Application
17. Testing
18. Future Enhancements
19. Project Structure
20. Author

---

## 1. Project Overview

Traditional programming practice platforms generally focus on executing code and displaying output. However, students also need meaningful explanations, guidance, and progress tracking to improve their programming abilities.

CodeMentorAI addresses this challenge by providing an integrated coding mentorship environment.

The platform allows students to:

- Practice programming in a dedicated coding workspace.
- Execute programs and view their output.
- Save and manage coding submissions.
- Generate AI-powered code reviews.
- Understand code quality and programming mistakes.
- Receive suggestions for improving code.
- Track topic-wise programming skills.
- Analyze learning progress through performance analytics.
- Manage their account and profile information.

## 2. Problem Statement

Students often struggle to identify mistakes in their programs and understand how to improve their coding techniques. Traditional compilers primarily provide execution results or error messages, which may not explain the underlying programming concepts.

There is a need for an intelligent learning platform that combines coding practice, automated feedback, and performance monitoring.

**CodeMentorAI provides an AI-assisted solution that helps students learn from their mistakes and continuously improve their programming skills.**

## 3. Project Objectives

- Develop a secure web-based coding mentorship platform.
- Provide an interactive programming practice environment.
- Integrate external code execution functionality.
- Implement AI-powered code analysis and feedback.
- Maintain coding submission and review history.
- Track students' programming skills and performance.
- Provide personalized learning insights through analytics.
- Build a scalable and modular application architecture.

## 4. Key Features

### Student Authentication
- Student registration and login.
- JWT-based authentication.
- Protected API endpoints.
- Email verification functionality.
- Password management functionality.

### Student Dashboard
- Total coding submissions.
- Total AI code reviews.
- Average performance score.
- Number of skills learned.
- Recent coding submission history.

### Code Practice
- Interactive coding workspace.
- Programming language selection.
- Code execution integration.
- Execution output and error display.
- Automatic submission tracking.

### AI Code Review
- AI-powered code analysis using Google Gemini.
- Code quality evaluation.
- Numerical review score.
- Identification of code strengths.
- Suggestions for improvement.
- Corrected code and explanations when provided by the AI service.

### Submission History
- View previous coding submissions.
- Track programming topics.
- View submission details.
- Review saved coding activity.

### My Skills
- Topic-wise skill tracking.
- Average performance scores.
- Total practice attempts.
- Skill-level classification.
- Visual progress indicators.

### Analytics Dashboard
- Overall performance statistics.
- Topic-wise performance comparison.
- Recent review history.
- Score trend visualization.
- Learning progress analysis.

### Profile Management
- View student information.
- Update profile details.
- Manage account information.

---

## 5. Technology Stack

| Layer | Technology |
|---|---|
| Frontend | Angular |
| Frontend Language | TypeScript |
| Frontend Styling | HTML, CSS |
| Backend | ASP.NET Core Web API |
| Backend Language | C# |
| Framework Version | .NET 10 |
| Database | SQL Server LocalDB |
| ORM | Entity Framework Core |
| Authentication | JWT Bearer Authentication |
| AI Integration | Google Gemini API |
| Code Execution | JDoodle API |
| API Documentation | Swagger / OpenAPI |
| Logging | Serilog |
| Backend Testing | xUnit |
| Version Control | Git and GitHub |

---

## 6. System Architecture

CodeMentorAI follows a client-server architecture with a modular backend and external service integrations.

### High-Level Architecture

```mermaid
flowchart TD
    A[Student / User] --> B[Angular Frontend]

    B --> C[ASP.NET Core Web API]

    C --> D[Authentication and Authorization]
    C --> E[API Controllers]
    E --> F[Business Services]

    F --> G[Entity Framework Core]
    G --> H[(SQL Server Database)]

    F --> I[Google Gemini API]
    F --> J[JDoodle Code Execution API]

    C --> K[Swagger / OpenAPI]

    B --> L[Dashboard and Analytics UI]
```

### Architecture Explanation

**1. Presentation Layer – Angular**

The Angular frontend provides the user interface for registration, login, coding practice, AI reviews, dashboards, analytics, and skill tracking.

**2. API Layer – ASP.NET Core**

The backend receives HTTP requests from Angular, validates incoming data, applies authentication and authorization, and coordinates application operations.

**3. Business Logic Layer – Services**

Services handle application functionality such as AI code reviews, code execution integration, and other business operations.

**4. Data Access Layer – Entity Framework Core**

Entity Framework Core manages communication between the backend and SQL Server database.

**5. Database Layer – SQL Server**

The database stores student information, coding submissions, reviews, and skill-related records.

**6. External Services**

- Google Gemini provides AI-powered code analysis and feedback.
- JDoodle provides external code execution functionality.

---

## 7. Application Workflow

```mermaid
flowchart TD
    A[Student Opens Application] --> B[Register or Login]
    B --> C[JWT Authentication]
    C --> D[Student Dashboard]

    D --> E[Code Practice]
    E --> F[Write Program]
    F --> G[Execute Code]
    G --> H[View Execution Result]
    H --> I[Save Submission]

    I --> J[Request AI Code Review]
    J --> K[Gemini AI Analysis]
    K --> L[Generate Feedback and Score]
    L --> M[Save Review]

    M --> N[Update Learning Progress]
    N --> O[My Skills]
    N --> P[Analytics Dashboard]
```

### Workflow Description

1. The student registers or logs in.
2. The backend validates the credentials and generates a JWT token.
3. The frontend uses the token for protected API requests.
4. The student opens the coding workspace.
5. The student writes and executes a program.
6. The application stores the submission.
7. The student requests an AI code review.
8. The backend sends the relevant code to the Gemini service.
9. The AI generates feedback, strengths, improvements, and a score.
10. The backend stores the review and updates relevant skill information.
11. The frontend displays updated dashboard, skill, and analytics information.

---

## 8. Backend Architecture

The backend is developed using ASP.NET Core Web API and follows a layered architecture.

### Main Components

| Component | Responsibility |
|---|---|
| Controllers | Handle HTTP requests and API responses |
| Services | Implement business logic and external integrations |
| Models | Represent application data |
| DTOs | Define API request and response structures |
| Data | Manage database context |
| Authentication | Manage JWT authentication and authorization |
| Middleware | Handle cross-cutting request processing |

### Backend Responsibilities

- Process registration and login requests.
- Generate and validate JWT tokens.
- Manage student profiles.
- Execute submitted programs through an external service.
- Store coding submissions.
- Generate AI-powered code reviews.
- Maintain student skill information.
- Calculate analytics and performance statistics.
- Protect API endpoints through authorization.

---

## 9. Frontend Architecture

The frontend is developed using Angular with a component-based structure.

### Main Pages

| Page | Purpose |
|---|---|
| Home | Application landing page |
| Register | Student registration |
| Login | Student authentication |
| Dashboard | Overview of student performance |
| Code Practice | Coding and execution workspace |
| Submission History | Previous coding submissions |
| AI Code Review | AI feedback and review results |
| Analytics | Performance analysis and charts |
| My Skills | Programming skill progress |
| My Profile | Student account information |

### Frontend Responsibilities

- Display application pages and reusable components.
- Communicate with backend REST APIs.
- Store and send JWT authentication tokens.
- Display coding execution results.
- Present AI review feedback.
- Visualize skill progress and performance.
- Handle API loading states and errors.

---

## 10. Database Architecture

The application uses SQL Server with Entity Framework Core for data management.

The database supports student accounts, coding activity, AI reviews, and skill progress.

### Main Data Entities

| Entity | Purpose |
|---|---|
| Student | Stores student account information |
| Submission | Stores coding submissions and related information |
| Review | Stores AI-generated review results |
| StudentSkill | Tracks student performance by programming topic |

### Conceptual Database Relationship

```mermaid
erDiagram
    STUDENT ||--o{ SUBMISSION : creates
    STUDENT ||--o{ STUDENTSKILL : develops
    SUBMISSION ||--o{ REVIEW : receives

    STUDENT {
        int StudentId
        string FullName
        string Email
    }

    SUBMISSION {
        int SubmissionId
        int StudentId
        string Topic
        string Language
        datetime SubmittedAt
    }

    REVIEW {
        int ReviewId
        int SubmissionId
        float Score
        string Feedback
    }

    STUDENTSKILL {
        int StudentSkillId
        int StudentId
        string Topic
        float AverageScore
        int TotalAttempts
    }
```

*Note: This diagram represents the conceptual relationships. Actual database keys, constraints, and navigation properties should be verified against the implemented EF Core models.*

---

## 11. API Modules

The backend exposes RESTful APIs for different application modules.

| Module | HTTP Method | Endpoint | Purpose |
|---|---|---|---|
| Authentication | POST | `/api/Auth/register` | Register a student |
| Authentication | POST | `/api/Auth/login` | Authenticate a student |
| Dashboard | GET | `/api/Dashboard` | Retrieve dashboard data |
| Dashboard | PUT | `/api/Dashboard/profile` | Update profile |
| Dashboard | POST | `/api/Dashboard/change-password` | Change password |
| Code Execution | POST | `/api/CodeExecution/run` | Execute submitted code |
| Code Review | POST | `/api/CodeReview/{submissionId}` | Generate AI review |
| Analytics | GET | `/api/Analytics` | Retrieve performance analytics |
| Submissions | GET | `/api/Submissions` | Retrieve submissions |
| Student Skills | GET | `/api/StudentSkills` | Retrieve skill progress |

Additional versioned endpoints and account-management endpoints are available in Swagger.

**API Documentation:** Open Swagger after starting the backend:

`https://localhost:7185/swagger/index.html`

---

## 12. AI Code Review Process

The AI review functionality uses Google's Gemini API to analyze student code.

### Process

1. Student selects a saved coding submission.
2. Angular sends a review request to the backend.
3. The backend verifies the student's authorization.
4. The backend retrieves the submission.
5. The Gemini service processes the code.
6. The AI generates a structured review.
7. The backend saves the review.
8. The review result is returned to Angular.

### Review Information

- Review score.
- General feedback.
- Code strengths.
- Areas for improvement.
- Corrected code, when available.
- Explanation of corrections, when available.

This feature helps students understand their mistakes rather than relying only on compiler output.

---

## 13. Authentication and Security

CodeMentorAI uses JWT Bearer Authentication to secure protected endpoints.

### Security Features

- JWT-based user authentication.
- Authorization for protected API endpoints.
- Secure token-based API communication.
- Password-related account operations.
- Email verification functionality.
- Rate limiting for selected endpoints.
- External API credentials stored through configuration or secrets.

### Authentication Flow

```mermaid
sequenceDiagram
    participant U as Student
    participant A as Angular
    participant B as ASP.NET API

    U->>A: Enter login credentials
    A->>B: POST /api/Auth/login
    B->>B: Validate credentials
    B-->>A: Return JWT token
    A->>A: Store token in sessionStorage
    A->>B: Request with Bearer token
    B->>B: Validate JWT
    B-->>A: Return protected data
    A-->>U: Display application data
```

---

## 14. Installation and Setup

### Prerequisites

Install the following tools:

- .NET 10 SDK
- Node.js and npm
- Angular CLI
- SQL Server LocalDB or compatible SQL Server instance
- Visual Studio or Visual Studio Code
- Git
- Google Gemini API credentials
- JDoodle API credentials, if required by the code execution configuration

### Clone the Repository

```bash
git clone https://github.com/gamewithdata11/Codementor-Ai.git
cd Codementor-Ai
```

### Backend Setup

Navigate to the backend folder:

```bash
cd server
```

Restore dependencies:

```bash
dotnet restore
```

Build the backend:

```bash
dotnet build
```

Apply database migrations, if the project has migrations configured:

```bash
dotnet ef database update
```

Run the backend:

```bash
dotnet run
```

The backend API is available at the configured local HTTPS address.

Swagger:

`https://localhost:7185/swagger/index.html`

### Frontend Setup

Open a second terminal and navigate to the frontend folder:

```bash
cd codementorai-frontend
```

Install dependencies:

```bash
npm install
```

Run the Angular application:

```bash
ng serve
```

Open the application:

`http://localhost:4200`

---

## 15. Configuration

The backend requires appropriate configuration for database connectivity, JWT authentication, and external API integrations.

Use development secrets or environment variables to provide sensitive credentials.

Typical configuration categories include:

- SQL Server connection string.
- JWT signing key.
- JWT issuer and audience.
- JWT expiry settings.
- Gemini API key and model.
- JDoodle client credentials.

**Important:** Never commit API keys, passwords, JWT signing keys, or other secrets to GitHub.

Use .NET User Secrets for local development where appropriate.

Example commands:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "YOUR_SECRET_KEY"
dotnet user-secrets set "Gemini:ApiKey" "YOUR_GEMINI_API_KEY"
```

Use the actual configuration section names expected by your backend code. Configure the remaining required settings in the same way.

---

## 16. Running the Complete Application

To run CodeMentorAI locally:

**Terminal 1 – Backend**

```bash
cd server
dotnet run
```

**Terminal 2 – Frontend**

```bash
cd codementorai-frontend
ng serve
```

Open:

`http://localhost:4200`

The Angular application communicates with the ASP.NET Core backend through HTTP APIs.

Ensure the backend is running, database connectivity is configured, external API credentials are valid, and the required CORS settings permit the frontend origin.

---

## 17. Testing

The backend uses xUnit for automated testing.

Testing covers application components such as:

- Controller functionality.
- Service behavior.
- Authentication-related operations.
- Database interactions.
- API response handling.
- Business logic.

Run the backend test suite:

```bash
dotnet test
```

Build the Angular frontend:

```bash
ng build
```

Use Swagger to manually test API endpoints and authentication.

---

## 18. Future Enhancements

Possible future improvements include:

- Support for additional programming languages.
- AI-generated personalized learning roadmaps.
- Difficulty-based coding challenges.
- Advanced code complexity analysis.
- Plagiarism detection.
- Leaderboards and student rankings.
- More detailed learning recommendations.
- Coding competitions and assessments.
- Enhanced reporting and progress visualization.
- Deployment to cloud infrastructure.

---

## 19. Project Structure

The repository is organized into separate frontend and backend applications.

```text
CodeMentorAI/
│
├── codementorai-frontend/
│   ├── src/
│   │   └── app/
│   │       ├── pages/
│   │       ├── services/
│   │       ├── app.routes.ts
│   │       └── app.config.ts
│   ├── public/
│   ├── angular.json
│   ├── package.json
│   └── README.md
│
├── server/
│   ├── Controllers/
│   ├── Models/
│   ├── DTOs/
│   ├── Services/
│   ├── Data/
│   ├── Migrations/
│   ├── Properties/
│   ├── Program.cs
│   └── CodeMentorAI.csproj
│
└── README.md
```

*The structure above is representative; individual files and folders may differ in your current implementation.*

---

## 20. Author

**Project:** CodeMentorAI – AI-Powered Coding Mentorship Platform

**Developer:** Gaurav Singh

**GitHub:** [gamewithdata11](https://github.com/gamewithdata11)

**Repository:** [CodeMentorAI](https://github.com/gamewithdata11/Codementor-Ai)

---

## Conclusion

CodeMentorAI brings together modern web development, artificial intelligence, and programming education in one platform.

By integrating Angular, ASP.NET Core, SQL Server, Gemini AI, and external code execution services, the project provides an environment where students can practice coding, receive intelligent feedback, understand their mistakes, and monitor their learning progress.

**CodeMentorAI – Your Personal AI Coding Mentor.**
