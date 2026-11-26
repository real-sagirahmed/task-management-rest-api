# Task Management REST API — Portfolio-Grade Project Roadmap

**Reference Specification:** `TaskDocumentation.md` (V1.0)  
**Target Repository:** `task-management-rest-api` (Standalone project at `D:\learn-API\TaskManagement`)  
**Portfolio Purpose:** Intermediate security-focused backend sample for Fiverr **"ASP.NET Core REST API Development"** gig (Authentication, JWT, RBAC, Ownership Isolation)

---

## 1. Strategic Context & Architecture Alignment

`TaskDocumentation.md` defines a security-centric V1.0 specification built on ASP.NET Core 9, Entity Framework Core 9, SQL Server, ASP.NET Core Identity, JWT Bearer Authentication, and Role-Based Access Control (RBAC).

Following the same engineering standard established in Project-01 (`BlogManagement`), this roadmap resolves Phase 0 specification contradictions before writing code and organizes the standalone repository for client/reviewer clarity:

1. **Standalone Isolation:** Built in its own Git repository (`D:\learn-API\TaskManagement`) using `src/`, `tests/`, `docs/`, and `postman/` layout.
2. **Error Architecture Before Endpoints:** Global RFC 9110 `ProblemDetails` middleware and `JwtBearerEvents` (`401`/`403` `application/problem+json`) are established before feature controllers.
3. **Security-by-Default Contracts:** Password verification precedes `IsActive` checks (mitigating Account Enumeration), Refresh Tokens use SHA-256 hashing + `FamilyId` reuse detection + `HttpOnly`/`Secure`/`SameSite=Strict` cookies with Double-Submit CSRF protection (`XSRF-TOKEN` / `X-XSRF-TOKEN`), and Task endpoints strictly resolve `UserId` from validated JWT claims.
4. **Incremental Verification:** Unit tests, `WebApplicationFactory` SQLite in-memory integration tests, and BOLA/BFLA/CSRF/Token-Reuse security tests verify every requirement end-to-end.

---

## 2. Phase 0 — Specification Gaps & Environment Alignment (Locked Decisions)

| Area | Gap / Contradiction in `TaskDocumentation.md` | Locked Resolution & Rationale |
| :--- | :--- | :--- |
| **`TaskStatus` Naming Collision** | Section 7.1 names the enum `TaskStatus`, which collides with `System.Threading.Tasks.TaskStatus` in every `async Task` method. | Name the C# enum `TaskItemStatus` (`Enums/TaskItemStatus.cs`) while preserving `"status"` (`Pending`, `InProgress`, `Completed`, `Cancelled`) in JSON API contracts. |
| **Refresh Token Family Tracking** | Section 8.2 requires revoking the entire associated Token Family on reuse, but Section 6.4 `RefreshTokens` lacked a `FamilyId` column. | Add `FamilyId` (`Guid`, indexed), `ReplacedByTokenHash` (`string?`), and `RevokedReason` (`string?`) to `RefreshToken` so multi-device sessions remain isolated and token replay revokes only the compromised family. |
| **Refresh Token Storage & CSRF** | Section 11.2 omits `refreshToken` from Login JSON and mandates `HttpOnly`/`Secure`/`SameSite` cookies + CSRF for browser clients, while Section 21 left Cookie Jar vs Env Var open. | **Locked:** Deliver refresh tokens strictly via `HttpOnly`, `SameSite=Strict` (`Secure` on HTTPS / non-Dev) cookies scoped to `/api/auth`, paired with Double-Submit CSRF (`XSRF-TOKEN` cookie + `X-XSRF-TOKEN` header validated with `CryptographicOperations.FixedTimeEquals`) on `/auth/refresh` and `/auth/logout`. |
| **Dead `UsersController`** | Sections 10 and 15 list `UsersController.cs`, but zero endpoints belong to it (`/auth/me` is in `AuthController`; `/admin/users` is in `AdminController`). | Remove `UsersController.cs` to avoid dead code; keep `AuthController`, `TasksController`, and `AdminController` (matching Section 4). |
| **Missing Auth & Admin DTOs** | Section 12 omits `Admin` DTOs and Section 10.1 relies on cookie-backed `/auth/refresh` & `/auth/logout`. | Add `AdminUserResponse`, `AdminTaskResponse`, `ChangeUserRoleRequest`, `UpdateUserStatusRequest`, `AdminUserQueryParameters`, `AdminTaskQueryParameters`, `TaskSummaryResponse`, and `TaskStatusResponse` upfront. |
| **Enum Validation & `Priority` Input** | Sections 11.3/11.5 send `"priority": 3` (`int`) while 11.6 sends `"status": "Completed"` (string enum), and responses return string names (`"Pending"`, `"High"`). | Keep `[Range(1, 4)] int Priority` on `CreateTaskRequest`/`UpdateTaskRequest`; use `JsonStringEnumConverter(allowIntegerValues: false)` on `TaskItemStatus` (with `Enum.IsDefined` guard) so invalid strings or numbers return `400 Bad Request`; return string names in responses. |
| **Task State Transitions (`BR-13`)** | Section 7.3 allows `Pending -> InProgress | Cancelled` and `InProgress -> Completed | Cancelled`, forbidding direct return from `Completed`/`Cancelled`. | Enforce explicit transition table in `TaskService`; invalid state transitions throw `ConflictException` (`409 Conflict`). `PUT /api/tasks/{id}` intentionally excludes `Status` so transitions stay locked to `PATCH /api/tasks/{id}/status`. |
| **Account Enumeration vs `AT-08`** | `AT-07` returns `401` on bad password while `AT-08` returns `403` on inactive account. Checking `IsActive` before password verification leaks account existence. | Verify password via `UserManager.CheckPasswordAsync` **before** checking `user.IsActive`. Wrong email or wrong password always returns generic `401`; only valid credentials on an inactive account return `403`. |
| **Instant Deactivation & Role Revocation** | Pure stateless JWT allows a deactivated user or demoted Admin up to 15 min access; logout leaves short-lived access token until expiry (Section 8.3). | Rotate `SecurityStamp` and revoke all active `RefreshTokens` when Admin changes role or deactivates an account; validate `IsActive` and `SecurityStamp` via fast indexed `AsNoTracking()` PK lookup in `JwtBearerEvents.OnTokenValidated`. Normal logout revokes only the refresh family so Section 8.3 stateless logout behavior holds. |
| **Admin Self-Lockout Guard (`BR-15`)** | `BR-15` forbids users changing their own role; an Admin demoting or deactivating themselves can cause administrative lockout. | Reject attempts where `currentAdminId == targetUserId` in `ChangeUserRoleAsync` and `UpdateUserStatusAsync` (`400 Bad Request`). |
| **Query & Pagination Bounds** | Section 10.4 specifies filters/sorting without bounds; Section 10.3 Admin lists lack pagination. | Enforce `pageNumber >= 1`, `1 <= pageSize <= 100` (`MaxPageSize = 100`), allowlisted `sortBy` (`createdAt`, `dueDate`, `priority`, `title`) and `sortOrder` (`asc`, `desc`), plus paginated `PagedResponse<T>` on Admin list endpoints. |
| **Local SQL Server & Folder Layout** | Section 18 uses `Server=.`; Section 15 places projects at root without `src/`/`tests/`. Machine runs SQL Server LocalDB (`MSSQLLocalDB`) and `.NET 9.0.321`. | Mirror `BlogManagement` layout (`src/TaskManagement.API`, `tests/TaskManagement.Tests`, `docs/`, `postman/`) and configure `(localdb)\MSSQLLocalDB;Database=TaskManagementDb;...` in `appsettings.Development.json` with empty placeholder in `appsettings.json`. |

---

## 3. Target Standalone Repository Structure

```text
TaskManagement/                              (Git root: task-management-rest-api)
├── .gitignore
├── LICENSE
├── README.md
├── TaskManagement.sln
├── docs/
│   ├── TaskDocumentation.md
│   └── TaskRoadmap.md
├── postman/
│   ├── TaskManagement.postman_collection.json
│   └── TaskManagement.local.postman_environment.json
├── src/
│   └── TaskManagement.API/
│       ├── Configuration/
│       │   ├── JwtOptions.cs
│       │   ├── RateLimitingOptions.cs
│       │   └── SeedAdminOptions.cs
│       ├── Configurations/
│       │   ├── ApplicationUserConfiguration.cs
│       │   ├── RefreshTokenConfiguration.cs
│       │   └── TaskItemConfiguration.cs
│       ├── Controllers/
│       │   ├── AdminController.cs
│       │   ├── AuthController.cs
│       │   └── TasksController.cs
│       ├── Data/
│       │   ├── ApplicationDbContext.cs
│       │   └── DbSeeder.cs
│       ├── DTOs/
│       │   ├── Admin/
│       │   │   ├── AdminTaskQueryParameters.cs
│       │   │   ├── AdminTaskResponse.cs
│       │   │   ├── AdminUserQueryParameters.cs
│       │   │   ├── AdminUserResponse.cs
│       │   │   ├── ChangeUserRoleRequest.cs
│       │   │   └── UpdateUserStatusRequest.cs
│       │   ├── Auth/
│       │   │   ├── AuthResponse.cs
│       │   │   ├── LoginRequest.cs
│       │   │   ├── RegisterRequest.cs
│       │   │   ├── RegisterResponse.cs
│       │   │   ├── UserProfileResponse.cs
│       │   │   └── UserSummaryDto.cs
│       │   ├── Common/
│       │   │   └── PagedResponse.cs
│       │   └── Tasks/
│       │       ├── ChangeTaskStatusRequest.cs
│       │       ├── CreateTaskRequest.cs
│       │       ├── TaskQueryParameters.cs
│       │       ├── TaskResponse.cs
│       │       ├── TaskStatusResponse.cs
│       │       ├── TaskSummaryResponse.cs
│       │       └── UpdateTaskRequest.cs
│       ├── Enums/
│       │   ├── TaskItemStatus.cs
│       │   └── TaskPriority.cs
│       ├── Exceptions/
│       │   ├── ApiException.cs
│       │   ├── BadRequestException.cs
│       │   ├── ConflictException.cs
│       │   ├── ForbiddenException.cs
│       │   ├── NotFoundException.cs
│       │   └── UnauthorizedException.cs
│       ├── Extensions/
│       │   └── ClaimsPrincipalExtensions.cs
│       ├── Helpers/
│       │   ├── DbExceptionClassifier.cs
│       │   └── RoleNames.cs
│       ├── Middleware/
│       │   └── ExceptionHandlingMiddleware.cs
│       ├── Migrations/
│       ├── Models/
│       │   ├── ApplicationUser.cs
│       │   ├── RefreshToken.cs
│       │   └── TaskItem.cs
│       ├── Services/
│       │   ├── Interfaces/
│       │   │   ├── IAdminService.cs
│       │   │   ├── IAuthService.cs
│       │   │   ├── IJwtTokenService.cs
│       │   │   └── ITaskService.cs
│       │   └── Implementations/
│       │       ├── AdminService.cs
│       │       ├── AuthService.cs
│       │       ├── JwtTokenService.cs
│       │       └── TaskService.cs
│       ├── appsettings.Development.json
│       ├── appsettings.json
│       ├── Program.cs
│       └── TaskManagement.API.csproj
└── tests/
    └── TaskManagement.Tests/
        ├── Integration/
        │   ├── AdminEndpointTests.cs
        │   ├── AuthEndpointTests.cs
        │   ├── CustomWebApplicationFactory.cs
        │   └── TasksEndpointTests.cs
        ├── Middleware/
        │   └── ExceptionHandlingMiddlewareTests.cs
        ├── Services/
        │   ├── JwtTokenServiceTests.cs
        │   ├── TaskQueryParametersTests.cs
        │   └── TaskServiceTests.cs
        ├── TestHelpers/
        │   └── SqliteDbContextScope.cs
        └── TaskManagement.Tests.csproj
```

---

## 4. Phased Build & Commit Plan

1. **Commit 1 (`chore`):** Initialize standalone Git repository, `.gitignore`, `LICENSE`, `TaskManagement.sln`, `docs/` (`TaskDocumentation.md` + `TaskRoadmap.md`), NuGet packages, and clean Swagger setup.
2. **Commit 2 (`feat(data)`):** Implement `ApplicationUser`, `TaskItem`, `RefreshToken` (with `FamilyId`), `TaskItemStatus`, `TaskPriority`, Fluent EF configurations, `ApplicationDbContext`, `DbSeeder`, and verified SQL Server LocalDB `InitialCreate` migration.
3. **Commit 3 (`feat(auth)`):** Implement RFC 9110 `ProblemDetails` global error middleware, typed `JwtOptions`, `JwtTokenService`, `AuthService` (Registration, Login, Refresh Rotation + Reuse Family Revocation, Logout, Profile), `HttpOnly` + Double-Submit CSRF cookies, Auth Rate Limiting, and `AuthController`.
4. **Commit 4 (`feat(tasks)`):** Implement `TaskService` (strict JWT `UserId` ownership, DB-level filtering/search/sorting/pagination projections, status transition rules) and `TasksController`.
5. **Commit 5 (`feat(admin)`):** Implement `AdminService` (paginated user/task inspection, role & status management with self-lockout protection + instant token/stamp revocation) and `AdminController`.
6. **Commit 6 (`test`):** Implement automated unit, integration, and security tests (`AT-01`..`AT-14`, `AZ-01`..`AZ-09`, `TC-01`..`TC-12`, BOLA, BFLA, CSRF, Token Reuse, Mass Assignment, Rate Limiting).
7. **Commit 7 (`docs`):** Add Postman Collection + Local Environment (`01 - Authentication`, `02 - Tasks`, `03 - Admin`, `04 - Security Tests`) and portfolio `README.md`.
