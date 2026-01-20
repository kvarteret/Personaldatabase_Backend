# Kvarteret Personnel Database - Architecture Documentation

> **Version:** 1.0
> **Last Updated:** January 2026
> **Backend Framework:** ASP.NET Core 8.0
> **Database:** MySQL 8.0

---

## Table of Contents

1. [System Overview](#system-overview)
2. [Technology Stack](#technology-stack)
3. [High-Level Architecture](#high-level-architecture)
4. [Project Structure](#project-structure)
5. [Authentication & Authorization](#authentication--authorization)
6. [Database Architecture](#database-architecture)
7. [API Architecture](#api-architecture)
8. [Service Layer](#service-layer)
9. [Key Features](#key-features)
10. [Configuration & Deployment](#configuration--deployment)
11. [Design Patterns](#design-patterns)
12. [Data Flow](#data-flow)

---

## System Overview

### Purpose

The Kvarteret Personnel Database Backend is a RESTful API service designed to manage personnel, groups, roles, courses, and historical records for Kvarteret, a student culture house. It supports:

- Personnel (volunteer) management with complete CRUD operations
- Group hierarchy and administration
- Role/position (verv) assignment and tracking
- Course enrollment and completion tracking
- Historical record keeping (semester-based)
- Points-based reward system (Pingvinpoeng)
- Digital intern certificate system
- File and photo management
- Advanced search capabilities

### Target Users

1. **Administrators** - Full system access, manage all entities
2. **Group Admins (Gruppeadmin)** - Manage specific groups and their personnel
3. **Volunteers (Frivillig)** - View their own data and certificates
4. **Observers (Tilskuer)** - Read-only access

---

## Technology Stack

### Backend Framework

- **ASP.NET Core 8.0** - Modern web framework with minimal hosting model
- **C# 12** - Primary language with latest features (primary constructors, nullable reference types)
- **.NET 8 SDK** - Build and runtime environment

### Database

- **MySQL 8.0** - Primary relational database
- **Pomelo.EntityFrameworkCore.MySql 8.0.2** - MySQL provider for EF Core
- **Entity Framework Core 8.0.11** - ORM with code-first migrations

### Authentication & Security

- **ASP.NET Core Identity** - User management and authentication
- **JWT Bearer Tokens** - Stateless authentication
  - Access Token: 45 minutes default expiration
  - Refresh Token: 7 days (10,080 minutes) expiration
- **HS256 Algorithm** - Symmetric key signing for JWT

### Cloud Services

- **Azure Blob Storage** - Personnel photo storage
- **Azure Identity** - Cloud authentication

### Email & Communication

- **NETCore.MailKit 2.1.0** - SMTP email sending
- **Gmail SMTP** - Email delivery service

### API Documentation

- **Swashbuckle.AspNetCore 6.8.1** - OpenAPI/Swagger documentation

### Image Processing

- **SixLabors.ImageSharp 3.1.6** - Image manipulation

### Containerization

- **Docker** - Container deployment
- **Alpine Linux** - Minimal production base image

### Development Tools

- **MSTest 3.6.4** - Unit testing framework
- **Moq 4.20.72** - Mocking framework
- **Serilog** - Structured logging (console & file sinks)

---

## High-Level Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                      Frontend Applications                      │
│  ┌───────────────┐  ┌──────────────────┐  ┌─────────────────┐ │
│  │  Admin Portal │  │ Intern Certificate│  │  Mobile Apps    │ │
│  │ (Angular SPA) │  │      App          │  │                 │ │
│  └───────┬───────┘  └────────┬─────────┘  └────────┬────────┘ │
└──────────┼──────────────────────┼──────────────────────┼─────────┘
           │                     │                      │
           │         HTTPS/JWT Token Authentication     │
           │                     │                      │
┌──────────▼──────────────────────▼──────────────────────▼─────────┐
│                    ASP.NET Core 8.0 API                          │
│                                                                   │
│  ┌────────────────────────────────────────────────────────────┐ │
│  │              Middleware Pipeline                           │ │
│  │  CORS → ResponseCache → Authentication → Authorization    │ │
│  └────────────────────────────────────────────────────────────┘ │
│                                                                   │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────────────┐  │
│  │ Controllers  │  │   Services   │  │  Authorization       │  │
│  │              │  │              │  │  Handlers            │  │
│  │ - Personal   │  │ - UserSvc    │  │ - GroupAuthHandler   │  │
│  │ - Account    │  │ - EmailSvc   │  │                      │  │
│  │ - Grupper    │  │ - BlobSvc    │  │                      │  │
│  │ - Historie   │  │              │  │                      │  │
│  │ - Search     │  │              │  │                      │  │
│  └──────┬───────┘  └──────┬───────┘  └──────────────────────┘  │
│         │                  │                                     │
│         └────────┬─────────┘                                     │
│                  │                                               │
│         ┌────────▼─────────┐                                     │
│         │  EF Core DbContext│                                    │
│         └────────┬──────────┘                                    │
└──────────────────┼────────────────────────────────────────────────┘
                   │
        ┌──────────▼──────────┐         ┌──────────────────┐
        │    MySQL 8.0        │         │  Azure Blob      │
        │   Database          │         │  Storage         │
        │                     │         │  (Images)        │
        └─────────────────────┘         └──────────────────┘
```

### Request Flow

1. **Client** sends HTTP request with JWT token (if authenticated)
2. **CORS Middleware** validates origin
3. **Authentication Middleware** validates JWT token
4. **Authorization Middleware** checks role/policy requirements
5. **Controller** receives request, validates input
6. **Service Layer** (optional) handles business logic
7. **EF Core DbContext** translates LINQ to SQL
8. **MySQL Database** executes query and returns data
9. **Response** flows back through pipeline with caching headers

---

## Project Structure

```
Personaldatabase_Backend/
├── Program.cs                          # Application entry point & configuration
├── KvarteretBackend.csproj            # Project file with dependencies
├── Dockerfile                         # Docker containerization config
├── appsettings.json                   # Configuration (dev defaults)
├── appsettings.Development.json       # Development overrides
│
├── Authorization/                     # Custom authorization logic
│   ├── AuthConstants.cs               # Role constants
│   ├── GruppeadminRequirement.cs      # Custom authorization requirement
│   └── HasGroupAuthorityHandler.cs    # Group-level authorization handler
│
├── Controllers/                       # API endpoints
│   ├── KvarteretController.cs         # Base controller (error helpers)
│   ├── Identity/                      # Authentication controllers
│   │   ├── AccountController.cs       # Login, register, password reset
│   │   └── AuthorityController.cs     # Role management
│   ├── Database/                      # Domain entity controllers
│   │   ├── DatabaseController.cs      # Base with DbContext access
│   │   ├── PersonalController.cs      # Personnel CRUD
│   │   ├── GrupperController.cs       # Group management
│   │   ├── HistorieController.cs      # Personnel history
│   │   ├── VervController.cs          # Roles/positions
│   │   ├── KursController.cs          # Courses
│   │   ├── HistorieKursController.cs  # Course enrollment
│   │   ├── PaarorendeController.cs    # Emergency contacts
│   │   ├── PersonalBildeController.cs # Photo management
│   │   ├── PersonalFilController.cs   # File management
│   │   ├── PersonalKortController.cs  # Personnel card view
│   │   └── DigitalInternkortController.cs # Digital certificate
│   ├── SearchController.cs            # Advanced search
│   ├── DebugController.cs             # Debug/health endpoints
│   └── VersionController.cs           # API version info
│
├── Data/                             # Database context & initialization
│   ├── KvarteretDBContext.cs          # EF Core DbContext
│   └── DbInitializer.cs               # Database seeding
│
├── Models/                           # Data models
│   ├── DatabaseModels/               # Entity models
│   │   ├── KvarteretModel.cs          # Base entity (id, opprettet)
│   │   ├── PersonalAbstract.cs        # Base for person entities
│   │   ├── Personal.cs                # Personnel entity
│   │   ├── Grupper.cs                 # Group entity
│   │   ├── Historie.cs                # History record entity
│   │   ├── Verv.cs                    # Role entity
│   │   ├── Kurs.cs                    # Course entity
│   │   ├── Paarorende.cs              # Guardian entity
│   │   ├── PersonalBilde.cs           # Photo metadata
│   │   ├── PersonalFil.cs             # File metadata
│   │   └── ... (12+ entities)
│   ├── IdentityModels/               # Authentication models
│   │   ├── Account.cs                 # ApplicationUser
│   │   ├── Authority.cs               # ApplicationRole
│   │   ├── LoginModel.cs              # Login request DTO
│   │   ├── RegisterModel.cs           # Registration DTO
│   │   └── AccountOutputModel.cs      # User response DTO
│   ├── GenericModels/                # Base DTOs
│   │   ├── AddModel.cs                # Base for create DTOs
│   │   └── UpdateModel.cs             # Base for update DTOs
│   └── SearchModels/                 # Search DTOs
│       └── AdvancedSearch.cs          # Complex search filters
│
├── Services/                         # Business logic layer
│   ├── EntityServices/               # Entity-specific services
│   │   ├── IUserService.cs            # User service interface
│   │   └── UserService.cs             # JWT & user management
│   ├── MessageSender/                # Email services
│   │   ├── IEmailSender.cs            # Email interface
│   │   ├── SmtpEmailSender.cs         # SMTP implementation
│   │   └── SmtpEmailSettings.cs       # Email config model
│   ├── IPersonalBildeService.cs      # Image service interface
│   └── PersonalBildeService.cs       # Azure Blob implementation
│
├── Filters/                          # Action filters
│   └── ValidateModelAttribute.cs      # Model validation filter
│
├── Utils/                            # Utility classes
│   ├── SemesterUtils.cs               # Semester calculation
│   ├── AggregateCalculations.cs       # Pingvinpoeng calculations
│   └── DagensOrd.cs                   # Daily quote generator
│
└── Migrations/                       # EF Core migrations
    ├── *_Identity.cs                  # Identity schema
    └── KvarteretDb/
        └── *_2_nytt_personal.cs       # Main schema
```

### Key File Responsibilities

| File                          | Responsibility                     |
| ----------------------------- | ---------------------------------- |
| `Program.cs:26-30`            | Database connection (MySQL)        |
| `Program.cs:32-44`            | ASP.NET Identity configuration     |
| `Program.cs:46-70`            | JWT Bearer authentication          |
| `Program.cs:75-82`            | CORS policy                        |
| `Program.cs:109-114`          | Authorization policies             |
| `KvarteretDBContext.cs:27-67` | Entity relationships & config      |
| `DbInitializer.cs`            | Default roles & admin user seeding |

---

## Authentication & Authorization

### JWT Token Flow

```
┌─────────┐                                            ┌─────────┐
│ Client  │                                            │ Backend │
└────┬────┘                                            └────┬────┘
     │                                                      │
     │  POST /api/account/createtoken                      │
     │  { username, password }                             │
     ├────────────────────────────────────────────────────>│
     │                                                      │
     │                    [Validate credentials]           │
     │                    [Generate JWT tokens]            │
     │                                                      │
     │  200 OK                                             │
     │  { access_token, refresh_token, expiration }        │
     │<────────────────────────────────────────────────────┤
     │                                                      │
     │  [Store tokens in local storage/memory]             │
     │                                                      │
     │  GET /api/personal/getall                           │
     │  Authorization: Bearer <access_token>               │
     ├────────────────────────────────────────────────────>│
     │                                                      │
     │                    [Validate token]                 │
     │                    [Check authorization]            │
     │                    [Execute query]                  │
     │                                                      │
     │  200 OK + Data                                      │
     │<────────────────────────────────────────────────────┤
     │                                                      │
     │  [When access token expires - use refresh token]    │
     │                                                      │
     │  POST /api/account/createtoken                      │
     │  { username, refresh_token }                        │
     ├────────────────────────────────────────────────────>│
     │                                                      │
     │                    [Validate refresh token]         │
     │                    [Generate new access token]      │
     │                                                      │
     │  200 OK                                             │
     │  { access_token, expiration }                       │
     │<────────────────────────────────────────────────────┤
```

### Role Hierarchy

**Program.cs:109-114**

```csharp
options.AddPolicy(AuthConstants.Admin,
    policy => policy.RequireRole(AuthConstants.Admin));

options.AddPolicy(AuthConstants.Gruppeadmin,
    policy => policy.RequireRole(AuthConstants.Gruppeadmin, AuthConstants.Admin));

options.AddPolicy(AuthConstants.Frivillig,
    policy => policy.RequireRole(AuthConstants.Frivillig, AuthConstants.Gruppeadmin, AuthConstants.Admin));
```

**Role Inheritance:**

- `Admin` can access Admin-only endpoints
- `Admin` + `Gruppeadmin` can access Gruppeadmin endpoints
- `Admin` + `Gruppeadmin` + `Frivillig` can access Frivillig endpoints
- `Tilskuer` (observer) has minimal read-only access

### Custom Authorization

**HasGroupAuthorityHandler** (`Authorization/HasGroupAuthorityHandler.cs:18-43`)

Implements group-level authorization:

```csharp
protected override Task HandleRequirementAsync(
    AuthorizationHandlerContext context,
    GruppeadminRequirement requirement)
{
    // Admin bypasses group checks
    if (context.User.IsInRole(AuthConstants.Admin))
    {
        context.Succeed(requirement);
        return Task.CompletedTask;
    }

    // Check if Gruppeadmin has authority for specific group
    if (context.User.IsInRole(AuthConstants.Gruppeadmin))
    {
        var isAdminOfGroup = _context.grupper_admin_kobling
            .Find(requirement.userId, requirement.gruppeId) != null;

        if (isAdminOfGroup)
            context.Succeed(requirement);
    }

    return Task.CompletedTask;
}
```

**Usage in Controllers:**

Controllers call `GroupAdminIsAuthorized(gruppeId)` to verify group-specific permissions before operations.

### Password Policy

**Program.cs:35-41**

```csharp
config.Password.RequireDigit = true;
config.Password.RequiredLength = 6;
config.Password.RequiredUniqueChars = 1;
config.Password.RequireLowercase = false;
config.Password.RequireNonAlphanumeric = false;
config.Password.RequireUppercase = false;
```

**Security Note:** Current requirements are weak (minimum 6 characters, only requires 1 digit).

---

## Database Architecture

### Entity Relationship Diagram

```
┌─────────────────┐
│ ApplicationUser │ (ASP.NET Identity)
└────────┬────────┘
         │ 1
         │
         │ N
┌────────▼──────────────┐
│ grupper_admin_kobling │ (Many-to-Many junction)
└────────┬──────────────┘
         │ N
         │
         │ 1
┌────────▼────────┐      ┌───────────────┐
│    Grupper      │◄─────┤ grupper_kurs_ │
│                 │  1 N │   kobling     │
│  - id           │      └───────┬───────┘
│  - navn         │              │ N
│  - beskrivelse  │              │
│  - aktiv        │              │ 1
│  - rabatt_trinn │      ┌───────▼───────┐
└────────┬────────┘      │     Kurs      │
         │ 1             │               │
         │               │  - id         │
         │ N             │  - navn       │
┌────────▼────────┐      │  - beskrivelse│
│      Verv       │      └───────┬───────┘
│                 │              │ 1
│  - id           │              │
│  - verv         │              │ N
│  - id_gruppe FK │      ┌───────▼────────┐
│  - pingvinpoeng │      │  Historie_Kurs │
└────────┬────────┘      │                │
         │ 1             │  - id          │
         │               │  - id_personal │
         │ N             │  - id_kurs FK  │
┌────────▼────────┐      └────────────────┘
│    Historie     │
│                 │
│  - id           │
│  - id_personal  │◄────────┐
│  - id_gruppe FK │         │ 1
│  - id_verv FK   │         │
│  - semester     │         │
│  - signert_kont.│         │ N
└─────────────────┘  ┌──────▼────────┐
                     │   Personal     │
                     │                │
                     │  - id          │
                     │  - fornavn     │
                     │  - etternavn   │
                     │  - epost       │
                     │  - kjonn       │
                     │  - fodselsdato │
                     │  - telefon     │
                     └──────┬─────────┘
                            │ 1
                ┌───────────┴───────────┬──────────────┐
                │ N                     │ N            │ N
         ┌──────▼────────┐    ┌─────────▼────┐   ┌────▼───────┐
         │  Paarorende   │    │ Personal_Fil │   │Personal_   │
         │               │    │              │   │  Bilde     │
         │  - id         │    │  - id        │   │            │
         │  - id_personal│    │  - id_personal   │  - id_perso│
         │  - navn       │    │  - filename  │   │  - sha1    │
         │  - telefon    │    │  - filetype  │   │  - filetype│
         └───────────────┘    └──────────────┘   └────────────┘
```

### Core Entities

#### Personal (Personnel)

**Primary Entity** - Represents volunteers/employees

| Column                  | Type      | Description                      |
| ----------------------- | --------- | -------------------------------- |
| `id`                    | int       | Primary key (auto-increment)     |
| `fornavn`               | string    | First name (required)            |
| `etternavn`             | string    | Last name (required)             |
| `epost`                 | string    | Email (unique, required)         |
| `kjonn`                 | string    | Gender (required)                |
| `fodselsdato`           | DateTime? | Birth date                       |
| `telefon`               | string    | Phone number                     |
| `gateadresse`           | string    | Street address                   |
| `postnummerid`          | int?      | Postal code ID                   |
| `arb_status`            | string    | Work status                      |
| `brukerkonto`           | int?      | User account ID                  |
| `InternKortAccessToken` | string?   | Digital certificate access token |
| `opprettet`             | DateTime  | Creation timestamp               |

**Relationships:**

- Has many `Historie` records
- Has many `Paarorende` (emergency contacts)
- Has one `Personal_Bilde` (photo)
- Has many `Personal_Fil` (files)
- Has many `Historie_Kurs` (course completions)

#### Grupper (Groups)

**Organizational Units** - Departments, teams, committees

| Column             | Type     | Description                                                          |
| ------------------ | -------- | -------------------------------------------------------------------- |
| `id`               | int      | Primary key                                                          |
| `navn`             | string   | Group name (required, unique)                                        |
| `beskrivelse`      | string   | Description (required)                                               |
| `aktiv`            | bool     | Active status (default: true)                                        |
| `aktiv_til_og_med` | int      | Active until semester (default: 0)                                   |
| `id_overgruppe`    | int?     | Parent group ID (hierarchy)                                          |
| `rabatt_trinn`     | int?     | Discount tier (3=internal, 2=BORG, 1=student, 0=external, null=none) |
| `opprettet`        | DateTime | Creation timestamp                                                   |

**Relationships:**

- Has many `Verv` (roles)
- Has many `Historie` records
- Associated with many `ApplicationUser` via `grupper_admin_kobling`
- Associated with many `Kurs` via `grupper_kurs_kobling`

#### Historie (History)

**Timeline Tracking** - Personnel group membership over semesters

| Column             | Type     | Description                               |
| ------------------ | -------- | ----------------------------------------- |
| `id`               | int      | Primary key                               |
| `id_personal`      | int      | Foreign key to Personal                   |
| `id_gruppe`        | int      | Foreign key to Grupper                    |
| `id_verv`          | int?     | Foreign key to Verv (nullable)            |
| `semester`         | int      | Semester code (e.g., 20241 = Spring 2024) |
| `signert_kontrakt` | bool     | Contract signed (affects pingvinpoeng)    |
| `opprettet`        | DateTime | Creation timestamp                        |

**Key Index:** `(id_personal, semester, id_gruppe)` for efficient queries

#### Verv (Roles/Positions)

**Responsibilities** - Specific roles within groups

| Column         | Type     | Description                             |
| -------------- | -------- | --------------------------------------- |
| `id`           | int      | Primary key                             |
| `verv`         | string   | Role name (required)                    |
| `id_gruppe`    | int      | Foreign key to Grupper (required)       |
| `pingvinpoeng` | int      | Points awarded for this role (required) |
| `opprettet`    | DateTime | Creation timestamp                      |

**Pingvinpoeng System:** Accumulates points for volunteers based on roles held with signed contracts.

#### Kurs (Courses)

**Training/Education** - Required or optional courses

| Column        | Type     | Description                    |
| ------------- | -------- | ------------------------------ |
| `id`          | int      | Primary key                    |
| `navn`        | string   | Course name (required, unique) |
| `beskrivelse` | string   | Description (required)         |
| `opprettet`   | DateTime | Creation timestamp             |

### Junction Tables

#### grupper_admin_kobling

**Group Administration** - Maps users to groups they manage

- **Composite Key:** `(id_user, id_gruppe)`
- `id_user`: ApplicationUser.Id
- `id_gruppe`: Grupper.id

#### grupper_kurs_kobling

**Group Courses** - Maps required courses to groups

- **Composite Key:** `(id_kurs, id_gruppe)`
- `id_kurs`: Kurs.id
- `id_gruppe`: Grupper.id

### Migration Strategy

**Code-First Approach:**

1. **Initial Migration:** `20170829114242_Identity` - ASP.NET Identity tables
2. **Main Schema:** `20190914093400_2_nytt_personal` - All domain entities
3. **Seeding:** `DbInitializer.Initialize()` runs on startup
   - Creates default roles: Admin, Gruppeadmin, Frivillig
   - Creates default admin user: `admin` / `Password123`

**Migration Commands:**

```bash
# Add new migration
dotnet ef migrations add MigrationName --context KvarteretDbContext

# Update database
dotnet ef database update --context KvarteretDbContext
```

### Foreign Key Cascade Behavior

**Current Configuration:** No explicit cascade delete configured in `OnModelCreating`.

**Manual Cascade Delete Pattern:** Controllers manually delete related entities before deleting parent (see PersonalController.cs:207-257).

**Recommendation:** Configure cascade deletes in EF Core to improve data integrity.

---

## API Architecture

### RESTful Endpoint Pattern

**Route Template:** `[Route("api/[controller]/[action]")]`

**Example Endpoints:**

```
POST   /api/personal/add
POST   /api/personal/update
GET    /api/personal/get/{id}
GET    /api/personal/getall
GET    /api/personal/remove/{id}
```

### Controller Hierarchy

```
Controller (ASP.NET Core base)
    │
    ├── KvarteretController (Base)
    │   ├── Properties: _userManager, _authService, _logger
    │   └── Methods: GroupAdminIsAuthorized(), Forbidden()
    │
    ├── DatabaseController : KvarteretController
    │   └── Properties: _context (KvarteretDbContext)
    │
    ├── PersonalController : DatabaseController
    ├── GrupperController : DatabaseController
    ├── HistorieController : DatabaseController
    └── ... (all database controllers)
```

### Request/Response Flow

#### POST Request Example (PersonalController.Add)

```
Client Request:
POST /api/personal/add
Authorization: Bearer eyJhbGc...
Content-Type: application/json

{
    "fornavn": "John",
    "etternavn": "Doe",
    "epost": "john.doe@example.com",
    "kjonn": "M",
    "fodselsdato": "1995-06-15",
    "telefon": "98765432"
}

┌──────────────────────────────────────────────────────────────┐
│ Middleware Pipeline                                          │
├──────────────────────────────────────────────────────────────┤
│ 1. CORS Middleware       ✓ Allow origin                     │
│ 2. Authentication        ✓ Validate JWT token               │
│ 3. Authorization         ✓ Check Gruppeadmin policy         │
└──────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌──────────────────────────────────────────────────────────────┐
│ PersonalController.Add([FromBody] PersonalAddModel model)    │
├──────────────────────────────────────────────────────────────┤
│ 1. [ValidateModel] filter ✓ Check ModelState                │
│ 2. model.ToEntity()      → Convert DTO to entity             │
│ 3. Check email exists    → Query _dbSet                      │
│ 4. _dbSet.Add(entity)    → Add to context                    │
│ 5. _context.SaveChanges()→ Persist to database               │
│ 6. return Ok(entity.id)  → Return new ID                     │
└──────────────────────────────────────────────────────────────┘
                              │
                              ▼
Server Response:
200 OK
Content-Type: application/json

12345
```

### DTO Pattern

**Three-Layer Model:**

1. **Entity Model** (`Personal.cs`) - Database representation
2. **Add Model** (`PersonalAddModel.cs`) - Create requests
3. **Update Model** (`PersonalUpdateModel.cs`) - Update requests
4. **Output Model** (`PersonalListItemModel.cs`) - API responses

**Base Classes:**

- `AddModel<T>` - Implements `ToEntity()` method
- `UpdateModel<T>` - Implements `UpdateEntityFromModel(entity)` method

### Response Caching

**Configuration:** `Program.cs:123` - `builder.Services.AddResponseCaching()`

**Cache Examples:**

```csharp
[HttpGet]
[ResponseCache(Duration = 10)]  // 10 seconds
public async Task<List<HistorieListItemForPersonal>> GetAllForPersonal(int personalId)

[HttpGet]
[ResponseCache(Duration = 15)]  // 15 seconds
public async Task<List<HistorieListItemForGruppe>> GetAllForGruppe(int gruppeId)
```

### Error Handling

**Standard Response Codes:**

| Code                      | Usage                             |
| ------------------------- | --------------------------------- |
| 200 OK                    | Successful GET/POST               |
| 400 BadRequest            | Validation failure, unknown error |
| 401 Unauthorized          | Missing/invalid authentication    |
| 403 Forbidden             | Insufficient permissions          |
| 404 NotFound              | Entity doesn't exist              |
| 409 Conflict              | Duplicate entity (email, name)    |
| 500 Internal Server Error | Uncaught exceptions               |

**Error Messages:** Defined in `KvarteretController.cs`:

```csharp
protected const string EntityDoesNotExist = "404: No entity with this ID exist.";
protected const string UnknownError = "400: Unknown Error.";
```

---

## Service Layer

### User Service

**Interface:** `IUserService` (`Services/EntityServices/IUserService.cs`)

**Implementation:** `UserService.cs`

**Responsibilities:**

- JWT token generation (access & refresh)
- Token validation
- Password verification
- User lookup
- Role management

**Key Methods:**

```csharp
Task<JwtSecurityToken> CreateAccessToken(ApplicationUser user)
Task<JwtSecurityToken> CreateRefreshToken(ApplicationUser user)
bool ValidateRefreshToken(string refreshToken)
PasswordVerificationResult VerifyHashedPassword(ApplicationUser user, string password)
Task<string> GetRoleName(ApplicationUser user)
```

**Token Generation (UserService.cs:76-101):**

```csharp
var accessToken = new JwtSecurityToken(
    issuer: _tokens.Issuer,
    audience: _tokens.Audience,
    claims: [
        new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim("http://schemas.microsoft.com/ws/2008/06/identity/claims/role", role)
    ],
    expires: DateTime.Now.AddMinutes(_tokens.AccessExpiration),
    signingCredentials: new SigningCredentials(
        new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokens.Key)),
        SecurityAlgorithms.HmacSha256
    )
);
```

### Email Service

**Interface:** `IEmailSender` (`Services/MessageSender/IEmailSender.cs`)

**Implementation:** `SmtpEmailSender.cs`

**Configuration:** `SmtpEmailSettings` from `appsettings.json:Email`

**SMTP Details:**

- Server: Gmail SMTP (`smtp.gmail.com`)
- Port: 587 (TLS)
- Authentication: Account credentials from config

**Usage Examples:**

- Password reset emails
- Digital intern certificate access tokens
- Registration confirmations (deprecated)

### Personal Photo Service

**Interface:** `IPersonalBildeService`

**Implementation:** `PersonalBildeService.cs`

**Cloud Provider:** Azure Blob Storage

**Responsibilities:**

- Upload images to `images` container
- Generate SAS (Shared Access Signature) tokens for image access
- Token expiration: 24 hours

**SAS Token Generation (PersonalBildeService.cs:49-81):**

```csharp
var sasBuilder = new BlobSasBuilder
{
    BlobContainerName = blobClient.BlobContainerName,
    BlobName = blobClient.Name,
    Resource = "b",
    StartsOn = DateTimeOffset.UtcNow,
    ExpiresOn = DateTimeOffset.UtcNow.AddDays(1),  // 24-hour expiration
};
sasBuilder.SetPermissions(BlobSasPermissions.Read);

var storageSharedKeyCredential = new StorageSharedKeyCredential(
    blobClient.AccountName,
    configuration.GetSection("Keys").GetValue<string>("AzureBlobStorage")
);

var uriBuilder = new BlobUriBuilder(blobClient.Uri)
{
    Sas = sasBuilder.ToSasQueryParameters(storageSharedKeyCredential),
};

return new Image(uriBuilder.ToUri().ToString());
```

**File Naming:** `{SHA1_hash}.{extension}` (e.g., `abc123def456.jpg`)

---

## Key Features

### 1. Personnel Management

**CRUD Operations:**

- Add new personnel with validation
- Update personnel details
- View individual/all personnel
- Delete personnel (with cascade delete for related entities)
- Email uniqueness enforcement

**Related Data:**

- Emergency contacts (Paarorende)
- Photos (Azure Blob Storage)
- Files (local storage)
- Cards (Personal_Kort)

### 2. Group Hierarchy & Administration

**Features:**

- Create/update/delete groups
- Assign group administrators (many-to-many)
- Group hierarchy support (`id_overgruppe`)
- Discount tier system (`rabatt_trinn`)
- Active status tracking by semester

**Authorization:**

- Group admins can only manage their assigned groups
- Admins bypass group restrictions

### 3. Role/Position (Verv) System

**Features:**

- Roles belong to specific groups
- Points-based reward system (Pingvinpoeng)
- Tracking of role usage (last semester used)
- Contract signing requirement

### 4. History Tracking

**Semester-Based Records:**

- Personnel assignments to groups
- Role assignments
- Contract status
- Automatic semester calculation

**Caching:**

- 10-second cache for personal history views
- 15-second cache for group history views

### 5. Pingvinpoeng (Points) System

**Calculation:**

```sql
SUM(verv.pingvinpoeng)
WHERE historie.id_personal = {personalId}
  AND historie.signert_kontrakt = true
```

**Display:**

- Total points shown in personnel card
- Points sum in search results
- Digital intern certificate

### 6. Course Management

**Features:**

- Create/update/delete courses
- Associate courses with groups (required courses)
- Track course completion (Historie_Kurs)
- Completion date tracking

### 7. Digital Intern Certificate System

**Process Flow (DigitalInternkortController.cs):**

```
┌────────────┐
│  User      │
│ (Volunteer)│
└─────┬──────┘
      │
      │ 1. Opens intern certificate app
      │    Enters email address
      │
      ▼
┌──────────────────────────────────────┐
│ POST /api/digitalinternkort/         │
│   requestaccesstokenonemail          │
│                                      │
│ - Looks up personal by email        │
│ - Generates 32-char access token    │
│ - Stores token in Personal record   │
│ - Sends email with token link       │
└──────────────────────────────────────┘
      │
      │ 2. Email sent with link:
      │    https://internbevis.kvarteret.no/?accessToken={token}
      │
      ▼
┌────────────┐
│  User      │ 3. Clicks link or pastes token
│ (App)      │
└─────┬──────┘
      │
      ▼
┌──────────────────────────────────────┐
│ POST /api/digitalinternkort/         │
│   getinternkortinformation           │
│                                      │
│ - Validates email + accessToken     │
│ - Returns personal info:            │
│   * Name, birth date                │
│   * Active roles (current semester) │
│   * Pingvinpoeng sum                │
│   * Photo URL (SAS token)           │
│   * Validity: 7 days                │
│   * Daily quote                     │
└──────────────────────────────────────┘
      │
      ▼
┌────────────┐
│  Display   │
│  Digital   │ 4. Shows intern certificate
│  Certificate│    Valid for 7 days
└────────────┘
```

**Security Feature (DigitalInternkortController.cs:64-67):**

```csharp
if (personal.Count == 0)
{
    // Comment notes: Could return Ok() to prevent email enumeration
    return BadRequest("Email not found, contact your group leader to correct it.");
}
```

### 8. Advanced Search

**SearchController.cs:40-106**

**Filter Capabilities:**

- Birth date range (`fodselFor`, `fodselEtter`)
- Include/exclude groups (with AND/OR logic)
- Current semester filtering
- Include/exclude courses (with AND/OR logic)
- Pingvinpoeng range (`pingvinPoengUnder`, `pingvinPoengOver`)

**Algorithm:**

1. Build HashSet of all personnel IDs matching birth date
2. Apply group filters (include/exclude with conjunction/disjunction)
3. Apply course filters
4. Calculate pingvinpoeng for all matching personnel
5. Filter by pingvinpoeng range
6. Return ordered results with calculated fields

**Example Query:**

```json
{
  "fodselEtter": "1990-01-01",
  "fodselFor": "2000-12-31",
  "inkluderGrupper": {
    "ids": [5, 12],
    "conjunction": false // OR logic
  },
  "pingvinPoengOver": 100
}
```

### 9. File Management

**Two Storage Systems:**

1. **Local File Storage** (PersonalFilController.cs)

   - Directory structure: `/files/{personalId}/`
   - Supported types: PDF, JPG, PNG
   - Group-associated files possible
   - Download with personal name prefix

2. **Azure Blob Storage** (PersonalBildeService.cs)
   - Container: `images`
   - SAS tok
     en access (24-hour expiration)
   - Thumbnail support
   - SHA1-based filenames

---

## Configuration & Deployment

### Configuration Files

#### appsettings.json

```json
{
  "ConnectionStrings": {
    "KvarteretConnection": "server=localhost;port=3306;uid=root;pwd=password;database=personaldatabasen",
    "AzureBlobStorage": "DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...;EndpointSuffix=core.windows.net"
  },
  "Keys": {
    "AzureBlobStorage": "ACCESS_KEY"
  },
  "Tokens": {
    "Key": "FooBarQuuxIsTheStandardTypeOfStringWeUse12345",
    "Issuer": "https://api.kvarteret.no/api",
    "Audience": "https://intern.kvarteret.no",
    "AccessExpiration": 45,
    "RefreshExpiration": 10080
  },
  "Email": {
    "Server": "smtp.gmail.com",
    "SenderName": "Kvarteret Internbevis",
    "SenderEmail": "noreply@kvarteret.no",
    "Account": "noreply@kvarteret.no",
    "Password": "PASSWORD"
  },
  "LocalTest": {
    "skipSSL": true
  },
  "ReturnExceptions": true,
  "Logging": {
    "LogLevel": {
      "Default": "Warning"
    }
  }
}
```

**Security Warning:** Secrets should be stored in environment variables or Azure Key Vault, not in `appsettings.json`.

### Docker Deployment

**Dockerfile:**

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine AS build-env
WORKDIR /app
COPY *.csproj ./
RUN dotnet restore
COPY . ./
RUN dotnet publish -c Release -o out

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine
WORKDIR /app
COPY --from=build-env /app/out .
EXPOSE 80
ENTRYPOINT ["dotnet", "KvarteretBackend.dll"]
```

**Container Benefits:**

- Multi-stage build (smaller image)
- Alpine Linux (minimal attack surface)
- Isolated runtime environment
- Easy horizontal scaling

### CORS Configuration

**Program.cs:75-82**

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        configurePolicy => configurePolicy
            .WithOrigins(
                "http://localhost:4200",
                "http://127.0.0.1:4200",
                "https://app-personal-frontend-bvdxdrfmabhhbchs.westeurope-01.azurewebsites.net/",
                "https://personal.kvarteret.no/"
            )
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials()
    );
});
```

**Allowed Origins:**

- Local development: `localhost:4200`, `127.0.0.1:4200`
- Azure staging: `app-personal-frontend-*.azurewebsites.net`
- Production: `personal.kvarteret.no`

### Environment-Specific Settings

**Development:**

- `appsettings.Development.json` overrides defaults
- `skipSSL: true` for local HTTPS bypass
- `ReturnExceptions: true` for debugging

**Production:**

- Environment variables override appsettings
- `ReturnExceptions: false` (hide error details)
- Azure App Service configuration

---

## Design Patterns

### 1. Dependency Injection

**Service Registration (Program.cs:102-104):**

```csharp
builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IPersonalBildeService, PersonalBildeService>();
```

**Controller Injection:**

```csharp
public PersonalController(
    IEmailSender emailSender,
    KvarteretDbContext context,
    UserManager<ApplicationUser> userManager,
    IAuthorizationService authService,
    ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
{
    this._emailSender = emailSender;
}
```

**Lifetime Types:**

- **Transient:** New instance per request (services)
- **Scoped:** One instance per request (DbContext, authorization handlers)
- **Singleton:** One instance for application lifetime (configuration)

### 2. DTO (Data Transfer Object) Pattern

**Purpose:** Separate API models from database entities

**Implementation:**

- **Entity:** Database representation with EF Core annotations
- **AddModel:** Create request with validation attributes
- **UpdateModel:** Update request with ID requirement
- **OutputModel:** Response with calculated/formatted fields

**Example:**

```csharp
// Entity
public class Personal : PersonalAbstract
{
    public virtual IEnumerable<Historie> historie { get; set; }
}

// Add DTO
public class PersonalAddModel : AddModel<Personal>
{
    [Required]
    public string fornavn { get; set; }

    public Personal ToEntity() => new Personal { fornavn = this.fornavn, ... };
}

// Output DTO
public record PersonalListItemModel(
    int id,
    string fornavn,
    string etternavn,
    int pingvinPoengSum,
    string? sisteSemester,
    DateTime? fodselsdato,
    string? telefon
);
```

### 3. Repository Pattern (Partial Implementation)

**Current State:**

- **DbContext Direct Access:** Controllers access `_context` directly
- **DbSet Abstraction:** Controllers use `_dbSet` for primary entity

**Example (PersonalController.cs:23):**

```csharp
private readonly DbSet<Personal> _dbSet;

public PersonalController(...) : base(...)
{
    this._dbSet = _context.personal;  // Abstracts table access
}
```

**Note:** Full repository pattern with interface abstraction not implemented.

### 4. Filter Pattern

**ValidateModelAttribute (Filters/ValidateModelAttribute.cs):**

Action filter that validates model state before controller action execution:

```csharp
public class ValidateModelAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            context.Result = new BadRequestObjectResult(context.ModelState);
        }
    }
}
```

**Usage:**

```csharp
[HttpPost]
[ValidateModel]  // Applied to POST endpoints
public IActionResult Add([FromBody] PersonalAddModel model) { ... }
```

### 5. Template Method Pattern

**Base Controllers:**

```csharp
// Base template
public abstract class KvarteretController : Controller
{
    protected async Task<bool> GroupAdminIsAuthorized(int id_gruppe) { ... }
    protected IActionResult Forbidden(string message = null) { ... }
}

// Database-specific extension
public abstract class DatabaseController : KvarteretController
{
    protected readonly KvarteretDbContext _context;
}

// Concrete implementation
public class PersonalController : DatabaseController
{
    // Inherits _context, GroupAdminIsAuthorized(), Forbidden()
}
```

### 6. Primary Constructor Pattern (C# 12)

**PersonalBildeService.cs:20:**

```csharp
public class PersonalBildeService(
    KvarteretDbContext context,
    IConfiguration configuration,
    ILoggerFactory loggerFactory
) : IPersonalBildeService
{
    private readonly ILogger _logger = loggerFactory.CreateLogger<PersonalBildeService>();

    // Parameters automatically become fields
    public async Task<Image?> GetImageSasFromPersonalId(int personalId)
    {
        var bilde = await context.personal_bilde.FindAsync(personalId);
        // ...
    }
}
```

---

## Data Flow

### Typical CRUD Operation Flow

#### Create Operation (POST /api/personal/add)

```
┌─────────────┐
│   Client    │
└──────┬──────┘
       │
       │ 1. HTTP POST with JSON body
       ▼
┌──────────────────────────────────────────┐
│  Middleware Pipeline                     │
│  ┌────────────────────────────────────┐ │
│  │ CORS → Auth → Authorization        │ │
│  └────────────────────────────────────┘ │
└──────────┬───────────────────────────────┘
           │
           │ 2. Validate JWT, check Gruppeadmin role
           ▼
┌──────────────────────────────────────────┐
│  ValidateModelAttribute Filter           │
│  - Check ModelState.IsValid              │
│  - Return 400 if validation fails        │
└──────────┬───────────────────────────────┘
           │
           │ 3. Model valid
           ▼
┌──────────────────────────────────────────┐
│  PersonalController.Add()                │
│  ┌────────────────────────────────────┐ │
│  │ var entity = model.ToEntity();     │ │
│  │                                    │ │
│  │ if (_dbSet.Any(x => x.epost ==    │ │
│  │     entity.epost))                │ │
│  │   return Conflict("Email exists");│ │
│  │                                    │ │
│  │ _dbSet.Add(entity);               │ │
│  │ _context.SaveChanges();           │ │
│  │                                    │ │
│  │ return Ok(entity.id);             │ │
│  └────────────────────────────────────┘ │
└──────────┬───────────────────────────────┘
           │
           │ 4. Add to DbContext (in-memory)
           ▼
┌──────────────────────────────────────────┐
│  Entity Framework Core                   │
│  - Track entity changes                  │
│  - Generate INSERT SQL                   │
└──────────┬───────────────────────────────┘
           │
           │ 5. Execute SQL transaction
           ▼
┌──────────────────────────────────────────┐
│  MySQL Database                          │
│  INSERT INTO personal                    │
│    (fornavn, etternavn, epost, ...)     │
│  VALUES (?, ?, ?, ...)                  │
│  RETURNING id;                          │
└──────────┬───────────────────────────────┘
           │
           │ 6. Return new ID
           ▼
┌──────────────────────────────────────────┐
│  Response Pipeline                       │
│  - Serialize result to JSON             │
│  - Add response headers                 │
│  - Cache headers (if applicable)        │
└──────────┬───────────────────────────────┘
           │
           │ 7. HTTP 200 OK + entity.id
           ▼
┌─────────────┐
│   Client    │ Receives new personnel ID
└─────────────┘
```

### Search Operation Flow (Advanced Search)

```
┌─────────────┐
│   Client    │
└──────┬──────┘
       │
       │ POST /api/search/getsearchresults
       │ { filters... }
       ▼
┌──────────────────────────────────────────────────────────┐
│  SearchController.GetSearchResults()                     │
│                                                          │
│  Step 1: Filter by birth date                           │
│  ┌────────────────────────────────────────────────────┐ │
│  │ var ids = _context.personal                        │ │
│  │     .Where(p => query.fodselFor == null ||        │ │
│  │                 p.fodselsdato < query.fodselFor)  │ │
│  │     .Where(p => query.fodselEtter == null ||      │ │
│  │                 p.fodselsdato > query.fodselEtter)│ │
│  │     .Select(x => x.id)                            │ │
│  │     .ToHashSet();                                 │ │
│  └────────────────────────────────────────────────────┘ │
│         │                                                │
│         │ Step 2: Apply group filters                   │
│         ▼                                                │
│  ┌────────────────────────────────────────────────────┐ │
│  │ if (query.inkluderGrupper != null)                │ │
│  │   ids = GetInkluderGrupperIds(query, ids, false);│ │
│  │                                                    │ │
│  │ // Loads historie records, filters in memory      │ │
│  │ // Applies AND/OR logic with HashSet operations   │ │
│  └────────────────────────────────────────────────────┘ │
│         │                                                │
│         │ Step 3: Apply course filters                  │
│         ▼                                                │
│  ┌────────────────────────────────────────────────────┐ │
│  │ if (query.inkluderKurs != null)                   │ │
│  │   ids = GetInkluderKursIds(query, ids);          │ │
│  └────────────────────────────────────────────────────┘ │
│         │                                                │
│         │ Step 4: Calculate pingvinpoeng                 │
│         ▼                                                │
│  ┌────────────────────────────────────────────────────┐ │
│  │ var pingvinPoeng = await                          │ │
│  │   AggregateCalculations.GetPingvinSummer(         │ │
│  │     ids, _context);                               │ │
│  │                                                    │ │
│  │ // Returns Dictionary<int, int>                   │ │
│  │ // Maps personalId → total points                │ │
│  └────────────────────────────────────────────────────┘ │
│         │                                                │
│         │ Step 5: Filter by pingvinpoeng range          │
│         ▼                                                │
│  ┌────────────────────────────────────────────────────┐ │
│  │ if (query.pingvinPoengUnder.HasValue)             │ │
│  │   ids.RemoveWhere(id =>                          │ │
│  │     pingvinPoeng[id] >= query.pingvinPoengUnder);│ │
│  └────────────────────────────────────────────────────┘ │
│         │                                                │
│         │ Step 6: Build result objects                  │
│         ▼                                                │
│  ┌────────────────────────────────────────────────────┐ │
│  │ var result = await _context.personal              │ │
│  │     .Where(y => ids.Contains(y.id))              │ │
│  │     .OrderByDescending(x => x.id)                │ │
│  │     .Select(x => new PersonalListItemModel(...)) │ │
│  │     .ToListAsync();                              │ │
│  └────────────────────────────────────────────────────┘ │
└──────────┬───────────────────────────────────────────────┘
           │
           │ Return List<PersonalListItemModel>
           ▼
┌─────────────┐
│   Client    │ Receives filtered, calculated results
└─────────────┘
```

### Authentication Token Refresh Flow

```
┌─────────────┐
│   Client    │ Access token expired
└──────┬──────┘
       │
       │ POST /api/account/createtoken
       │ { username, refresh_token }
       ▼
┌──────────────────────────────────────────────────────────┐
│  AccountController.CreateToken()                         │
│                                                          │
│  ┌────────────────────────────────────────────────────┐ │
│  │ user = await _userService.GetUserByUsername(...)   │ │
│  │                                                     │ │
│  │ if (model.RefreshToken != null)                   │ │
│  │ {                                                  │ │
│  │   var validToken = _userService.ValidateRefresh   │ │
│  │                      Token(model.RefreshToken);   │ │
│  │                                                     │ │
│  │   if (!validToken) return Unauthorized();         │ │
│  │                                                     │ │
│  │   var accessToken = await _userService            │ │
│  │                       .CreateAccessToken(user);   │ │
│  │                                                     │ │
│  │   return Ok(new {                                 │ │
│  │     access_token = tokenHandler.WriteToken(       │ │
│  │                      accessToken),                │ │
│  │     expiration = accessToken.ValidTo              │ │
│  │   });                                             │ │
│  │ }                                                  │ │
│  └────────────────────────────────────────────────────┘ │
└──────────┬───────────────────────────────────────────────┘
           │
           ▼
┌─────────────────────────────────────────┐
│  UserService.ValidateRefreshToken()     │
│                                         │
│  - Parse JWT                            │
│  - Validate signature with secret key  │
│  - Check expiration (7 days)           │
│  - Validate issuer & audience          │
│                                         │
│  return true/false                     │
└─────────────────────────────────────────┘
           │
           │ If valid
           ▼
┌─────────────────────────────────────────┐
│  UserService.CreateAccessToken()        │
│                                         │
│  - Get user claims                     │
│  - Get user role                       │
│  - Create JWT with 45-min expiration   │
│  - Sign with HS256 algorithm           │
│                                         │
│  return JwtSecurityToken               │
└─────────────┬───────────────────────────┘
              │
              │ New access token
              ▼
┌─────────────────────────────────────────┐
│  Client                                 │
│  - Store new access token               │
│  - Continue using refresh token         │
│    (valid for 7 days from issue)       │
└─────────────────────────────────────────┘
```

---

## Appendices

### Semester Encoding

**Format:** Integer `YYYYS` where:

- `YYYY` = Year
- `S` = Semester (1 = Spring/Vår, 2 = Fall/Høst)

**Examples:**

- `20241` = Spring 2024 (Vår)
- `20242` = Fall 2024 (Høst)
- `20251` = Spring 2025 (Vår)

**Utility:** `SemesterUtils.GetCurrentSemester()` calculates current semester based on date.

### Rabatt Trinn (Discount Tiers)

| Trinn | Meaning                   | Example Groups                                  |
| ----- | ------------------------- | ----------------------------------------------- |
| 3     | Internal Kvarteret groups | Vakt, PR-Etaten, Kraftetaten                    |
| 2     | BORG members              | Studentkoret Blandede Akademikere, Arme Riddere |
| 1     | Student discount          | Student organizations                           |
| 0     | External with discount    | friByte, BSTV, SRIB                             |
| null  | No discount               | (Not specified)                                 |

### Default Credentials

**Created by DbInitializer:**

```
Username: admin
Password: Password123
Role: Admin
```

**Security Warning:** Change default password immediately after deployment.

---

## Document Metadata

**Created:** January 2026
**Author:** Code Review Analysis
**Version:** 1.0
**Framework:** ASP.NET Core 8.0
**Database:** MySQL 8.0

For code review findings and security recommendations, see `CODE_REVIEW.md`.
