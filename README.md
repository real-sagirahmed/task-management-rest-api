# Task Management REST API

A secure, multi-user Task Management REST API built with **ASP.NET Core 9**, **Entity Framework Core 9**, **ASP.NET Core Identity**, **JWT Bearer Authentication**, **Role-Based Access Control (RBAC)**, and **Microsoft SQL Server**.

> **Portfolio Note:** This is a self-built backend reference and portfolio project (`Project-02`) designed to demonstrate production-oriented authentication workflows, BOLA/BFLA authorization boundaries, refresh token rotation with reuse detection, automated security testing, and OpenAPI/Postman documentation standards.

---

## 1. Project Overview

**Task Management REST API (V1.0)** provides a secure backend where multiple users can register, authenticate, manage personal tasks with enforced workflow transitions, and remain strictly isolated from other users' records—while administrators manage users, roles, and cross-user task visibility through dedicated RBAC endpoints.

Key engineering capabilities:

* **ASP.NET Core Identity + JWT Bearer Authentication:** Password hashing, policy enforcement, short-lived HMAC-SHA256 JWT access tokens (`15 min`), and `JwtBearerEvents` returning RFC 9110 `ProblemDetails`.
* **Refresh Token Rotation & Reuse Family Revocation:** Refresh tokens are SHA-256 hashed in SQL Server and grouped by `FamilyId`; replaying a rotated token revokes the entire session family.
* **HttpOnly Cookie + Double-Submit CSRF Protection:** Refresh tokens travel in `HttpOnly`, `SameSite=Strict` cookies (`Secure` over HTTPS/non-Development) paired with `XSRF-TOKEN` / `X-XSRF-TOKEN` validation on `/api/auth/refresh` and `/api/auth/logout`.
* **Strict User-Specific Data Isolation (BOLA/IDOR Defense):** Every `/api/tasks` query scopes strictly by the `UserId` extracted from validated JWT claims (`404 Not Found` on foreign IDs).
* **Role-Based Access Control (RBAC) & Instant Revocation:** Dedicated `/api/admin/*` endpoints protected by `[Authorize(Roles = "Admin")]`; account deactivation and role changes rotate `SecurityStamp` and revoke active refresh tokens immediately.
* **Anti-Account-Enumeration & Auth Rate Limiting:** Login verifies passwords before checking `IsActive` (generic `401` on bad credentials, `403` only on valid credentials for inactive accounts) and enforces built-in ASP.NET Core fixed-window rate limiting (`429 Too Many Requests`).
* **35 Automated xUnit Tests + Postman Collection:** Unit, SQLite in-memory `WebApplicationFactory` integration, and security tests (`AT-01`..`AT-14`, `AZ-01`..`AZ-09`, `TC-01`..`TC-12`) plus a runnable Postman suite.

---

## 2. Features

* **Authentication & Session Security:**
  * User registration (`User` role enforced server-side; mass-assignment role injection ignored)
  * Login with JWT Access Token (`15 min`), `HttpOnly` Refresh Token cookie (`7 days`), and CSRF cookie
  * Refresh token rotation + reuse detection (family revocation) + explicit logout revocation
  * Current user profile (`GET /api/auth/me`)
* **Task Management (User-Scoped):**
  * Full CRUD (`POST`, `GET`, `GET {id}`, `PUT`, `DELETE`) strictly scoped to JWT owner
  * Workflow status transitions (`PATCH /api/tasks/{id}/status`): `Pending -> InProgress -> Completed` and `Pending|InProgress -> Cancelled` (terminal `Completed`/`Cancelled` states locked against direct revert with `409 Conflict`)
  * Database-level filtering (`status`, `priority`, `search`), sorting (`createdAt`, `dueDate`, `priority`, `title`), and pagination (`1..100`) with `AsNoTracking()` + SQL `Select` projections
* **Admin Module (`Admin` Role Only):**
  * Paginated user directory with filters (`isActive`, `role`, `search`) and SQL-projected `TaskCount`
  * Single user lookup, role management (`Admin` / `User`), and account activation/deactivation
  * Self-lockout guard preventing admins from demoting or deactivating their own account
  * Paginated cross-user task inspection (`GET /api/admin/tasks`)

---

## 3. Technology Stack

| Layer / Tool | Technology |
| :--- | :--- |
| Framework | ASP.NET Core 9 Web API (`net9.0`) |
| Language | C# 13 |
| Database | Microsoft SQL Server (LocalDB / SQL Server) |
| ORM | Entity Framework Core 9 |
| Identity & Auth | ASP.NET Core Identity + `Microsoft.AspNetCore.Authentication.JwtBearer` (`9.*`) |
| Rate Limiting | Built-in `Microsoft.AspNetCore.RateLimiting` |
| API Documentation | Swashbuckle.AspNetCore (`10.3.1`, OpenAPI 3.0 + Bearer Auth) |
| Automated Testing | xUnit, `Microsoft.AspNetCore.Mvc.Testing`, EF Core SQLite |
| API Client Testing | Postman Collection v2.1 |
| Version Control | Git & GitHub |

---

## 4. Architecture

The API follows a clean **Layered Architecture** using `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`) directly inside Services—avoiding unnecessary Generic Repository wrappers while keeping HTTP transport concerns strictly inside Controllers and Middleware.

```mermaid
flowchart LR
    Client["Client / Postman / Swagger UI"] --> Errors["ExceptionHandlingMiddleware (RFC 9110 ProblemDetails)"]
    Errors --> RateLimit["RateLimiter (Auth Brute-Force Protection)"]
    RateLimit --> Auth["JWT Bearer Auth + OnTokenValidated SecurityStamp Check"]
    Auth --> AuthZ["Role-Based Authorization (Admin / User)"]
    AuthZ --> Controllers["Controllers (Auth · Tasks · Admin)"]
    Controllers --> Services["Service Layer (AuthService · TaskService · AdminService)"]
    Services --> DbContext["ApplicationDbContext (IdentityDbContext + EF Core 9)"]
    DbContext --> SqlServer[("Microsoft SQL Server (TaskManagementDb)")]
```

### Security & Architectural Highlights

* **Zero Client Trust for Ownership (`BR-10`):** `TasksController` extracts `UserId` solely via `ClaimsPrincipalExtensions.GetRequiredUserId()` from validated JWT claims.
* **No `UsersController` Dead Surface:** Consolidated into `AuthController` (`/api/auth/*`), `TasksController` (`/api/tasks/*`), and `AdminController` (`/api/admin/*`) as locked in [TaskRoadmap.md](docs/TaskRoadmap.md).
* **`TaskItemStatus` Enum Lock:** Named `TaskItemStatus` in C# to eliminate compiler ambiguities with `System.Threading.Tasks.TaskStatus`, serialized cleanly as `"status"` (`Pending`, `InProgress`, `Completed`, `Cancelled`) with `allowIntegerValues: false`.
* **Instant Deactivation & Role Revocation:** While normal logout revokes only the session refresh token family (keeping short-lived access tokens stateless per Section 8.3), admin deactivation or role updates rotate `SecurityStamp` and revoke all active refresh tokens, immediately rejecting stale access tokens in `JwtBearerEvents.OnTokenValidated`.

---

## 5. Database Schema

Database name: `TaskManagementDb`

```mermaid
erDiagram
    AspNetUsers ||--o{ Tasks : "owns (DeleteBehavior.Restrict)"
    AspNetUsers ||--o{ RefreshTokens : "issues (DeleteBehavior.Cascade)"
    AspNetUsers ||--o{ AspNetUserRoles : "has"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned"

    AspNetUsers {
        nvarchar(450) Id PK
        nvarchar(100) FullName
        nvarchar(256) Email
        bit IsActive
        datetime2 CreatedAt
    }

    Tasks {
        int Id PK
        nvarchar(200) Title
        nvarchar(2000) Description "Nullable"
        int Status "Enum: 1..4"
        int Priority "Enum: 1..4"
        datetime2 DueDate "Nullable"
        datetime2 CreatedAt
        datetime2 UpdatedAt "Nullable"
        nvarchar(450) UserId FK
    }

    RefreshTokens {
        int Id PK
        nvarchar(450) UserId FK
        uniqueidentifier FamilyId "Indexed"
        nvarchar(64) TokenHash "Unique SHA-256"
        datetime2 ExpiresAt
        datetime2 CreatedAt
        datetime2 RevokedAt "Nullable"
        nvarchar(64) ReplacedByTokenHash "Nullable"
        nvarchar(100) RevokedReason "Nullable"
    }
```

---

## 6. API Endpoints

Base URL (Local HTTPS): `https://localhost:7080/api`

### Authentication (`/api/auth`)

| Method | Endpoint | Auth / Guard | Success | Error Responses |
| :--- | :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Public + Rate Limit | `201 Created` | `400`, `409`, `429` |
| `POST` | `/api/auth/login` | Public + Rate Limit | `200 OK` | `400`, `401`, `403`, `429` |
| `POST` | `/api/auth/refresh` | `refreshToken` Cookie + `X-XSRF-TOKEN` + Rate Limit | `200 OK` | `401`, `403`, `429` |
| `POST` | `/api/auth/logout` | `refreshToken` Cookie + `X-XSRF-TOKEN` | `204 No Content` | `401`, `403` |
| `GET` | `/api/auth/me` | `[Authorize]` | `200 OK` | `401`, `404` |

### Tasks (`/api/tasks`)

| Method | Endpoint | Auth / Guard | Success | Error Responses |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/tasks` | `[Authorize]` (Owner scoped) | `200 OK` | `400`, `401` |
| `GET` | `/api/tasks/{id}` | `[Authorize]` (Owner scoped) | `200 OK` | `401`, `404` |
| `POST` | `/api/tasks` | `[Authorize]` (Owner scoped) | `201 Created` | `400`, `401` |
| `PUT` | `/api/tasks/{id}` | `[Authorize]` (Owner scoped) | `204 No Content` | `400`, `401`, `404` |
| `PATCH` | `/api/tasks/{id}/status` | `[Authorize]` (Owner scoped) | `200 OK` | `400`, `401`, `404`, `409` |
| `DELETE` | `/api/tasks/{id}` | `[Authorize]` (Owner scoped) | `204 No Content` | `401`, `404` |

#### `GET /api/tasks` Query Parameters

| Parameter | Default | Constraints / Allowed Values |
| :--- | :--- | :--- |
| `status` | `null` | `Pending`, `InProgress`, `Completed`, `Cancelled` |
| `priority` | `null` | `Low` (`1`), `Medium` (`2`), `High` (`3`), `Critical` (`4`) |
| `search` | `null` | Case-insensitive match across `Title` and `Description` |
| `pageNumber` | `1` | Minimum `1` |
| `pageSize` | `10` | Minimum `1`, Maximum `100` |
| `sortBy` | `createdAt` | `createdAt`, `dueDate`, `priority`, `title` |
| `sortOrder` | `desc` | `asc`, `desc` |

### Admin (`/api/admin`)

| Method | Endpoint | Auth / Guard | Success | Error Responses |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/admin/users` | `[Authorize(Roles = "Admin")]` | `200 OK` | `400`, `401`, `403` |
| `GET` | `/api/admin/users/{id}` | `[Authorize(Roles = "Admin")]` | `200 OK` | `401`, `403`, `404` |
| `PUT` | `/api/admin/users/{id}/role` | `[Authorize(Roles = "Admin")]` | `204 No Content` | `400`, `401`, `403`, `404` |
| `PATCH` | `/api/admin/users/{id}/status` | `[Authorize(Roles = "Admin")]` | `204 No Content` | `400`, `401`, `403`, `404` |
| `GET` | `/api/admin/tasks` | `[Authorize(Roles = "Admin")]` | `200 OK` | `400`, `401`, `403` |

---

## 7. Request & Response Examples

### Register (`POST /api/auth/register`)

```json
{
  "fullName": "Sagir Ahmed",
  "email": "sagir@example.com",
  "password": "ExamplePassword123!",
  "confirmPassword": "ExamplePassword123!"
}
```

Response (`201 Created`):

```json
{
  "message": "Registration successful.",
  "user": {
    "id": "8e4f9b2c-...",
    "fullName": "Sagir Ahmed",
    "email": "sagir@example.com",
    "role": "User"
  }
}
```

### Login (`POST /api/auth/login`)

Response (`200 OK`, plus `Set-Cookie: refreshToken=...; HttpOnly; Secure; SameSite=Strict` and `XSRF-TOKEN=...`):

```json
{
  "accessToken": "<jwt-access-token>",
  "tokenType": "Bearer",
  "expiresIn": 900,
  "user": {
    "id": "8e4f9b2c-...",
    "fullName": "Sagir Ahmed",
    "email": "sagir@example.com",
    "role": "User"
  }
}
```

### Create Task (`POST /api/tasks`)

```json
{
  "title": "Learn ASP.NET Core",
  "description": "Study JWT Authentication and Authorization.",
  "priority": 3,
  "dueDate": "2026-12-05T18:00:00Z"
}
```

Response (`201 Created`):

```json
{
  "id": 1,
  "title": "Learn ASP.NET Core",
  "description": "Study JWT Authentication and Authorization.",
  "status": "Pending",
  "priority": "High",
  "dueDate": "2026-12-05T18:00:00Z",
  "createdAt": "2026-11-26T12:00:00Z",
  "updatedAt": null
}
```

---

## 8. Installation & Configuration Guide

### Prerequisites

* [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (`9.0.x`)
* Microsoft SQL Server or SQL Server LocalDB (`MSSQLLocalDB`)
* `dotnet-ef` CLI tool (`dotnet tool install --global dotnet-ef --version 9.*` or compatible `10.x`)

### Clone, Restore & Configure Secrets

```bash
git clone https://github.com/real-sagirahmed/task-management-rest-api.git
cd task-management-rest-api
dotnet restore
```

Configure the mandatory JWT signing key (>= 32 characters) and optional bootstrap Admin account via **User Secrets** (never commit secrets to Git):

```bash
dotnet user-secrets set "Jwt:SecretKey" "ReplaceWithAStrongRandomSecretKeyAtLeast32Chars!" --project src/TaskManagement.API
dotnet user-secrets set "SeedAdmin:Email" "admin@taskapi.local" --project src/TaskManagement.API
dotnet user-secrets set "SeedAdmin:Password" "AdminPassword123!" --project src/TaskManagement.API
```

Local development database configuration uses `src/TaskManagement.API/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=TaskManagementDb;Trusted_Connection=True;MultipleActiveResultSets=true;Encrypt=True;TrustServerCertificate=True;"
  }
}
```

---

## 9. Database Migration & Running the API

Ensure SQL Server LocalDB is running (`sqllocaldb start MSSQLLocalDB` on Windows), apply migrations, and start the API:

```bash
dotnet ef database update --project src/TaskManagement.API
dotnet run --project src/TaskManagement.API --launch-profile https
```

On startup, `DbSeeder` automatically creates the `Admin` and `User` roles and seeds the bootstrap Admin user if `SeedAdmin:Email` and `SeedAdmin:Password` are configured.

---

## 10. Swagger Documentation & Postman Collection

* **Swagger UI (Development):** `https://localhost:7080/swagger` (includes JWT **Authorize** button and automatic `X-XSRF-TOKEN` forwarding for `/api/auth/*`)
* **Postman Suite (`postman/`):**
  1. Import `postman/TaskManagement.postman_collection.json`
  2. Import `postman/TaskManagement.local.postman_environment.json`
  3. Select **`Task Management API - Local`** and run via **Collection Runner** across `01 - Authentication`, `02 - Tasks`, `03 - Admin`, and `04 - Security Tests`.

---

## 11. Testing Instructions

Run the complete automated test suite (`35` xUnit Unit, Integration, and Security tests using `WebApplicationFactory` + SQLite in-memory):

```bash
dotnet test
```

The test suite in `tests/TaskManagement.Tests` verifies:

* `ExceptionHandlingMiddlewareTests`: `400`, `401`, `403`, `404`, `409`, and `500` secret isolation
* `JwtTokenServiceTests` & `TaskQueryParametersTests`: JWT claims, SHA-256 token hashing, query bounds, and architectural locks
* `TaskServiceTests`: status workflow rules (`BR-13`), ownership isolation, filtering/sorting/pagination
* `AuthEndpointTests`: `AT-01`..`AT-14`, anti-account-enumeration, refresh token rotation + token reuse family revocation, CSRF rejection (`403`), mass-assignment defense (`AZ-09`), and rate limiting (`429`)
* `TasksEndpointTests`: `TC-01`..`TC-12` and Two-User BOLA/IDOR protection (`AZ-04`..`AZ-07`)
* `AdminEndpointTests`: `AZ-01`..`AZ-09`, BFLA (`403`), self-demotion/deactivation guards, and instant token invalidation on deactivation/role change

---

## 12. Screenshots

### Swagger UI Overview

![Swagger UI Overview](docs/screenshots/swagger-overview.png)

---

## 13. Documentation & Roadmap

* Full V1.0 specification & Phase 0 addendum: [docs/TaskDocumentation.md](docs/TaskDocumentation.md)
* Architecture & Phased Roadmap: [docs/TaskRoadmap.md](docs/TaskRoadmap.md)

---

## 14. Future Enhancements (Version 2.0)

* Email verification & password reset workflows
* Task comments, file attachments, and label tagging
* Task assignment & team workspaces
* Audit logging trail & background deadline notifications
* Docker containerization & GitHub Actions CI/CD pipeline

---

## 15. License

This project is licensed under the MIT License — see [LICENSE](LICENSE) for details.
