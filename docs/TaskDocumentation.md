# **Project-02: Task Management REST API — Complete Documentation**

Through this project, we will implement **User Registration, Login, JWT Authentication, Role-Based Authorization, and User-specific Data Access** just like a real-world Software Development Client Project.

In Project-01 (Blog Management REST API), we learned CRUD, Entity Framework Core, SQL Server, DTO, Validation, and Layered Architecture.

In Project-02, we will leverage that knowledge to build a Secure REST API.

Here, creating Task CRUD is not the sole goal. We will implement the complete Security Workflow—how a User creates an Account, logs in, receives a Token, and accesses their authorized Data.

# **Task Management REST API**

Secure Task Management Backend Application

Intermediate  
JWT Authentication  
RBAC  
ASP.NET Core 9

| Component | Technology |
| ----- | ----- |
| Framework | ASP.NET Core 9 Web API |
| Language | C\# |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core 9 |
| Authentication | ASP.NET Core Identity |
| Authorization | Role-Based Authorization |
| Token | JWT Bearer |
| API Documentation | Swagger / OpenAPI |
| API Testing | Postman |
| Automated Testing | xUnit |
| IDE | Visual Studio Code |
| Version Control | Git & GitHub |

## **1\. Project Overview**

Task Management REST API is a Backend Application through which multiple Users can create, manage, and track their personal Tasks.

There will be two primary Roles here:

1. **Admin:** Will manage specific Administrative tasks for User and Task Management.  
2. **User:** Can create, view, Update, and Delete their own Tasks.

Task Data for each User will be stored separately.

Example:

* User A can view their own Tasks.  
* User B can view their own Tasks.  
* User A cannot modify User B's Tasks in any way.  
* Administrative Endpoints designated for Admin can only be used by Admin.

## **2\. Project Objectives**

The skills you will develop after completing this project:

| No. | Learning Objective |
| ----- | ----- |
| 01 | Building User Registration API |
| 02 | Building Secure Login System |
| 03 | Password Hashing & Verification |
| 04 | Generating JWT Access Token |
| 05 | JWT Bearer Authentication |
| 06 | Role-Based Authorization |
| 07 | Using ASP.NET Core Identity |
| 08 | User-specific Data Access |
| 09 | Task CRUD Operations |
| 10 | Task Status Management |
| 11 | Refresh Token & Logout |
| 12 | Secure API Testing |
| 13 | Unit & Integration Testing |
| 14 | Creating GitHub Portfolio |

## **3\. Project Scope**

### **3.1 Authentication Module**

| ID | Feature | Description |
| ----- | ----- | ----- |
| AUTH-01 | User Registration | Create new Account |
| AUTH-02 | User Login | Login with Email and Password |
| AUTH-03 | JWT Generation | Create Access Token |
| AUTH-04 | Refresh Token | Obtain new Access Token |
| AUTH-05 | Logout | Revoke Refresh Token |
| AUTH-06 | Get Profile | View Logged-in User Profile |
| AUTH-07 | Password Security | Secure Password Hashing |

### **3.2 Authorization Module**

| ID | Feature | Description |
| ----- | ----- | ----- |
| AZ-01 | Role Management | Admin and User Role |
| AZ-02 | Admin Access | Admin-only Endpoint |
| AZ-03 | User Access | Authenticated User Endpoint |
| AZ-04 | Ownership Check | Access to own Task |
| AZ-05 | Unauthorized Access | 403 on Access Denied |

### **3.3 Task Management Module**

| ID | Feature | Description |
| ----- | ----- | ----- |
| TASK-01 | Create Task | Create new Task |
| TASK-02 | Get All Tasks | Own Task List |
| TASK-03 | Get Task by ID | Specific Task |
| TASK-04 | Update Task | Task Update |
| TASK-05 | Delete Task | Task Delete |
| TASK-06 | Change Status | Change Task Status |
| TASK-07 | Filtering | Filter by Status |
| TASK-08 | Pagination | Page and Page Size |
| TASK-09 | Sorting | Sort by Due Date and Created Date |

### **3.4 Admin Module**

| ID | Feature | Description |
| ----- | ----- | ----- |
| ADM-01 | Get All Users | List of all Users |
| ADM-02 | Get User by ID | Specific User |
| ADM-03 | Manage User Role | Change User Role |
| ADM-04 | View All Tasks | View Tasks of all Users |
| ADM-05 | User Status Management | Activate/Deactivate Account |

**Scope restriction:** Admin's Task Management features will reside in a separate Administrative Endpoint. The regular User's Task Endpoint will never expose another User's Data.

## **4\. System Architecture**

We will maintain the Layered Architecture from Project-01.

**Client Layer**

Postman / Frontend Application

**Authentication Middleware**

JWT Token Validation

**Authorization Middleware**

Role & Policy Verification

**Controller Layer**

AuthController · TasksController · AdminController

**Service Layer**

Authentication · Task Business Logic · User Management

**Data Access Layer**

EF Core · Identity DbContext

**SQL Server**

Users · Roles · Tasks · RefreshTokens

### **Responsibilities of each Architecture Layer**

| Layer | Responsibility |
| ----- | ----- |
| Controllers | HTTP Request and Response |
| Services | Business Logic |
| DTOs | Request/Response Data Structure |
| Models | Database Entities |
| Data | EF Core DbContext |
| Middleware | Exception Handling |
| Identity | User & Password Management |
| JWT | Token Creation & Validation |

**Architectural Decision:** We will use ASP.NET Core Identity because creating a custom Authentication System for User Registration, Password Hashing, Role Management, and User Validation would introduce unnecessary risks.

## **5\. User Roles & Permissions**

In this project, we will use Role-Based Access Control (RBAC).

### **5.1 Role Definition**

**Admin**

Full Administrative Access

Admin can:

* View all Users.  
* Change User Roles.  
* Activate/Deactivate User Accounts.  
* View Tasks of all Users.  
* Manage their own Tasks.  
  **User**  
  Personal Access  
  User can:  
* View their own Profile.  
* Create their own Tasks.  
* View their own Tasks.  
* Update their own Tasks.  
* Delete their own Tasks.  
* Change their own Task Status.

### **5.2 Permission Matrix**

| Operation | Admin | User |
| ----- | ----- | ----- |
| Register | Yes | Yes |
| Login | Yes | Yes |
| View Own Profile | Yes | Yes |
| Create Own Task | Yes | Yes |
| View Own Tasks | Yes | Yes |
| Update Own Task | Yes | Yes |
| Delete Own Task | Yes | Yes |
| View All Users | Yes | No |
| View All Tasks | Yes | No |
| Change User Role | Yes | No |
| Deactivate User | Yes | No |
| View Another User's Task | Yes\* | No |

\*Admin will have a separate Administrative Endpoint and authorized Access Policy.

### **5.3 Important Security Rule**

Users cannot specify their own Role via the Registration Request.

For example, if someone sends this Request:

```
{
  "fullName": "Test User",
  "email": "test@example.com",
  "password": "ExamplePassword123!",
  "role": "Admin"
}
```

Even then, the API will not make them an Admin.

During Registration, the Server will automatically assign the `User` Role.

Admin Accounts must be created via a secure Bootstrap/Seed Process or an authorized Administrative Process, not through the Public Registration Endpoint.

## **6\. Database Design**

Database Name: `TaskManagementDb`

We will use ASP.NET Core Identity's Standard Tables alongside our custom Task and Refresh Token Tables.

### **6.1 Database Tables**

| Table | Purpose |
| ----- | ----- |
| AspNetUsers | User Account |
| AspNetRoles | Role Information |
| AspNetUserRoles | User-Role Relationship |
| AspNetUserClaims | User Claims |
| AspNetRoleClaims | Role Claims |
| AspNetUserLogins | External Login |
| AspNetUserTokens | Identity Tokens |
| Tasks | User Tasks |
| RefreshTokens | Refresh Token Management |

All Standard Tables of Identity do not need to be created manually from the start. EF Core Migration will generate them.

### **6.2 ApplicationUser Entity**

We will derive `ApplicationUser` from `IdentityUser`.

| Property | Data Type | Description |
| ----- | ----- | ----- |
| Id | string | Primary Key |
| FullName | string | User Name |
| Email | string | Email Address |
| UserName | string | Login Identity |
| PasswordHash | string | Hashed Password |
| IsActive | bool | Account Status |
| CreatedAt | DateTime | Registration Time |

`Id`, `Email`, `UserName`, `PasswordHash`, etc., will be inherited from Identity. We will only add necessary Custom Properties.

### **6.3 Task Entity**

| Column | Data Type | Constraint |
| ----- | ----- | ----- |
| Id | int | Primary Key, Identity |
| Title | nvarchar(200) | Required |
| Description | nvarchar(2000) | Nullable |
| Status | int | Required |
| Priority | int | Required |
| DueDate | datetime2 | Nullable |
| CreatedAt | datetime2 | Required |
| UpdatedAt | datetime2 | Nullable |
| UserId | nvarchar(450) | Foreign Key |

Here, `UserId` is the Owner of the Task.

Example:

| Id | Title | Status | UserId |
| ----- | ----- | ----- | ----- |
| 1 | Learn C\# | Pending | USER-A |
| 2 | Build REST API | InProgress | USER-A |
| 3 | Practice SQL | Completed | USER-B |

User A can only view the first and second Tasks. User B can only view the third Task.

### **6.4 RefreshTokens Entity**

| Column | Data Type | Constraint |
| ----- | ----- | ----- |
| Id | int | Primary Key |
| UserId | string | Foreign Key |
| TokenHash | string | Required |
| ExpiresAt | DateTime | Required |
| CreatedAt | DateTime | Required |
| RevokedAt | DateTime | Nullable |

We will not store the Raw Value of the Refresh Token in the Database; we will store the Hash.

### **6.5 Entity Relationship Diagram**

**AspNetUsers**

PK: Id

Email · FullName · IsActive

1 : N

**Tasks**

FK: UserId

Title · Status · Priority

1 : N

**RefreshTokens**

FK: UserId

TokenHash · ExpiresAt

**AspNetRoles**

PK: Id

Name · NormalizedName

The Many-to-Many Relationship between Users and Roles will be managed via the AspNetUserRoles Table.

## **7\. Task Status & Priority Management**

We will use two Enums for Task Management.

### **7.1 TaskStatus**

```
public enum TaskStatus
{
    Pending = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}
```

| Status | Meaning |
| ----- | ----- |
| Pending | Work not started |
| InProgress | Work in progress |
| Completed | Work completed |
| Cancelled | Work cancelled |

### **7.2 TaskPriority**

```
public enum TaskPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}
```

| Priority | Meaning |
| ----- | ----- |
| Low | Low importance |
| Medium | Medium importance |
| High | High importance |
| Critical | Critical importance |

### **7.3 Task Status Transition**

A Task's Status can transition as follows:

```
Pending
   |
   v
InProgress
   |
   v
Completed
```

Additionally, it can be Cancelled from Pending or InProgress.

A Completed or Cancelled Task cannot be set back to Pending through a standard Status Update. If needed, a separate Reopen Business Rule can be added in the future.

We will enforce these Transition Rules in the Service Layer.

## **8\. Authentication Workflow**

Authentication verifies who the User is.

Our Authentication Workflow:

1. **Registration**  
   User will send Name, Email, and Password.  
2. **Password Hashing**  
   ASP.NET Core Identity will hash the Password.  
3. **User Creation**  
   User Account will be created in SQL Server and User Role will be assigned.  
4. **Login**  
   Email and Password will be verified.  
5. **JWT Generation**  
   Server will create a Signed Access Token and Refresh Token.  
6. **Authenticated Request**  
   Client will send Access Token.  
7. **Token Validation**  
   Server will validate Signature, Issuer, Audience, and Expiration.  
8. **Authorization**  
   Role and Resource Ownership will be verified.

### **8.1 JWT Access Token**

Three parts of JWT:

```
Header.Payload.Signature
```

*   
  Header: Token Type and Signing Algorithm.  
* Payload: Claims, User ID, Role, Expiration.  
* Signature: Verification of Token Integrity.

Example Claims:

```
{
  "sub": "USER-123",
  "email": "user@example.com",
  "role": "User",
  "iss": "TaskManagementAPI",
  "aud": "TaskManagementClient",
  "exp": 1795680000
}
```

This is merely an example of JWT Payload. The Server will determine the actual Claims and expiration time frame in the real Token.

**Security Note:** JWT Payload is typically not encrypted; it is Base64URL encoded. Therefore, Passwords or sensitive personal information should never be stored inside the Token.

### **8.2 Token Lifetime**

Recommended Initial Configuration:

| Token | Lifetime |
| ----- | ----- |
| Access Token | 15 Minutes |
| Refresh Token | 7 Days |

A new Access Token can be acquired using the Refresh Token.

Token Rotation will occur on each Refresh:

1. Validation of old Refresh Token.  
2. Validation of Token Expiration.  
3. Revocation of Token.  
4. Generation of new Access Token.  
5. Generation of new Refresh Token.

If a Refresh Token is used a second time, it will be treated as potential Token Reuse, and mechanisms will be in place to revoke the entire associated Token Family.

### **8.3 Logout**

The Refresh Token will be Revoked upon Logging out.

Since Access Tokens are stateless, logging out does not automatically render them invalid instantly; they may remain valid until their expiration. This behavior must be clearly documented and maintained in the Client Application.

## **9\. Authorization Workflow**

Authorization determines which Resources an Authenticated User is allowed to use.

### **Authentication vs Authorization**

| Authentication | Authorization |
| ----- | ----- |
| Who are you? | What can you do? |
| Login Verification | Permission Verification |
| JWT Validation | Role/Policy Check |
| 401 Unauthorized | 403 Forbidden |

### **9.1 Role-Based Authorization**

Admin Endpoint:

```
[Authorize(Roles = "Admin")]
[HttpGet("users")]
public IActionResult GetUsers()
{
    return Ok();
}
```

Authenticated User Endpoint:

```
[Authorize]
[HttpGet("profile")]
public IActionResult GetProfile()
{
    return Ok();
}
```

### **9.2 User-specific Data Access**

This is the most critical Security Requirement of the Project.

Incorrect Method:

```
var task = await _context.Tasks
    .FirstOrDefaultAsync(x => x.Id == id);
```

This Query does not verify the Task Owner.

Correct Method:

```
var userId = User.FindFirst(
    System.Security.Claims.ClaimTypes.NameIdentifier
)?.Value;

var task = await _context.Tasks
    .FirstOrDefaultAsync(
        x => x.Id == id && x.UserId == userId,
        cancellationToken
    );
```

Here, `UserId` will be retrieved from validated JWT Claims.

**Never trust a UserId obtained from a Client Request Body or Query Parameter as ultimate proof of Ownership.**

This rule is vital in preventing security vulnerabilities such as Broken Object Level Authorization (BOLA/IDOR).

## **10\. API Endpoint Specification**

Base URL:

```
https://localhost:7080/api
```

We will divide our API into four main Controllers:

* AuthController  
* TasksController  
* AdminController  
* UsersController

### **10.1 Authentication API**

| Method | Endpoint | Description | Success |
| ----- | ----- | ----- | ----- |
| POST | `/auth/register` | Registration | 201 |
| POST | `/auth/login` | Login | 200 |
| POST | `/auth/refresh` | Refresh Token | 200 |
| POST | `/auth/logout` | Logout | 204 |
| GET | `/auth/me` | Current User Profile | 200 |

### **10.2 Task Management API**

| Method | Endpoint | Description | Success |
| ----- | ----- | ----- | ----- |
| POST | `/tasks` | Create Task | 201 |
| GET | `/tasks` | Get Own Tasks | 200 |
| GET | `/tasks/{id}` | Get Own Task by ID | 200 |
| PUT | `/tasks/{id}` | Update Own Task | 204 |
| PATCH | `/tasks/{id}/status` | Change Task Status | 200 |
| DELETE | `/tasks/{id}` | Delete Own Task | 204 |

All Task Endpoints will include `[Authorize]` and perform User-specific Ownership Checks.

### **10.3 Admin API**

| Method | Endpoint | Description | Success |
| ----- | ----- | ----- | ----- |
| GET | `/admin/users` | Get All Users | 200 |
| GET | `/admin/users/{id}` | Get User by ID | 200 |
| PUT | `/admin/users/{id}/role` | Change User Role | 204 |
| PATCH | `/admin/users/{id}/status` | Activate/Deactivate User | 204 |
| GET | `/admin/tasks` | View All Tasks | 200 |

These Endpoints will use:

```
[Authorize(Roles = "Admin")]
```

as an attribute.

### **10.4 Task Query Parameters**

```
GET /api/tasks?status=InProgress&priority=High&pageNumber=1&pageSize=10&sortBy=dueDate&sortOrder=asc
```

| Parameter | Example | Description |
| ----- | ----- | ----- |
| status | Pending | Status Filter |
| priority | High | Priority Filter |
| search | API | Title Search |
| pageNumber | 1 | Page Number |
| pageSize | 10 | Page Size |
| sortBy | dueDate | Sorting Field |
| sortOrder | asc | Sorting Direction |

User Task Queries will always be filtered by their `UserId`.

## **11\. API Request & Response Examples**

### **11.1 User Registration**

POST  
`/api/auth/register`

Request:

```
{
  "fullName": "Sagir Ahmed",
  "email": "sagir@example.com",
  "password": "ExamplePassword123!",
  "confirmPassword": "ExamplePassword123!"
}
```

Success: `201 Created`

```
{
  "message": "Registration successful.",
  "user": {
    "id": "USER-123",
    "fullName": "Sagir Ahmed",
    "email": "sagir@example.com",
    "role": "User"
  }
}
```

Passwords will not be returned in the Response.

### **11.2 User Login**

POST  
`/api/auth/login`

Request:

```
{
  "email": "sagir@example.com",
  "password": "ExamplePassword123!"
}
```

Success: `200 OK`

```
{
  "accessToken": "<jwt-access-token>",
  "tokenType": "Bearer",
  "expiresIn": 900,
  "user": {
    "id": "USER-123",
    "fullName": "Sagir Ahmed",
    "email": "sagir@example.com",
    "role": "User"
  }
}
```

Refresh Tokens will be managed in secure Cookies or via a secure Token Storage Strategy appropriate for the Client. For Browser Clients in this project, we will use `HttpOnly`, `Secure`, and proper `SameSite` Cookies, considering CSRF protection for Refresh Endpoints.

### **11.3 Create Task**

POST  
`/api/tasks`

Header:

```
Authorization: Bearer <access-token>
Content-Type: application/json
```

Request:

```
{
  "title": "Learn ASP.NET Core",
  "description": "Study JWT Authentication and Authorization.",
  "priority": 3,
  "dueDate": "2026-12-05T18:00:00Z"
}
```

Success: `201 Created`

```
{
  "id": 1,
  "title": "Learn ASP.NET Core",
  "description": "Study JWT Authentication and Authorization.",
  "status": "Pending",
  "priority": "High",
  "dueDate": "2026-12-05T18:00:00Z",
  "createdAt": "2026-11-26T05:00:00Z",
  "updatedAt": null
}
```

Here, the Client did not send a `UserId`. The Server extracted the UserId from JWT Claims to assign Task Ownership.

### **11.4 Get Own Tasks**

GET  
`/api/tasks`

Header:

```
Authorization: Bearer <access-token>
```

Response:

```
{
  "items": [
    {
      "id": 1,
      "title": "Learn ASP.NET Core",
      "status": "Pending",
      "priority": "High"
    },
    {
      "id": 2,
      "title": "Build Task API",
      "status": "InProgress",
      "priority": "Critical"
    }
  ],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 2,
  "totalPages": 1
}
```

Only Tasks belonging to the Logged-in User will be returned.

### **11.5 Update Task**

PUT  
`/api/tasks/1`

```
{
  "title": "Master ASP.NET Core",
  "description": "Complete JWT Authentication implementation.",
  "priority": 4,
  "dueDate": "2026-12-10T18:00:00Z"
}
```

Success: `204 No Content`

### **11.6 Change Task Status**

PATCH  
`/api/tasks/1/status`

```
{
  "status": "Completed"
}
```

Success: `200 OK`

```
{
  "id": 1,
  "status": "Completed",
  "updatedAt": "2026-11-26T06:00:00Z"
}
```

An invalid Status Transition will return `400 Bad Request` or `409 Conflict` for specific Business Conflicts.

### **11.7 Delete Task**

DELETE  
`/api/tasks/1`

Success: `204 No Content`

If a Task belongs to another User, it will return `404 Not Found` to regular Users to avoid revealing the existence of other Users' Resources.

## **12\. DTO Design & Validation**

We will use DTOs to control Client Requests and Responses.

### **12.1 RegisterRequest**

```
using System.ComponentModel.DataAnnotations;

public record RegisterRequest(
    [Required]
    [StringLength(100, MinimumLength = 2)]
    string FullName,

    [Required]
    [EmailAddress]
    string Email,

    [Required]
    [MinLength(8)]
    string Password,

    [Required]
    string ConfirmPassword
);
```

Whether Password and ConfirmPassword match should be verified with a separate Validation Rule.

### **12.2 LoginRequest**

```
using System.ComponentModel.DataAnnotations;

public record LoginRequest(
    [Required]
    [EmailAddress]
    string Email,

    [Required]
    string Password
);
```

### **12.3 CreateTaskRequest**

```
using System.ComponentModel.DataAnnotations;

public record CreateTaskRequest(
    [Required]
    [StringLength(200, MinimumLength = 3)]
    string Title,

    [StringLength(2000)]
    string? Description,

    [Range(1, 4)]
    int Priority,

    DateTime? DueDate
);
```

### **12.4 UpdateTaskRequest**

```
using System.ComponentModel.DataAnnotations;

public record UpdateTaskRequest(
    [Required]
    [StringLength(200, MinimumLength = 3)]
    string Title,

    [StringLength(2000)]
    string? Description,

    [Range(1, 4)]
    int Priority,

    DateTime? DueDate
);
```

### **12.5 ChangeTaskStatusRequest**

```
public record ChangeTaskStatusRequest(
    TaskStatus Status
);
```

In practical implementation, we will ensure that JSON payloads only accept defined Enum values for Status.

### **12.6 Validation Rules**

| Field | Validation |
| ----- | ----- |
| FullName | Required, 2–100 Characters |
| Email | Required, Valid Email |
| Password | Minimum 8 Characters, Identity Password Policy |
| ConfirmPassword | Match with Password |
| Title | Required, 3–200 Characters |
| Description | Optional, Maximum 2000 |
| Priority | 1–4 |
| DueDate | Valid Date |
| Status | Defined Enum Value |

We will use Identity Password Policy for Passwords. Minimum length alone is insufficient for security.

## **13\. Business Rules**

| ID | Business Rule |
| ----- | ----- |
| BR-01 | Email must be Unique |
| BR-02 | Default Role during Registration will be User |
| BR-03 | Admin cannot be created via Public Registration |
| BR-04 | Password must never be Stored as Plain Text |
| BR-05 | Credentials will be verified during Login |
| BR-06 | Inactive User cannot Login |
| BR-07 | Access Token will have Expiration |
| BR-08 | Refresh Token Rotation will occur |
| BR-09 | User can only Access their own Task |
| BR-10 | Server determines UserId upon Task Creation |
| BR-11 | Default Status will be Pending upon Task Creation |
| BR-12 | UpdatedAt will change when Task is Updated |
| BR-13 | Completed Task cannot be directly set to Pending |
| BR-14 | Invalid Status Value cannot be accepted |
| BR-15 | User cannot change their own Role |
| BR-16 | User Management cannot be performed without Admin role |
| BR-17 | Another User's Task cannot be Updated/Deleted |
| BR-18 | Revoked Refresh Token cannot be reused |

## **14\. Error Handling Strategy**

We will use ASP.NET Core `ProblemDetails` to keep API Error Responses consistent.

Example:

```
{
  "type": "about:blank",
  "title": "Unauthorized",
  "status": 401,
  "detail": "Authentication is required."
}
```

### **HTTP Status Code Reference**

| Status | Meaning | Scenario |
| ----- | ----- | ----- |
| 200 | OK | Login / GET |
| 201 | Created | Registration / Task Creation |
| 204 | No Content | Delete / Update / Logout |
| 400 | Bad Request | Validation Failure |
| 401 | Unauthorized | Missing/Invalid Token |
| 403 | Forbidden | Insufficient Permission |
| 404 | Not Found | Resource Missing |
| 409 | Conflict | Duplicate Email / Business Conflict |
| 500 | Internal Server Error | Unexpected Error |

We will provide the same Generic Error Message for Invalid Email or Password upon Login to mitigate Account Enumeration risks.

## **15\. Recommended Project Folder Structure**

We will use a maintainable Layered Structure for our Project.

```
TaskManagement/
│
├── TaskManagement.sln
│
├── TaskManagement.API/
│   │
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── TasksController.cs
│   │   ├── AdminController.cs
│   │   └── UsersController.cs
│   │
│   ├── Data/
│   │   └── ApplicationDbContext.cs
│   │
│   ├── Models/
│   │   ├── ApplicationUser.cs
│   │   ├── TaskItem.cs
│   │   └── RefreshToken.cs
│   │
│   ├── Enums/
│   │   ├── TaskStatus.cs
│   │   └── TaskPriority.cs
│   │
│   ├── DTOs/
│   │   ├── Auth/
│   │   │   ├── RegisterRequest.cs
│   │   │   ├── LoginRequest.cs
│   │   │   ├── AuthResponse.cs
│   │   │   └── UserProfileResponse.cs
│   │   │
│   │   ├── Tasks/
│   │   │   ├── CreateTaskRequest.cs
│   │   │   ├── UpdateTaskRequest.cs
│   │   │   ├── ChangeTaskStatusRequest.cs
│   │   │   └── TaskResponse.cs
│   │   │
│   │   └── Common/
│   │       └── PagedResponse.cs
│   │
│   ├── Services/
│   │   ├── Interfaces/
│   │   │   ├── IAuthService.cs
│   │   │   ├── IJwtTokenService.cs
│   │   │   ├── ITaskService.cs
│   │   │   └── IAdminService.cs
│   │   │
│   │   └── Implementations/
│   │       ├── AuthService.cs
│   │       ├── JwtTokenService.cs
│   │       ├── TaskService.cs
│   │       └── AdminService.cs
│   │
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs
│   │
│   ├── Migrations/
│   │
│   ├── Program.cs
│   ├── appsettings.json
│   └── TaskManagement.API.csproj
│
├── TaskManagement.Tests/
│   ├── Services/
│   ├── Controllers/
│   ├── Integration/
│   └── TaskManagement.Tests.csproj
│
├── .gitignore
└── README.md
```

**Architecture Decision:** We will not add extra layers by creating separate Class Libraries in this Project initially. We will clearly separate responsibilities within a single API Project first. If the project expands, it can be refactored into distinct Application, Domain, and Infrastructure Projects.

## **16\. Required NuGet Packages**

| Package | Purpose |
| ----- | ----- |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | Identity ও EF Core Integration |
| Microsoft.AspNetCore.Authentication.JwtBearer | JWT Authentication |
| Microsoft.EntityFrameworkCore.SqlServer | SQL Server Provider |
| Microsoft.EntityFrameworkCore.Design | EF Core Migration |
| Swashbuckle.AspNetCore | Swagger UI |
| Microsoft.NET.Test.Sdk | Test Runner |
| xunit | Unit Testing |
| xunit.runner.visualstudio | Test Integration |

### **Installation Commands**

API Project Directory থেকে:

```
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore --version 9.*
```

```
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 9.*
```

```
dotnet add package Microsoft.EntityFrameworkCore.SqlServer --version 9.*
```

```
dotnet add package Microsoft.EntityFrameworkCore.Design --version 9.*
```

```
dotnet add package Swashbuckle.AspNetCore
```

EF Core Tool:

```
dotnet tool install --global dotnet-ef --version 9.*
```

If previously installed:

```
dotnet tool update --global dotnet-ef --version 9.*
```

All EF Core-related Packages must be kept on the same Major Version.

## **17\. JWT Configuration**

For JWT Configuration, we will keep non-sensitive settings in `appsettings.json`.

```
{
  "Jwt": {
    "Issuer": "TaskManagementAPI",
    "Audience": "TaskManagementClient",
    "AccessTokenExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  }
}
```

The JWT Signing Key will not be stored here.

In the Development Environment, we will use User Secrets:

```
dotnet user-secrets init
```

```
dotnet user-secrets set "Jwt:SecretKey" "YOUR-SECURE-SECRET-KEY"
```

In the Production Environment, Secret Manager or Environment Variables must be utilized.

### **JWT Validation Requirements**

The following items must be verified during JWT Bearer Authentication:

* Signing Key  
* Issuer  
* Audience  
* Token Lifetime  
* Expiration  
* Signature

When using HMAC SHA-256 as the signing algorithm, a sufficiently strong Random Secret Key is required.

JWT Secret Keys must never be stored in Source Code or a GitHub Repository.

## **18\. Database Configuration**

Local Development Example of SQL Server Connection String:

```
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=TaskManagementDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Modify `Server` according to your SQL Server Instance.

### **ApplicationDbContext**

```
public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
}
```

By using `IdentityDbContext`, Identity's User, Role, and other Standard Tables will be managed in the same Database.

### **Migration Commands**

```
dotnet ef migrations add InitialCreate
```

```
dotnet ef database update
```

This will generate necessary Tables in SQL Server.

### **Database Seeding**

Upon initial Database creation:

1. Admin Role will be created.  
2. User Role will be created.  
3. Admin Account will be created if authorized Bootstrap Configuration is present.

Admin Passwords must not be hardcoded in Source Code. Bootstrap Secrets or secure Deployment Configurations should be used.

## **19\. Security Requirements**

Security is the most crucial part of this Project.

| Security Area | Implementation |
| ----- | ----- |
| Password Storage | ASP.NET Core Identity Password Hasher |
| Authentication | JWT Bearer |
| Authorization | RBAC |
| Ownership | Server-side UserId Check |
| Token Expiration | Short-lived Access Token |
| Refresh Token | Hash \+ Rotation \+ Revocation |
| Secret Management | User Secrets / Environment Variables |
| SQL Injection | EF Core Parameterized Queries |
| Input Validation | Data Annotations \+ Business Validation |
| Error Handling | ProblemDetails |
| HTTPS | Enforce HTTPS |
| Account Security | Inactive Account Blocking |
| Logging | Sensitive Data Exclusion |

### **Specific Security Vulnerabilities to Test**

**1\. Broken Object Level Authorization (BOLA)**

User A must not be able to view or modify User B's Task.

**2\. Broken Function Level Authorization (BFLA)**

Regular Users must not be able to access Admin Endpoints.

**3\. Mass Assignment**

Clients must not be able to change their Role, UserId, or IsActive state via Request Body.

**4\. Token Replay**

A Revoked Refresh Token must not grant a new Access Token.

**5\. Account Enumeration**

Upon Login Failure, whether the Email exists must not be disclosed.

**6\. Brute-force Protection**

Rate Limiting must be applied to the Login Endpoint.

**7\. CSRF Protection**

Proper CSRF Protection must be applied to Refresh/Logout Endpoints if Refresh Tokens are stored in Browser Cookies.

## **20\. Testing Strategy**

We will perform three types of Testing:

1. Unit Testing  
2. Integration Testing  
3. Security Testing

### **20.1 Authentication Test Cases**

| ID | Scenario | Expected |
| ----- | ----- | ----- |
| AT-01 | Valid Registration | 201 |
| AT-02 | Duplicate Email | 409 |
| AT-03 | Invalid Email | 400 |
| AT-04 | Weak Password | 400 |
| AT-05 | Password Mismatch | 400 |
| AT-06 | Valid Login | 200 |
| AT-07 | Invalid Password | 401 |
| AT-08 | Inactive Account Login | 403 |
| AT-09 | Missing Token | 401 |
| AT-10 | Expired Token | 401 |
| AT-11 | Valid Refresh Token | 200 |
| AT-12 | Revoked Refresh Token | 401 |
| AT-13 | Invalid Refresh Token | 401 |
| AT-14 | Logout | 204 |

### **20.2 Authorization Test Cases**

| ID | Scenario | Expected |
| ----- | ----- | ----- |
| AZ-01 | Admin Access Admin Endpoint | Allowed |
| AZ-02 | User Access Admin Endpoint | 403 |
| AZ-03 | Anonymous Access Protected Endpoint | 401 |
| AZ-04 | User Access Own Task | Allowed |
| AZ-05 | User Access Another User's Task | 404 |
| AZ-06 | User Update Another User's Task | 404 |
| AZ-07 | User Delete Another User's Task | 404 |
| AZ-08 | User Change Own Role | Rejected |
| AZ-09 | User Register with Admin Role | Role Remains User |

### **20.3 Task Test Cases**

| ID | Scenario | Expected |
| ----- | ----- | ----- |
| TC-01 | Create Valid Task | 201 |
| TC-02 | Create Task without Title | 400 |
| TC-03 | Get Own Tasks | 200 |
| TC-04 | Get Non-existing Task | 404 |
| TC-05 | Update Own Task | 204 |
| TC-06 | Delete Own Task | 204 |
| TC-07 | Change Task Status | 200 |
| TC-08 | Invalid Task Status | 400 |
| TC-09 | Invalid Status Transition | 400 / 409 |
| TC-10 | Filter by Status | 200 |
| TC-11 | Filter by Priority | 200 |
| TC-12 | Pagination | 200 |

### **20.4 Integration Testing Scenario**

Most Critical Test Scenario:

**Two-User Ownership Security Test**

1. Create an Admin Account.  
2. Register and Login as User A.  
3. Register and Login as User B.  
4. Create a Task as User A.  
5. Create a separate Task as User B.  
6. Attempt to Access User B's Task ID using User A's Token.  
7. Attempt to Update and Delete as well.

Expected Result

User A must not be able to Access, Update, or Delete User B's Task under any circumstances. In every case, a `404 Not Found` should be returned.

If this Test passes, a key Security Requirement regarding User-specific Data Access is verified.

## **21\. Postman Collection Structure**

We will create the following Collection in Postman:

```
Task Management API
│
├── 01 - Authentication
│   ├── Register
│   ├── Login
│   ├── Refresh Token
│   ├── Logout
│   └── Get My Profile
│
├── 02 - Tasks
│   ├── Create Task
│   ├── Get All Tasks
│   ├── Get Task By ID
│   ├── Update Task
│   ├── Change Task Status
│   └── Delete Task
│
├── 03 - Admin
│   ├── Get All Users
│   ├── Get User By ID
│   ├── Change User Role
│   ├── Update User Status
│   └── Get All Tasks
│
└── 04 - Security Tests
    ├── Missing Token
    ├── Invalid Token
    ├── Expired Token
    ├── User Access Admin API
    └── Cross User Task Access
```

Postman Environment Variables:

| Variable | Purpose |
| ----- | ----- |
| baseUrl | API Base URL |
| accessToken | Current Access Token |
| refreshToken | Refresh Token |
| adminToken | Admin Access Token |
| userAToken | User A Access Token |
| userBToken | User B Access Token |
| taskId | Task Identifier |

If Refresh Tokens are stored in HttpOnly Cookies, we will manage them via Postman Cookie Jar; Raw Refresh Tokens will not be kept in standard Environment Variables.

## **22\. Development Roadmap — ২১টি Hands-on Session**

We will build this Project across 21 Sessions. Each Session will include:

* Lesson ও Technical Explanation  
* C\# Code Implementation  
* Code-এর Word-by-Word Explanation  
* Expected Output  
* Postman Testing  
* Assignment  
* Practical Security Considerations

| Session | Topic | Expected Output |
| ----- | ----- | ----- |
| 01 | Solution & Project Setup | .NET 9 Solution |
| 02 | ASP.NET Core Identity | Identity Configuration |
| 03 | ApplicationUser & Entities | User and Task Models |
| 04 | SQL Server & DbContext | Database Connection |
| 05 | EF Core Migration | Identity and Task Tables |
| 06 | Role Management & Seeding | Admin and User Roles |
| 07 | Registration API | Register Endpoint |
| 08 | Password Validation & Security | Secure Registration |
| 09 | Login API | Credential Verification |
| 10 | JWT Token Generation | Access Token |
| 11 | JWT Bearer Authentication | Protected API |
| 12 | Role-Based Authorization | Admin/User Access |
| 13 | Task CRUD — Create & Read | Create and Get Tasks |
| 14 | Task CRUD — Update & Delete | Update and Delete |
| 15 | Task Status Management | Status Transition |
| 16 | User-specific Data Access | Ownership Security |
| 17 | Refresh Token & Logout | Token Rotation |
| 18 | Admin Management APIs | User Management |
| 19 | Validation, Error Handling & Rate Limiting | Secure Error Responses |
| 20 | Unit, Integration & Security Testing | Test Suite |
| 21 | GitHub, Swagger & Portfolio | Portfolio-ready Project |

## **23\. Project Acceptance Criteria**

Upon completion of the Project, all the following Requirements will be verified.

**Project Acceptance Checklist**

# **0/22**

**Authentication**

User Registration works  
User Login works  
Password is Securely Hashed  
JWT Access Token is generated  
Refresh Token Rotation works  
Refresh Token is Revoked on Logout

**Authorization**

Admin and User Roles work  
Admin-only Endpoint is secured  
Anonymous Requests are rejected  
Users cannot change their own Role  
Users cannot Access another User's Task

**Task Management**

Task Create works  
Task List and Details work  
Task Update and Delete work  
Task Status Management works  
Filtering and Pagination work

**Quality & Delivery**

SQL Server Database works  
EF Core Migration works  
Swagger Documentation is present  
Postman Collection is present  
Automated Tests pass  
GitHub README is complete

## **24\. GitHub Repository & Fiverr Portfolio**

**Repository Name:**

```
task-management-rest-api
```

**Repository Description:**

```
A secure Task Management REST API built with
ASP.NET Core 9, Entity Framework Core, SQL Server,
ASP.NET Core Identity, and JWT Authentication.
```

### **GitHub Repository-তে যা থাকবে**

1. Complete Source Code  
2. Database Migration  
3. Swagger API Documentation  
4. Postman Collection  
5. Authentication Workflow Documentation  
6. Database Schema  
7. Security Test Cases  
8. Unit & Integration Tests  
9. Installation Guide  
10. README.md

### **Fiverr Portfolio Description**

After completing the Project, you can use a Description like the following:

**Task Management REST API — ASP.NET Core 9**

Developed a secure RESTful Task Management API using ASP.NET Core 9, C\#, Entity Framework Core, and Microsoft SQL Server.

**Key Features:**

* User Registration and Login  
* JWT Authentication  
* Role-Based Authorization (Admin/User)  
* Secure Password Hashing  
* Task CRUD Operations  
* Task Status and Priority Management  
* User-specific Data Access  
* Refresh Token Rotation  
* SQL Server Database Integration  
* Swagger API Documentation  
* Automated Testing

**Technologies:** C\#, ASP.NET Core 9, ASP.NET Core Identity, JWT, EF Core, SQL Server, Swagger, Postman, xUnit.

You will use this in your Portfolio after actually completing and testing the Project.

## **25\. Future Enhancements — Version 2.0**

Some Advanced Features can be added once V1.0 is complete.

| Feature | Purpose |
| ----- | ----- |
| Email Verification | Email Ownership Verification |
| Forgot Password | Password Recovery |
| Change Password | Secure Password Update |
| Task Comments | Task Discussion |
| Task Attachments | File Upload |
| Task Labels | Task Categorization |
| Task Assignment | Assign Task to Another User |
| Audit Logging | User Activity Tracking |
| Email Notifications | Task Deadline Notification |
| Docker | Containerization |
| CI/CD | Automated Deployment |

These will be kept out of scope for the first Version.

## **26\. Final Project Definition**

# **Task Management REST API**

# **V1.0 Specification Ready**

Intermediate Backend Engineering Project

| Specification | Decision |
| ----- | ----- |
| Framework | ASP.NET Core 9 |
| Database | SQL Server |
| ORM | EF Core 9 |
| Authentication | ASP.NET Core Identity |
| Token | JWT Bearer |
| Authorization | RBAC |
| Roles | Admin, User |
| Main Entity | TaskItem |
| Testing | xUnit \+ Postman |
| Architecture | Layered Architecture |

**Primary Engineering Goals**

* Secure Authentication  
* Correct Authorization  
* Resource Ownership Protection  
* Maintainable Code  
* Automated Testing  
* Portfolio-ready Delivery

---

## **27. Phase 0 Specification Alignment Addendum (Locked Decisions)**

Before implementation, all specification ambiguities and environment mismatches were audited and locked in [TaskRoadmap.md](TaskRoadmap.md). Summary of key locked decisions:

* **Standalone Layout:** Uses `src/TaskManagement.API`, `tests/TaskManagement.Tests`, `docs/`, and `postman/` (matching Project-01 `BlogManagement`). Dead `UsersController.cs` is omitted; all active endpoints live in `AuthController`, `TasksController`, and `AdminController`.
* **C# Enum Collision Avoidance:** Section 7.1 `TaskStatus` is implemented in C# as `TaskItemStatus` to avoid colliding with `System.Threading.Tasks.TaskStatus`, while JSON API payloads preserve `"status"` (`Pending`, `InProgress`, `Completed`, `Cancelled`) via `JsonStringEnumConverter(allowIntegerValues: false)` and `Enum.IsDefined` validation.
* **Refresh Token Family & Cookie/CSRF Strategy:** `RefreshToken` adds `FamilyId`, `ReplacedByTokenHash`, and `RevokedReason` so Token Reuse revokes only the compromised session family. Refresh tokens are issued in `HttpOnly`, `SameSite=Strict` (`Secure` on HTTPS / non-Development) cookies scoped to `/api/auth`, protected on `/auth/refresh` and `/auth/logout` by Double-Submit CSRF (`XSRF-TOKEN` cookie + `X-XSRF-TOKEN` header).
* **Account Enumeration & Instant Revocation Guards:** Login verifies password **before** checking `IsActive` (`401` on invalid credentials, `403` only for valid credentials on an inactive account). Admin deactivation or role updates revoke active refresh tokens and rotate `SecurityStamp`, validated via an indexed `AsNoTracking()` lookup in `JwtBearerEvents.OnTokenValidated`; Admins cannot demote or deactivate themselves.
* **Local Environment:** Development connects to `(localdb)\MSSQLLocalDB` (`TaskManagementDb`) via `appsettings.Development.json`, with `Jwt:SecretKey` and optional `SeedAdmin` credentials supplied via User Secrets or environment variables.


