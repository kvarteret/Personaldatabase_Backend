# Code and Architecture Review: Kvarteret Backend

**Review Date**: 2026-01-20
**Codebase**: .NET Backend (ASP.NET Core)
**Lines of Code**: ~7,550 production code across 118 C# files
**Test Coverage**: 11 test files (9% of codebase)

---

## Executive Summary

The Kvarteret Backend is a well-structured ASP.NET Core application following layered architecture principles with clear domain-driven organization. The codebase demonstrates:

**Strengths:**
- Clean separation of concerns (Controllers → Services → Repositories)
- Modern dependency injection throughout
- Custom exception handling with proper HTTP status mapping
- Recent refactoring toward domain-driven organization
- Good authorization infrastructure (JWT + role-based + custom policies)

**Critical Issues:**
- **Security vulnerabilities** (weak password requirements, hardcoded URLs, HTTP metadata disabled)
- **Inconsistent async/await** usage causing potential performance issues
- **Low test coverage** (no service/repository tests)
- **DateTime.Now vs UtcNow** inconsistency causing timezone bugs
- **N+1 query risks** in some repository methods
- **Mixed naming conventions** (Norwegian database, English application code)

**Overall Assessment**: The architecture is solid with evidence of ongoing modernization, but requires security hardening, consistency improvements, and expanded test coverage before production deployment.

---

## 1. Architecture Analysis

### 1.1 Overall Structure

**Pattern**: Layered Architecture / N-Tier with Domain-Driven Design influences

```
Controllers (Presentation Layer)
    ↓
Services (Business Logic)
    ↓
Repositories (Data Access)
    ↓
DbContext → MySQL Database
```

**Domain Organization** (8 functional domains):
- Personal (personnel records)
- Grupper (groups)
- Historie (work history)
- Kurs (courses)
- Verv (roles/positions with points)
- Paarorende (emergency contacts)
- Internkort (access cards)
- Identity (authentication)

Each domain has dedicated Controller(s), Service(s), Repository(ies) organized in matching folder structures.

### 1.2 Key Files

**Critical Infrastructure:**
- `/Program.cs` - Application startup, DI configuration, middleware pipeline
- `/Data/KvarteretDBContext.cs` - EF Core DbContext with 13 DbSets
- `/Data/DbInitializer.cs` - Database seeding and initialization
- `/Data/Repositories/RepositoryBase.cs` - Generic repository base class
- `/Controllers/KvarteretController.cs` - Base controller with common functionality

**Configuration:**
- `/KvarteretBackend.csproj` - Project dependencies and build settings
- `/appsettings.json` - Base configuration
- `/appsettings.Development.json` - Development overrides

### 1.3 Technology Stack

**Core Framework:**
- .NET 10.0 SDK (upgrading from .NET 8)
- ASP.NET Core (Web API)

**Database:**
- Entity Framework Core 8.0.11
- MySQL 8.0 (Pomelo.EntityFrameworkCore.MySql 8.0.2)
- Code-first migrations

**Authentication:**
- ASP.NET Core Identity
- JWT Bearer tokens (Microsoft.AspNetCore.Authentication.JwtBearer 8.0.11)
- Custom authorization handlers

**External Services:**
- Azure Blob Storage 12.23.0 (file/image storage)
- MailKit 2.1.0 (SMTP email)
- SixLabors.ImageSharp 3.1.12 (image processing)

**API Documentation:**
- Swashbuckle 6.8.1 (Swagger/OpenAPI)

### 1.4 Architectural Strengths

1. **Clear Separation of Concerns**: Controllers handle HTTP, Services handle business logic, Repositories handle data access
2. **Repository Pattern**: Interfaces enable testability, base class reduces duplication
3. **Custom Exception Handling**: Business exceptions (`NotFoundException`, `DuplicateException`, `BusinessRuleException`) map to appropriate HTTP status codes
4. **Comprehensive DI**: All dependencies registered with proper lifetimes (Transient/Scoped)
5. **Domain Organization**: Code grouped by business domain for maintainability
6. **Authorization Layers**: Role-based + custom group-level permissions

### 1.5 Architectural Weaknesses

1. **No Unit of Work Pattern**: SaveChanges called in individual repositories rather than centralized transaction management
2. **Action-Based Routing**: `/api/[controller]/[action]` instead of RESTful HTTP verb routing
3. **Monolithic Structure**: All code in single project (though well-organized internally)
4. **Mixed Abstraction Levels**: Some controllers access repositories directly instead of through services
5. **Tight Coupling in Authorization**: Authorization handler directly accesses DbContext instead of using repository

### 1.6 Architecture Deep Dive

This section provides detailed analysis of each architectural layer and pattern implementation.

#### 1.6.1 Layered Architecture Pattern

The application follows a **traditional N-Tier architecture** with clear vertical slicing by domain. Each request flows through all layers:

```
┌─────────────────────────────────────────────────────────────────┐
│                     HTTP Request (Client)                       │
└────────────────────────────┬────────────────────────────────────┘
                             │
┌────────────────────────────▼────────────────────────────────────┐
│  PRESENTATION LAYER                                             │
│  Controllers/                                                   │
│  - Handles HTTP concerns (routing, status codes, auth)         │
│  - Model validation (data annotations)                         │
│  - Delegates to Service layer                                  │
│  Files: PersonalController, GrupperController, etc.            │
└────────────────────────────┬────────────────────────────────────┘
                             │
┌────────────────────────────▼────────────────────────────────────┐
│  APPLICATION LAYER                                              │
│  Application/Services/                                          │
│  - Business logic & validation                                 │
│  - Orchestrates repositories                                   │
│  - DTO mapping (database ↔ API contracts)                      │
│  - Business exception handling                                 │
│  Files: PersonalService, GrupperService, etc.                  │
└────────────────────────────┬────────────────────────────────────┘
                             │
┌────────────────────────────▼────────────────────────────────────┐
│  DATA ACCESS LAYER                                              │
│  Data/Repositories/                                             │
│  - CRUD operations via EF Core                                 │
│  - Complex queries (joins, aggregations)                       │
│  - Transaction management (SaveChanges)                        │
│  Files: PersonalRepository, GrupperRepository, etc.            │
└────────────────────────────┬────────────────────────────────────┘
                             │
┌────────────────────────────▼────────────────────────────────────┐
│  PERSISTENCE LAYER                                              │
│  Data/KvarteretDbContext.cs                                     │
│  - EF Core DbContext (IdentityDbContext)                       │
│  - Entity configuration (FluentAPI)                            │
│  - 13 DbSets mapped to MySQL tables                            │
└────────────────────────────┬────────────────────────────────────┘
                             │
                     ┌───────▼────────┐
                     │  MySQL 8.0 DB  │
                     └────────────────┘
```

#### 1.6.2 Controller Hierarchy and Inheritance

**Three-Level Controller Hierarchy:**

```
KvarteretController (Base)
    ├─ DatabaseController (Intermediate)
    │   ├─ PersonalController
    │   ├─ GrupperController
    │   ├─ HistorieController
    │   ├─ KursController
    │   ├─ VervController
    │   └─ PaarorendeController
    └─ AccountController (Identity - bypasses DatabaseController)
```

**KvarteretController** (`/Controllers/KvarteretController.cs`):
- **Purpose**: Foundation for all controllers
- **Dependencies Injected**:
  - `UserManager<ApplicationUser>` - ASP.NET Identity user management
  - `IAuthorizationService` - Custom authorization
  - `ILoggerFactory` - Structured logging
- **Provides**:
  - Error message constants (EntityAlreadyExists, EntityDoesNotExist, etc.)
  - `GroupAdminIsAuthorized(int groupId)` - Custom authorization helper
  - `AddErrors(IdentityResult)` - ModelState error helper
  - `Forbidden()` - HTTP 403 helper methods

**DatabaseController** (`/Controllers/DatabaseController.cs`):
- **Purpose**: Intermediate layer for database-related controllers
- **Current State**: Pass-through (no additional functionality)
- **Design Intent**: Placeholder for future database-specific functionality

**Domain Controllers**:
Each domain controller follows this pattern:

```csharp
// Example: PersonalController.cs
[Authorize(Roles = AuthConstants.AllRoles)]
[Route("api/[controller]/[action]")]
public class PersonalController : DatabaseController
{
    private readonly IPersonalService _personalService;
    // ... other service dependencies

    // Constructor injection
    public PersonalController(
        IPersonalService personalService,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
    {
        _personalService = personalService;
    }

    // Action methods with specific authorization
    [HttpPost]
    [Authorize(Roles = AuthConstants.Admin)]
    public async Task<IActionResult> Add([FromBody] CreatePersonalRequest request)
    {
        var id = await _personalService.CreatePerson(request);
        return Ok(id);
    }
}
```

**Routing Convention**:
- All controllers use action-based routing: `[Route("api/[controller]/[action]")]`
- Results in URLs like: `/api/Personal/Add`, `/api/Grupper/GetAll`
- HTTP verb attributes: `[HttpPost]`, `[HttpGet]`, `[HttpPut]`, `[HttpDelete]`

#### 1.6.3 Service Layer Pattern

The service layer implements the **Service Layer Pattern** with interface-based contracts for dependency injection.

**Interface-Implementation Pairs**:
```
IPersonalService → PersonalService
IGrupperService → GrupperService
IHistorieService → HistorieService
IKursService → KursService
IVervService → VervService
IUserService → UserService
etc.
```

**Service Responsibilities** (Example: PersonalService):

```csharp
public class PersonalService : IPersonalService
{
    private readonly IPersonalRepository _personalRepo;
    private readonly ILogger<PersonalService> _logger;

    // Dependency injection
    public PersonalService(
        IPersonalRepository personalRepo,
        ILogger<PersonalService> logger)
    {
        _personalRepo = personalRepo;
        _logger = logger;
    }

    // Business logic with validation
    public async Task<int> CreatePerson(CreatePersonalRequest request)
    {
        // 1. Business rule validation
        var emailAlreadyExists = await _personalRepo.EmailExists(request.Email);
        if (emailAlreadyExists)
        {
            _logger.LogWarning("Attempted to create person with duplicate email: {Email}", request.Email);
            throw new DuplicateException("Db.Personal", request.Email);
        }

        // 2. DTO → Entity mapping
        var newPerson = new Db.Personal
        {
            fornavn = request.FirstName,
            etternavn = request.LastName,
            epost = request.Email,
            // ... other fields
            opprettet = DateTime.UtcNow
        };

        // 3. Repository orchestration
        await _personalRepo.Create(newPerson);
        await _personalRepo.SaveChanges();

        // 4. Logging
        _logger.LogInformation("Created person {PersonId}: {FirstName} {LastName}", ...);

        return newPerson.id;
    }
}
```

**Service Layer Patterns Observed**:

1. **DTO Pattern**: Services accept/return DTOs, not database entities
   - Input: `CreatePersonalRequest`, `UpdatePersonalRequest`
   - Output: `PersonalDetails`, `PersonalSummary`
   - Mapping: Manual (DTO properties → Entity fields)

2. **Business Exception Pattern**:
   - `NotFoundException` - Entity doesn't exist
   - `DuplicateException` - Unique constraint violation
   - `BusinessRuleException` - General business rule violation

3. **Repository Orchestration**:
   - Services call multiple repositories if needed
   - Services handle cross-entity business logic
   - Example: HistorieService aggregates data from Grupper, Verv, Personal

4. **Logging Pattern**:
   - Structured logging with ILogger
   - Log business events (creation, updates, validation failures)
   - Include relevant context (IDs, email addresses)

#### 1.6.4 Repository Pattern Implementation

**Generic Repository Base Class** (`/Data/Repositories/RepositoryBase.cs`):

```csharp
public abstract class RepositoryBase<TEntity> where TEntity : class
{
    protected readonly KvarteretDbContext _context;
    protected readonly DbSet<TEntity> _dbSet;
    protected readonly ILogger _logger;

    // Standard CRUD operations
    public virtual async Task<TEntity?> GetById(int id)
    public virtual async Task<List<TEntity>> GetAll()
    public virtual async Task<TEntity> Add(TEntity entity)
    public virtual void Update(TEntity entity)
    public virtual void Delete(TEntity entity)
    public virtual async Task<bool> Exists(int id)
    public virtual async Task<int> SaveChanges()

    // Protected helper for complex queries
    protected IQueryable<TEntity> Query()
}
```

**Domain-Specific Repository Pattern**:

Each repository extends RepositoryBase and adds domain-specific queries:

```csharp
public interface IPersonalRepository
{
    // Inherited from base
    Task<Personal?> GetById(int id);
    Task<List<Personal>> GetAll();
    // ... standard CRUD

    // Domain-specific queries
    Task<Personal?> GetPersonWithIncludes(int id, PersonalIncludes includes);
    Task<bool> EmailExists(string email, int? excludeId = null);
    Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds);
    Task<List<PersonalListItemModel>> GetAllListItems();
}

public class PersonalRepository : RepositoryBase<Personal>, IPersonalRepository
{
    public PersonalRepository(KvarteretDbContext context, ILogger<PersonalRepository> logger)
        : base(context, logger) { }

    // Domain-specific implementation
    public async Task<Personal?> GetPersonWithIncludes(int id, PersonalIncludes includes)
    {
        var query = _dbSet.AsQueryable();
        query = ApplyIncludes(query, includes);
        return await query.FirstOrDefaultAsync(p => p.id == id);
    }

    // Complex queries using EF Core
    public async Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds)
    {
        return await _context.historie
            .Where(h => personIds.Contains(h.id_personal))
            .Where(h => h.signert_kontrakt)
            .Where(h => h.verv != null)
            .GroupBy(h => h.id_personal)
            .Select(g => new { PersonId = g.Key, Total = g.Sum(h => h.verv.pingvinpoeng) })
            .ToDictionaryAsync(x => x.PersonId, x => x.Total);
    }
}
```

**Repository Pattern Strengths**:
- Interface-based design enables unit testing with mocks
- Generic base eliminates CRUD duplication
- Domain repositories extend with specialized queries
- Encapsulates all EF Core/database concerns

**Repository Pattern Weaknesses**:
- SaveChanges in repositories violates Unit of Work pattern
- Each repository manages its own transaction boundary
- No cross-repository transaction management

#### 1.6.5 Dependency Injection Architecture

**Service Registration** (`/Program.cs:108-133`):

```csharp
// Repository registrations (Scoped - per HTTP request)
builder.Services.AddScoped<IPersonalRepository, PersonalRepository>();
builder.Services.AddScoped<IGrupperRepository, GrupperRepository>();
builder.Services.AddScoped<IHistorieRepository, HistorieRepository>();
// ... all repositories

// Service registrations (Transient - new instance per injection)
builder.Services.AddTransient<IPersonalService, PersonalService>();
builder.Services.AddTransient<IGrupperService, GrupperService>();
builder.Services.AddTransient<IHistorieService, HistorieService>();
// ... all services

// External service registrations
builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddTransient<IAzureBlobStorageService, AzureBlobStorageService>();

// Authorization handlers (Singleton)
builder.Services.AddSingleton<IAuthorizationHandler, HasGroupAuthorityHandler>();
```

**Dependency Lifetime Choices**:
- **Scoped** (Repositories, DbContext): One instance per HTTP request
  - Rationale: DbContext should be scoped to request for change tracking
- **Transient** (Services): New instance per injection
  - Rationale: Stateless services, lightweight, no caching
- **Singleton** (Authorization handlers): One instance for application lifetime
  - Rationale: Stateless, invoked frequently, minimal overhead

**Dependency Flow Example**:

```
HTTP Request
    │
    ├─> PersonalController (Scoped - per request)
    │      │
    │      ├─> IPersonalService (Transient)
    │      │      │
    │      │      └─> IPersonalRepository (Scoped)
    │      │             │
    │      │             └─> KvarteretDbContext (Scoped)
    │      │
    │      └─> UserManager<ApplicationUser> (Scoped - ASP.NET Identity)
    │
    └─> IAuthorizationService → HasGroupAuthorityHandler (Singleton)
                                     │
                                     └─> KvarteretDbContext (Scoped) ← ISSUE!
```

**DI Anti-Pattern Identified**:
- `HasGroupAuthorityHandler` is Singleton but injects Scoped `DbContext`
- This violates lifetime rules (longer-lived service can't inject shorter-lived dependency)
- Current implementation likely works due to ASP.NET Core's service provider scope handling
- **Should inject repository instead of DbContext**

#### 1.6.6 Authorization Architecture

**Three-Tier Role Hierarchy**:

```
Admin (Highest Privileges)
    │
    ├─ Can access all resources
    ├─ Can manage all groups
    └─ Bypasses group-level authorization

Gruppeadmin (Group Administrator)
    │
    ├─ Can access resources they administer
    ├─ Group-level permissions via grupper_admin_kobling table
    └─ Subject to custom authorization policies

Frivillig (Volunteer - Base Role)
    │
    └─ Read-only access to most resources
```

**Authorization Flow**:

```
┌──────────────────────────────────────────────────────────────┐
│  1. Request hits controller action                           │
│     [Authorize(Roles = "Admin,Gruppeadmin")]                 │
└────────────────────┬─────────────────────────────────────────┘
                     │
                     ▼
┌──────────────────────────────────────────────────────────────┐
│  2. ASP.NET Core checks JWT claims                           │
│     - Is user authenticated?                                 │
│     - Does user have required role?                          │
└────────────────────┬─────────────────────────────────────────┘
                     │
                     ▼ (If role check passes)
┌──────────────────────────────────────────────────────────────┐
│  3. Controller calls GroupAdminIsAuthorized(groupId)         │
│     - Base controller helper method                          │
└────────────────────┬─────────────────────────────────────────┘
                     │
                     ▼
┌──────────────────────────────────────────────────────────────┐
│  4. IAuthorizationService.AuthorizeAsync(...)                │
│     - Invokes HasGroupAuthorityHandler                       │
└────────────────────┬─────────────────────────────────────────┘
                     │
                     ▼
┌──────────────────────────────────────────────────────────────┐
│  5. HasGroupAuthorityHandler logic:                          │
│     - If user is Admin: ALLOW                                │
│     - If user is Gruppeadmin:                                │
│         Check grupper_admin_kobling table                    │
│         If (userId, gruppeId) exists: ALLOW                  │
│         Else: DENY                                           │
│     - All others: DENY                                       │
└──────────────────────────────────────────────────────────────┘
```

**Authorization Handler Implementation**:

```csharp
// /Authorization/HasGroupAuthorityHandler.cs
public class HasGroupAuthorityHandler : AuthorizationHandler<GruppeadminRequirement>
{
    private readonly KvarteretDbContext _context; // ← Should use repository

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        GruppeadminRequirement requirement)
    {
        // Admins bypass group checks
        if (context.User.IsInRole(AuthConstants.Admin))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Gruppeadmins checked against database
        if (context.User.IsInRole(AuthConstants.Gruppeadmin))
        {
            // ISSUE: Synchronous Find() in async method
            var isAdminOfGroup = _context.grupper_admin_kobling
                .Find(requirement.userId, requirement.gruppeId) != null;

            if (isAdminOfGroup)
            {
                context.Succeed(requirement);
            }
        }

        return Task.CompletedTask;
    }
}
```

**Authorization Issues**:
1. Direct DbContext access violates repository pattern
2. Synchronous `Find()` in async authorization pipeline
3. No error handling if database unavailable
4. Singleton handler injecting Scoped DbContext (lifetime violation)

#### 1.6.7 Middleware Pipeline

**Request Pipeline** (`/Program.cs`):

```
HTTP Request
    │
    ├─> CORS Middleware (allow specific origins)
    │
    ├─> HTTPS Redirection (enforced unless skipSSL)
    │
    ├─> Routing Middleware
    │
    ├─> Authentication Middleware
    │   └─> JWT Bearer Token Validation
    │       - ValidateIssuer
    │       - ValidateAudience
    │       - ValidateLifetime
    │       - IssuerSigningKey
    │
    ├─> Authorization Middleware
    │   └─> Role-based + Custom Policies
    │
    ├─> Global Exception Handler
    │   └─> Maps exceptions to HTTP status codes
    │       - NotFoundException → 404
    │       - DuplicateException → 409
    │       - BusinessRuleException → 400
    │       - All others → 500
    │
    ├─> Controller Action Execution
    │   └─> Model Validation (ValidateModel filter)
    │
    └─> Response
```

**Global Exception Handler** (`/Program.cs:195-246`):

```csharp
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionHandlerPathFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        var exception = exceptionHandlerPathFeature?.Error;

        // Log exception with context
        logger.LogError(exception,
            "Unhandled exception for {User} at {Method} {Path}",
            context.User?.Identity?.Name ?? "Anonymous",
            context.Request.Method,
            context.Request.Path);

        // Map exception to HTTP status
        var (statusCode, message) = exception switch
        {
            NotFoundException => (404, exception.Message),
            DuplicateException => (409, exception.Message),
            BusinessRuleException => (400, exception.Message),
            _ => (500, returnExceptions ? exception.Message : "An error occurred")
        };

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { error = message });
    });
});
```

**Middleware Configuration Highlights**:
- CORS enabled for specific origins (localhost + production URLs)
- HTTPS required in production (configurable via skipSSL)
- Swagger UI enabled in all environments
- Static files disabled (API-only)
- Custom FormOptions for large file uploads (60MB multipart, 600MB buffer)

#### 1.6.8 Domain-Driven Organization

The codebase exhibits **vertical slicing** by business domain:

```
Personal/                  Grupper/                   Historie/
├─ PersonalController      ├─ GrupperController       ├─ HistorieController
├─ PersonalService         ├─ GrupperService          ├─ HistorieService
├─ PersonalRepository      ├─ GrupperRepository       ├─ HistorieRepository
└─ DTOs/                   └─ DTOs/                   └─ DTOs/
   ├─ CreatePersonalReq       ├─ CreateGrupperReq        ├─ CreateHistorieReq
   ├─ UpdatePersonalReq       ├─ UpdateGrupperReq        ├─ UpdateHistorieReq
   ├─ PersonalDetails         ├─ GrupperDetails          └─ HistorieDetails
   └─ PersonalSummary         └─ GrupperSummary
```

**Benefits of Domain Organization**:
- Related code co-located (easier to understand and modify)
- Clear domain boundaries reduce coupling
- Teams can work on different domains with minimal conflicts
- New developers can understand one domain at a time

**Domain Relationships**:
- **Personal**: Core entity representing people
- **Grupper**: Groups that people join
- **Historie**: Junction entity tracking person-group-role relationships per semester
- **Verv**: Roles/positions within groups (with pingvinpoeng points)
- **Kurs**: Courses associated with groups
- **Paarorende**: Emergency contacts for people
- **Internkort**: Access cards for people

#### 1.6.9 Comparison with Standard .NET Architectures

**Clean Architecture Comparison**:

| Layer | Clean Architecture | This Codebase | Match? |
|-------|-------------------|---------------|--------|
| **Presentation** | UI/Controllers | Controllers/ | ✓ Yes |
| **Application** | Use Cases/App Services | Application/Services/ | ✓ Yes |
| **Domain** | Entities, Business Rules | Models/Database/ | ⚠️ Anemic |
| **Infrastructure** | Data Access, External | Data/, ExternalServices/ | ✓ Yes |

**Differences from Clean Architecture**:
1. **Anemic Domain Model**: Entities are data containers with no behavior
   - Business logic in Services, not Entities
   - Entities don't enforce invariants themselves
2. **No Domain Services**: All logic in Application Services
3. **Tight Coupling**: Services depend on concrete infrastructure (repositories)
4. **No Use Cases**: Services handle multiple use cases (not single-responsibility)

**Onion Architecture Comparison**:

```
               ┌─────────────────────┐
               │   Infrastructure    │  ← ExternalServices/, Data/
               │   (outermost)       │
               ├─────────────────────┤
               │   Application       │  ← Application/Services/
               ├─────────────────────┤
               │   Domain            │  ← Models/Database/ (anemic)
               │   (core)            │
               └─────────────────────┘
```

**Matches Onion Architecture**:
- Dependency direction: Infrastructure → Application → Domain
- Core domain has no external dependencies
- Application layer orchestrates domain and infrastructure

**Deviates from Onion Architecture**:
- Domain layer is anemic (no rich behavior)
- No domain events or aggregates
- Services in Application layer contain too much logic

**Traditional N-Tier vs This Codebase**:

| N-Tier Layer | This Codebase | Notes |
|--------------|---------------|-------|
| **Presentation** | Controllers/ | ✓ Thin controllers delegate to services |
| **Business Logic** | Application/Services/ | ✓ Contains all business rules |
| **Data Access** | Data/Repositories/ | ✓ EF Core abstracted via repository |
| **Database** | MySQL via EF Core | ✓ Code-first migrations |

**This codebase is best described as**: **Traditional N-Tier architecture with domain-driven organization and Clean Architecture influences**.

#### 1.6.10 Data Model and Entity Relationships

**Entity Relationship Diagram**:

```
┌─────────────────────────────────────────────────────────────────────┐
│                        ApplicationUser                              │
│  (ASP.NET Identity)                                                 │
│  - Id (int, PK)                                                     │
│  - UserName, Email, PasswordHash                                    │
└──────────────────┬──────────────────────────────────────────────────┘
                   │
                   │ M:N (via grupper_admin_kobling)
                   │
┌──────────────────▼──────────────────────────────────────────────────┐
│                          Grupper                                    │
│  - id (int, PK)                                                     │
│  - navn (string)                                                    │
│  - rabatt_trinn (int)  ← 4 discount levels                         │
│  - opprettet (datetime)                                             │
└──────────────────┬──────────────────────────────────────────────────┘
                   │
                   │ 1:N                         M:N (via grupper_kurs_kobling)
                   │                             │
         ┌─────────▼─────────┐          ┌───────▼─────────┐
         │     Historie      │          │      Kurs       │
         │  - id (int, PK)   │          │  - id (int, PK) │
         │  - id_personal ───┼───┐      │  - navn         │
         │  - id_gruppe      │   │      │  - beskrivelse  │
         │  - id_verv ───────┼─┐ │      │  - obligatorisk │
         │  - semester (int) │ │ │      └─────────────────┘
         │  - signert_kontakt│ │ │
         └───────────────────┘ │ │
                               │ │
              ┌────────────────┘ │
              │  M:N via         │
              │  historie_kurs   │
              │                  │
         ┌────▼────────┐    ┌───▼──────────────┐
         │    Verv     │    │     Personal     │
         │ - id (PK)   │    │  - id (int, PK)  │
         │ - navn      │    │  - fornavn       │
         │ - pingvin   │    │  - etternavn     │
         │   poeng     │    │  - epost (unique)│
         └─────────────┘    │  - kjonn         │
                            │  - fodselsdato   │
                            │  - telefon       │
                            │  - gateadresse   │
                            │  - postnummerid  │
                            │  - opprettet     │
                            └───┬──────────┬───┘
                                │          │
                  ┌─────────────┘          └──────────────┐
                  │ 1:1                              1:N  │
       ┌──────────▼────────────┐          ┌──────────────▼─────────┐
       │   Personal_Bilde      │          │      Paarorende        │
       │  - id_personal (PK)   │          │  - id (int, PK)        │
       │  - filename           │          │  - id_personal (FK)    │
       │  - blobName           │          │  - navn                │
       └───────────────────────┘          │  - telefon             │
                                          │  - forhold (relation)   │
       ┌───────────────────────┐          └────────────────────────┘
       │    PersonalFil        │
       │  - id (int, PK)       │          ┌────────────────────────┐
       │  - id_personal (FK)   │          │    Personal_Kort       │
       │  - filename           │          │  - id (int, PK)        │
       │  - blobName           │          │  - id_personal (FK)    │
       │  - opprettet          │          │  - kortnummer (unique) │
       └───────────────────────┘          │  - gyldig_til          │
                                          │  - merknad             │
                                          └────────────────────────┘
```

**Key Entity Analysis**:

**1. Personal (Core Entity)**
- **Purpose**: Represents personnel/volunteers in the organization
- **Discriminator Pattern**: Uses Table-Per-Hierarchy (TPH) inheritance
  - `Personal` - Active personnel
  - `NyttPersonal` - New applicants/pending personnel
  - Discriminator column distinguishes types
- **Norwegian Fields**: fornavn (first name), etternavn (last name), epost (email), kjonn (gender)
- **Unique Constraint**: Email must be unique
- **Related Entities**: Historie, Paarorende, Personal_Bilde, PersonalFil, Personal_Kort

**2. Historie (Junction/Event Entity)**
- **Purpose**: Tracks person-group-role relationships per semester
- **Composite Purpose**: Acts as both junction table and event log
- **Key Fields**:
  - `semester` (int): Semester code (e.g., 20251 = 2025 spring, 20252 = 2025 fall)
  - `signert_kontrakt` (bool): Whether contract signed (affects pingvinpoeng calculation)
  - `id_verv` (nullable): Optional role/position in group
- **Business Logic**: Core entity for tracking volunteer history and calculating points

**3. Grupper (Groups)**
- **Purpose**: Represents organizational groups/departments
- **Rabatt_trinn**: 4-level discount system for members
- **Relationships**:
  - M:N with ApplicationUser (via grupper_admin_kobling) - group administrators
  - M:N with Kurs (via grupper_kurs_kobling) - required courses
  - 1:N with Historie - member history

**4. Verv (Roles/Positions)**
- **Purpose**: Roles within groups with point values
- **pingvinpoeng**: Points awarded for completing role (used for rewards/tracking)
- **Used in**: Historie records to track role assignments

**5. Kurs (Courses)**
- **Purpose**: Training courses for volunteers
- **obligatorisk** (bool): Whether course is mandatory
- **Relationships**: M:N with Grupper (course requirements per group)

**6. Paarorende (Emergency Contacts)**
- **Purpose**: Emergency contacts for personnel
- **forhold**: Relationship type (parent, sibling, spouse, etc.)

**7. Personal_Kort (Access Cards)**
- **Purpose**: Physical access cards for personnel
- **kortnummer**: Unique card number
- **gyldig_til**: Expiration date

**8. Personal_Bilde / PersonalFil (Media)**
- **Purpose**: Profile pictures and document attachments
- **Storage**: Azure Blob Storage (blobName references Azure blob)
- **Personal_Bilde**: 1:1 relationship (one profile picture)
- **PersonalFil**: 1:N relationship (multiple documents)

**Junction Tables**:

**grupper_admin_kobling**:
- **Purpose**: Maps users to groups they can administer
- **Composite Key**: (id_user, id_gruppe)
- **Usage**: Authorization checks in HasGroupAuthorityHandler

**grupper_kurs_kobling**:
- **Purpose**: Maps required courses to groups
- **Composite Key**: (id_kurs, id_gruppe)

**historie_kurs**:
- **Purpose**: Tracks course completions per historie entry
- **Links**: Historie records to completed Kurs

**Schema Normalization Analysis**:

- **3NF Compliance**: Generally follows 3rd Normal Form
- **Denormalization**: None observed (could benefit from caching aggregate data)
- **Calculated Fields**: pingvinpoeng sums calculated on-demand (performance concern)

**Database Configuration** (`/Data/KvarteretDBContext.cs`):

```csharp
public class KvarteretDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    // 13 DbSets
    public DbSet<Grupper> grupper { get; set; }
    public DbSet<Grupper_Admin_Kobling> grupper_admin_kobling { get; set; }
    public DbSet<Grupper_Kurs_Kobling> grupper_kurs_kobling { get; set; }
    public DbSet<Historie> historie { get; set; }
    public DbSet<Historie_Kurs> historie_kurs { get; set; }
    public DbSet<Kurs> kurs { get; set; }
    public DbSet<Paarorende> paarorende { get; set; }
    public DbSet<Personal> personal { get; set; }
    public DbSet<NyttPersonal> nytt_personal { get; set; }
    public DbSet<Personal_Bilde> personal_bilde { get; set; }
    public DbSet<PersonalFil> personal_fil { get; set; }
    public DbSet<Personal_Kort> personal_kort { get; set; }
    public DbSet<Verv> verv { get; set; }
    public DbSet<Registrering> registrering { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Composite keys
        builder.Entity<Grupper_Admin_Kobling>()
            .HasKey(k => new { k.id_user, k.id_gruppe });

        builder.Entity<Grupper_Kurs_Kobling>()
            .HasKey(k => new { k.id_kurs, k.id_gruppe });

        builder.Entity<Personal_Bilde>()
            .HasKey(k => new { k.id_personal }); // 1:1 enforced via PK

        // Relationships via FluentAPI
        builder.Entity<Personal>()
            .HasMany<Historie>(h => h.historie)
            .WithOne()
            .HasForeignKey(h => h.id_personal);

        builder.Entity<Historie>()
            .HasOne<Grupper>(h => h.gruppe)
            .WithMany()
            .HasForeignKey(h => h.id_gruppe);

        builder.Entity<Historie>()
            .HasOne<Verv>(h => h.verv)
            .WithMany()
            .HasForeignKey(h => h.id_verv);
    }
}
```

**Schema Issues Identified**:

1. **No Foreign Key Constraints in Migrations**: FluentAPI defines relationships but migrations don't create FK constraints
2. **Missing Indexes**: No explicit indexes on frequently queried columns (epost, semester, kortnummer)
3. **DateTime Storage**: No explicit DateTimeKind configuration (UTC vs Local ambiguity)
4. **Cascading Deletes**: Not explicitly configured (defaults to Restrict)

#### 1.6.11 External Services Architecture

**External Service Integration Patterns**:

```
┌─────────────────────────────────────────────────────────────────┐
│                     Application Layer                           │
└────────┬───────────────────────────────────────────┬────────────┘
         │                                           │
         │ DI                                        │ DI
         │                                           │
┌────────▼──────────────────┐          ┌────────────▼─────────────┐
│  IAzureBlobStorageService │          │      IEmailSender        │
│                           │          │                          │
│  AzureBlobStorageService  │          │      (MailKit)           │
└────────┬──────────────────┘          └────────┬─────────────────┘
         │                                      │
         │ Azure SDK                            │ SMTP
         │                                      │
┌────────▼──────────────────┐          ┌───────▼──────────────────┐
│   Azure Blob Storage      │          │    Gmail SMTP Server     │
│   (personaldatabasen)     │          │   smtp.gmail.com:587     │
│   - personal_bilder       │          │   TLS 1.2                │
│   - personal_filer        │          │                          │
└───────────────────────────┘          └──────────────────────────┘
```

**1. Azure Blob Storage Service**

**Implementation** (`/ExternalServices/Azure/AzureBlobStorageService.cs`):

```csharp
public class AzureBlobStorageService : IAzureBlobStorageService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AzureBlobStorageService> _logger;

    // Upload blob to Azure
    public async Task UploadBlobAsync(string containerName, string blobName, Stream content)
    {
        var containerClient = GetBlobServiceClient()
            .GetBlobContainerClient(containerName);

        await containerClient.CreateIfNotExistsAsync();
        var blobClient = containerClient.GetBlobClient(blobName);
        await blobClient.UploadAsync(content, overwrite: true);
    }

    // Generate SAS URI for secure access
    public Task<string> GetBlobSasUriAsync(string containerName, string blobName)
    {
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = blobName,
            Resource = "b",
            StartsOn = DateTimeOffset.UtcNow,
            ExpiresOn = DateTimeOffset.UtcNow.AddDays(1), // 24-hour access
        };

        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        var storageSharedKeyCredential = new StorageSharedKeyCredential(
            accountName,
            _configuration.GetSection("Keys")
                .GetValue<string>("AzureBlobStorage")
        );

        // Return signed URL
        return Task.FromResult(uriBuilder.ToUri().ToString());
    }
}
```

**Usage Pattern**:
- **Profile Pictures**: Uploaded to `personal_bilder` container, one per person
- **Documents**: Uploaded to `personal_filer` container, multiple per person
- **Blob Naming**: `{personId}_{filename}` pattern
- **Access**: SAS tokens generated with 24-hour expiration for secure temporary access

**Security**:
- ✓ SAS tokens used (time-limited access)
- ✓ Read-only permissions on generated URLs
- ⚠️ Storage account key stored in configuration (should use Managed Identity in Azure)

**2. Email Service (SMTP via MailKit)**

**Configuration** (`/appsettings.json`):

```json
{
  "Email": {
    "Server": "smtp.gmail.com",
    "SenderName": "Kvarteret Internbevis",
    "SenderEmail": "noreply@kvarteret.no",
    "Account": "noreply@kvarteret.no",
    "Password": "PASSWORD"  // ← Placeholder, should use User Secrets
  }
}
```

**Usage**:
- Password reset emails (`/Controllers/Identity/AccountController.cs`)
- Email verification (currently commented out)
- Administrative notifications (potential future use)

**Security Issues**:
- ⚠️ Gmail SMTP requires app password (not visible in checked-in config)
- ⚠️ No retry logic for failed emails
- ⚠️ No email queue/background processing (blocks request thread)

**External Service Patterns**:

**Strengths**:
- Interface-based design enables testing with mocks
- Dependency injection throughout
- Configuration-driven (no hardcoded endpoints)
- Proper error logging

**Weaknesses**:
- No retry policies for transient failures
- No circuit breaker pattern
- Synchronous operations (email sending blocks request)
- No health checks for external dependencies

#### 1.6.12 Configuration Management Architecture

**Configuration Hierarchy**:

```
┌─────────────────────────────────────────────────────────────┐
│  1. appsettings.json (Base Configuration - checked in)      │
│     ├─ Default connection strings (localhost)               │
│     ├─ Placeholder passwords/keys                           │
│     ├─ Default logging levels                               │
│     └─ Feature flags                                        │
└────────────────────┬────────────────────────────────────────┘
                     │ Overridden by ▼
┌────────────────────▼────────────────────────────────────────┐
│  2. appsettings.Development.json (Dev overrides)            │
│     ├─ Development-specific settings                        │
│     ├─ Enhanced logging                                     │
│     └─ Local database connection                            │
└────────────────────┬────────────────────────────────────────┘
                     │ Overridden by ▼
┌────────────────────▼────────────────────────────────────────┐
│  3. User Secrets (Local development - not in source)       │
│     ├─ Real passwords                                       │
│     ├─ Connection strings with credentials                  │
│     └─ API keys                                             │
└────────────────────┬────────────────────────────────────────┘
                     │ Overridden by ▼
┌────────────────────▼────────────────────────────────────────┐
│  4. Environment Variables (Azure deployment)                │
│     ├─ Production connection strings                        │
│     ├─ Azure-managed secrets                                │
│     └─ Feature flags                                        │
└─────────────────────────────────────────────────────────────┘
```

**Configuration Sections** (`/appsettings.json`):

```json
{
  // Email Settings (SMTP)
  "Email": {
    "Server": "smtp.gmail.com",
    "SenderName": "Kvarteret Internbevis",
    "SenderEmail": "noreply@kvarteret.no",
    "Account": "noreply@kvarteret.no",
    "Password": "PASSWORD"  // Placeholder
  },

  // Version Tracking
  "Version": {
    "BuildDate": "1970-01-01T00:00:00.000Z"  // Set during Docker build
  },

  // Database Connections
  "ConnectionStrings": {
    "KvarteretConnection": "server=localhost;port=3306;uid=root;pwd=password;database=personaldatabasen;Allow User Variables=True;Convert Zero Datetime=True;",
    "AzureBlobStorage": "DefaultEndpointsProtocol=https;AccountName=personaldatabasen;AccountKey=ACCOUNT_KEY;EndpointSuffix=core.windows.net"
  },

  // Azure Keys
  "Keys": {
    "AzureBlobStorage": "ACCESS_KEY"  // For SAS token generation
  },

  // Local Testing
  "LocalTest": {
    "skipSSL": true  // Disables HTTPS requirement locally
  },

  // Logging
  "Logging": {
    "IncludeScopes": false,
    "LogLevel": {
      "Default": "Warning"  // Production: Warning, Dev: Debug
    }
  },

  // JWT Token Configuration
  "Tokens": {
    "Key": "FooBarQuuxIsTheStandardTypeOfStringWeUse12345",  // Symmetric signing key
    "Issuer": "https://api.kvarteret.no/api",
    "Audience": "https://intern.kvarteret.no",
    "AccessExpiration": 45,      // Minutes (45 min)
    "RefreshExpiration": 10080   // Minutes (7 days)
  },

  // Feature Flags
  "ReturnExceptions": true  // Return detailed errors (dev only)
}
```

**Configuration Usage Patterns**:

**1. Strongly-Typed Configuration (Options Pattern)**:

```csharp
// Program.cs registration
builder.Services.Configure<SmtpEmailSettings>(
    builder.Configuration.GetSection("Email"));

builder.Services.Configure<Tokens>(
    builder.Configuration.GetSection("Tokens"));

// Service injection
public class EmailSender
{
    private readonly SmtpEmailSettings _emailSettings;

    public EmailSender(IOptions<SmtpEmailSettings> emailSettings)
    {
        _emailSettings = emailSettings.Value;
    }
}
```

**2. Direct Configuration Access**:

```csharp
// In Program.cs
var connString = builder.Configuration.GetConnectionString("KvarteretConnection");
var skipSsl = builder.Configuration.GetValue<bool>("LocalTest:skipSSL");
```

**Configuration Security Analysis**:

**Good Practices**:
- ✓ Placeholder values in checked-in appsettings.json
- ✓ User Secrets ID configured in .csproj
- ✓ Environment variables override for production
- ✓ Options pattern for strongly-typed config

**Security Issues**:
- 🔴 Weak JWT signing key visible in source ("FooBarQuuxIsTheStandardTypeOfStringWeUse12345")
- 🔴 Connection strings with passwords in appsettings.json (even if placeholders)
- ⚠️ No configuration validation on startup
- ⚠️ No Azure Key Vault integration for production secrets

**Environment-Specific Configuration**:

**Development**:
- `skipSSL: true` - HTTPS not required
- `ReturnExceptions: true` - Detailed error messages
- `LogLevel: Debug` - Verbose logging
- Local MySQL database

**Production** (via environment variables):
- `skipSSL: false` - HTTPS required
- `ReturnExceptions: false` - Generic error messages
- `LogLevel: Warning` - Minimal logging
- Azure MySQL/MariaDB database

#### 1.6.13 API Design and Contract Analysis

**API Design Principles**:

**Routing Strategy**:
- **Action-Based Routing**: `api/[controller]/[action]`
- **NOT RESTful**: Uses action names in URLs instead of HTTP verbs
- Example endpoints:
  - `POST /api/Personal/Add`
  - `GET /api/Personal/Get/123`
  - `PUT /api/Personal/Update`
  - `DELETE /api/Personal/Remove/123`

**RESTful Alternative** (not implemented):
```
POST   /api/Personal       (Create)
GET    /api/Personal/123   (Read)
PUT    /api/Personal/123   (Update)
DELETE /api/Personal/123   (Delete)
```

**Authorization Patterns**:

```csharp
[Authorize(Roles = AuthConstants.AllRoles)]  // Any authenticated user
[Authorize(Roles = AuthConstants.Admin)]     // Admin only
[Authorize(Roles = AuthConstants.AdminOrGruppeadmin)]  // Admin or group admin
```

**API Contract Patterns**:

**Request DTOs**:
```csharp
// /Application/DTOs/Personal/CreatePersonalRequest.cs
public class CreatePersonalRequest
{
    [Required]
    [StringLength(100)]
    public string FirstName { get; set; }

    [Required]
    [StringLength(100)]
    public string LastName { get; set; }

    [Required]
    [EmailAddress]
    public string Email { get; set; }

    [Phone]
    public string? Phone { get; set; }

    public DateTime? BirthDate { get; set; }

    // ... other fields
}
```

**Response DTOs**:
```csharp
// PersonalDetails (full entity for Get by ID)
public class PersonalDetails
{
    public int Id { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public List<HistorieItem> WorkHistory { get; set; }
    public List<EmergencyContact> EmergencyContacts { get; set; }
    // ... full details
}

// PersonalSummary (list view)
public class PersonalSummary
{
    public int Id { get; set; }
    public string FullName { get; set; }
    public string Email { get; set; }
    public int TotalPingvinpoeng { get; set; }
    // ... minimal fields for lists
}
```

**API Response Patterns**:

**Success Responses**:
```csharp
return Ok(result);                  // 200 + data
return Ok(id);                      // 200 + created ID
return NoContent();                 // 204 (successful delete)
```

**Error Responses** (via global exception handler):
```csharp
NotFoundException → 404
DuplicateException → 409 Conflict
BusinessRuleException → 400 Bad Request
ValidationException → 400 Bad Request
Other exceptions → 500 Internal Server Error
```

**Error Response Format**:
```json
{
  "error": "Detailed error message"
}
```

**API Documentation**:

**Swagger/OpenAPI**:
- Enabled in all environments (dev + production)
- XML comments generate operation descriptions
- JWT authentication configured in Swagger UI
- OpenAPI spec auto-generated: `docs/openapi.json`

**Missing API Features**:
- ❌ API versioning (v1, v2)
- ❌ HATEOAS links
- ❌ Pagination metadata (page, total, hasNext)
- ❌ ETags for concurrency control
- ❌ Rate limiting
- ❌ Request correlation IDs

#### 1.6.14 Performance and Scalability Analysis

**Current Performance Characteristics**:

**Stateless Application**:
- ✓ No in-memory session state
- ✓ JWT tokens (no server-side session storage)
- ✓ Can scale horizontally

**Database Connection Pooling**:
- ✓ EF Core uses built-in connection pooling
- ⚠️ No explicit pool configuration (uses defaults)

**Caching Strategy**:
- ❌ **No caching implemented**
- No distributed cache (Redis, etc.)
- No in-memory cache
- No output caching
- Every request hits database

**Query Performance Issues**:

**1. N+1 Query Risk** (partially mitigated):
```csharp
// Good: Batch loading
var pingvinpoeng = await _personalRepo.GetPingvinpoengSums(personIds);

// Risky: Potential N+1 if not careful with includes
var people = await _personalRepo.GetAll();
// If accessing people[i].historie, may trigger N queries
```

**2. No Pagination**:
```csharp
// Returns ALL records
public async Task<List<Personal>> GetAll()
{
    return await _dbSet.ToListAsync();
}
```

**Impact**: With 1000+ people, returns entire dataset

**3. Calculated Aggregates Not Cached**:
```csharp
// Recalculated on every request
public async Task<int> GetPingvinSum(int personId)
{
    return await _context.historie
        .Where(h => h.id_personal == personId)
        .Where(h => h.signert_kontrakt)
        .Where(h => h.verv != null)
        .SumAsync(h => h.verv.pingvinpoeng);
}
```

**Scalability Bottlenecks**:

**1. Synchronous External Service Calls**:
```csharp
// Email sending blocks request thread
await _emailSender.SendEmailAsync(...);  // Waits for SMTP
```

**Solution**: Background job queue (Hangfire, Azure Queue)

**2. File Upload Handling**:
```csharp
// Uploads happen synchronously in request pipeline
await _azureBlobStorage.UploadBlobAsync(containerName, blobName, stream);
```

**Configured Limits**:
- MultipartBodyLengthLimit: 60MB
- BufferBodyLengthLimit: 600MB

**3. No Database Indexes on Query Columns**:
- `personal.epost` - frequently searched
- `historie.semester` - filtered in almost every query
- `personal_kort.kortnummer` - card lookups

**Load Testing Recommendations**:
1. Test `/api/Personal/GetAll` with 1000+ records
2. Test concurrent file uploads
3. Test JWT validation overhead
4. Measure authorization handler database queries

**Scalability Improvements Needed**:

**High Priority**:
1. Implement response caching for static data (Grupper, Kurs, Verv)
2. Add pagination to GetAll endpoints
3. Add database indexes on frequently queried columns
4. Move email sending to background queue

**Medium Priority**:
1. Implement distributed cache (Redis) for JWT validation
2. Add output caching for expensive queries (pingvinpoeng sums)
3. Consider read replicas for reporting queries
4. Implement database connection resiliency

**Low Priority**:
1. CDN for blob storage (images/files)
2. Implement query result caching
3. Consider CQRS for read-heavy operations

#### 1.6.15 Deployment Architecture

**Container Strategy**:

**Dockerfile Analysis** (`/Dockerfile`):

```dockerfile
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build-env
WORKDIR /App
COPY . ./
RUN dotnet restore
RUN dotnet publish -c Release -o out

# Runtime stage (multi-stage build)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS production
WORKDIR /App

ARG APP_BUILD_DATE=unknown
ENV Version__BuildDate=$APP_BUILD_DATE
ENV ASPNETCORE_HTTP_PORTS=80

COPY --from=build-env /App/out .
ENTRYPOINT ["dotnet", "KvarteretBackend.dll"]
EXPOSE 80
```

**Docker Characteristics**:
- ✓ Multi-stage build (smaller final image)
- ✓ Alpine Linux base (minimal attack surface)
- ✓ .NET 10.0 SDK and runtime
- ✓ Build date injected via build arg
- ✓ Runs on port 80 (HTTP)
- ⚠️ No HTTPS configuration in container
- ⚠️ Runs as root (no USER directive)

**Image Size Optimization**:
- Multi-stage build discards build tools
- Alpine base (~10MB) vs Debian base (~50MB)
- Final image: ~85MB (aspnet) + app (~5MB) = ~90MB

**Deployment Environments**:

**1. Local Development**:
```
Docker Compose (inferred)
├─ MySQL 8.0 container
└─ Backend container
```

**2. Azure App Service** (production):
- URL: `https://app-personal-frontend-bvdxdrfmabhhbchs.westeurope-01.azurewebsites.net/`
- Region: West Europe
- Configuration via environment variables
- Managed SSL/TLS certificates

**Infrastructure Components**:

```
┌──────────────────────────────────────────────────────────────┐
│                    Azure Front Door / CDN                     │
│                  (SSL Termination, WAF)                       │
└────────────────────────┬─────────────────────────────────────┘
                         │ HTTPS
                         │
┌────────────────────────▼─────────────────────────────────────┐
│                  Azure App Service                            │
│               (Linux, .NET 10.0 Runtime)                      │
│  - Auto-scaling: Manual/Schedule                             │
│  - Health checks: /health (if implemented)                   │
│  - Deployment slots: Production, Staging                     │
└────────┬───────────────────────────────────┬─────────────────┘
         │                                   │
         │ Connection String                 │ Connection String
         │                                   │
┌────────▼────────────────┐      ┌───────────▼─────────────────┐
│  Azure Database for     │      │  Azure Blob Storage         │
│  MySQL/MariaDB          │      │  - personal_bilder          │
│  - Flexible Server      │      │  - personal_filer           │
│  - Backup: Daily        │      │  - Geo-redundant            │
│  - Tier: Basic/General  │      │  - Hot tier                 │
└─────────────────────────┘      └─────────────────────────────┘
```

**Deployment Security**:

**Good Practices**:
- ✓ SSL/TLS termination at load balancer
- ✓ Secrets via environment variables
- ✓ Azure-managed identities (if configured)

**Security Concerns**:
- ⚠️ Container runs as root
- ⚠️ No network policies defined
- ⚠️ No secrets management (Azure Key Vault) integration visible
- ⚠️ CORS allows production URLs (good) but also `localhost` (should be env-specific)

**CI/CD Pipeline** (inferred, not visible in code):
- Build Docker image
- Push to Azure Container Registry
- Deploy to App Service
- Run health checks
- Blue-green deployment via slots

**Monitoring and Observability**:

**Logging**:
- Serilog configured (Console + File sinks)
- Structured logging with context (user, path, method)
- Log levels: Warning (prod), Debug (dev)

**Missing Observability**:
- ❌ Application Insights / Azure Monitor integration
- ❌ Distributed tracing (OpenTelemetry)
- ❌ Custom metrics (request duration, cache hits)
- ❌ Health check endpoints
- ❌ Readiness/liveness probes

**Deployment Improvements Needed**:

**High Priority**:
1. Add non-root user to Dockerfile
2. Implement `/health` endpoint for load balancer
3. Add Application Insights for monitoring
4. Configure Azure Key Vault for secrets

**Medium Priority**:
1. Implement readiness probe (database connectivity check)
2. Add blue-green deployment strategy
3. Configure auto-scaling rules
4. Set up staging slot for zero-downtime deployments

**Low Priority**:
1. Add distributed tracing
2. Implement custom metrics
3. Set up alerting rules
4. Configure CDN for static assets

---

## 2. Code Quality Findings

### 2.1 Positive Patterns

**Dependency Injection** (`/Program.cs:108-133`):
- Proper lifetime scopes (Transient for stateless, Scoped for per-request)
- Constructor injection throughout
- Configuration options pattern

**Custom Exceptions** (`/Application/Exceptions/`):
- Domain-specific exception types
- Global exception handler in middleware
- Consistent error response format

**DTO Pattern** (`/Application/DTOs/`):
- Emerging in newer code
- Separates API contracts from database models
- Data annotations for validation

### 2.2 Code Smells and Anti-Patterns

#### 🔴 CRITICAL: Async/Sync Inconsistency

**Issue**: Mixed async and synchronous code throughout

**Examples:**
- `KursService` is entirely synchronous (`/Application/Services/Kurs/KursService.cs`)
- `KursRepository.SaveChanges()` is synchronous while others are async
- `HasGroupAuthorityHandler.cs:34` uses synchronous `Find()` in async authorization pipeline
- `Program.cs:271` uses `.Wait()` on async initialization

**Impact**: Performance degradation, potential deadlocks in ASP.NET Core pipeline

#### 🔴 CRITICAL: DateTime.Now vs DateTime.UtcNow

**Issue**: 15 instances of `DateTime.Now` creating timezone bugs

**Examples:**
- `/Models/DatabaseModels/KvarteretModel.cs:15` - `this.opprettet = DateTime.Now;`
- `/Models/DatabaseModels/Grupper.cs:64` - UPDATE incorrectly modifies creation timestamp

**Correct Usage**:
- `/Application/Services/Personal/PersonalService.cs:75` - `opprettet = DateTime.UtcNow`

**Impact**: Data corruption across timezones, incorrect timestamps in database

#### 🟡 HIGH: SaveChanges() == 0 Anti-Pattern

**Issue**: Checking if SaveChanges returns 0 and throwing exception

**Example** (`/Application/Services/Grupper/GrupperService.cs:57-61`):
```csharp
var result = await _grupperRepository.SaveChanges();
if (result == 0) {
    throw new BusinessRuleException("Failed to add gruppe");
}
```

**Problem**: Zero affected rows doesn't mean failure - it means no changes detected by EF Core

**Locations**: Found in GrupperService (6×), KursService (3×), VervService (3×), PaarorendeService (3×)

#### 🟡 HIGH: JSON Serialization for Object Mapping

**Issue**: ToEntity() uses inefficient JSON serialization for mapping

**Example** (`/Models/GenericModels/AddModel.cs:7-11`):
```csharp
public T ToEntity() {
    var modelString = JsonConvert.SerializeObject(this);
    return JsonConvert.DeserializeObject<T>(modelString);
}
```

**Problem**: Extremely inefficient, loses type safety, error-prone

**Recommendation**: Use AutoMapper or explicit mapping methods

#### 🟡 MEDIUM: Console.WriteLine in Production

**Issue**: Console.WriteLine used instead of ILogger

**Locations**: 7 instances including:
- `/Application/Services/Identity/UserService.cs:143`
- `/ExternalServices/Azure/AzureBlobStorageService.cs:78`

**Impact**: No structured logging, cannot control log levels

#### 🟡 MEDIUM: Magic Numbers

**Examples** (`/Program.cs:180-181`):
```csharp
options.MultipartBodyLengthLimit = 60000000;   // 60MB? No constant/comment
options.BufferBodyLengthLimit = 600000000;      // 600MB?
```

**Recommendation**: Extract to named constants with units

### 2.3 Code Duplication

**CRUD Controller Pattern Duplicated** across:
- `/Controllers/Kurs/KursController.cs:30-92`
- `/Controllers/Verv/VervController.cs:31-89`
- `/Controllers/Grupper/GrupperController.cs:31-94`

**Recommendation**: Create generic CRUD base controller

**Error Messages**: Duplicated strings instead of using base controller constants

### 2.4 Naming Conventions

#### 🔴 Major Inconsistency: Norwegian vs English

**Database Models** (`/Models/DatabaseModels/Personal.cs:12-21`):
- Norwegian: `fornavn`, `etternavn`, `epost`, `kjonn`, `fodselsdato`, `gateadresse`, `postnummerid`, `telefon`

**DTOs** (`/Application/DTOs/Personal/CreatePersonalRequest.cs:11-33`):
- English: `FirstName`, `LastName`, `Email`, `Gender`, `Phone`, `BirthDate`, `StreetAddress`, `PostalCode`

**Impact**: Requires constant mental translation, mapping complexity, reduced code readability

**Other Conventions** (Correct):
- Interfaces: `IPersonalService`, `IUserService` (I prefix ✓)
- Private fields: `_personalService` (underscore prefix ✓)
- Constants: PascalCase ✓

---

## 3. Security Issues

### 🔴 CRITICAL Security Vulnerabilities

#### 1. Weak Password Requirements

**Location**: `/Program.cs:43-48`

```csharp
config.Password.RequiredLength = 6;              // TOO SHORT!
config.Password.RequireLowercase = false;
config.Password.RequireNonAlphanumeric = false;
config.Password.RequireUppercase = false;
```

**Risk**: HIGH - Enables weak passwords vulnerable to brute force

**Recommendation**:
```csharp
config.Password.RequiredLength = 12;
config.Password.RequireLowercase = true;
config.Password.RequireNonAlphanumeric = true;
config.Password.RequireUppercase = true;
config.Password.RequireDigit = true;
```

#### 2. RequireHttpsMetadata Disabled

**Location**: `/Program.cs:59`

```csharp
options.RequireHttpsMetadata = false;
```

**Risk**: HIGH - Allows JWT metadata to be retrieved over HTTP in production

**Recommendation**: Only disable in Development environment:
```csharp
options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
```

#### 3. Hardcoded Production URLs

**Location**: `/Controllers/Identity/AccountController.cs:238`

```csharp
https://personal.kvarteret.no/#/reset-passord?username={user.UserName}&kode={code}
```

**Risk**: MEDIUM - URL not configurable for different environments

**Recommendation**: Move to configuration file

#### 4. CORS Trailing Slash Issue

**Location**: `/Program.cs:85`

```csharp
.WithOrigins("http://localhost:4200",
             "http://127.0.0.1:4200",
             "https://app-personal-frontend-bvdxdrfmabhhbchs.westeurope-01.azurewebsites.net/",  // ← Has trailing slash
             "https://personal.kvarteret.no/")  // ← Has trailing slash
```

**Risk**: MEDIUM - Trailing slashes may cause CORS rejection

**Recommendation**: Remove trailing slashes from origins

#### 5. Email Confirmation Disabled

**Location**: `/Controllers/Identity/AccountController.cs:111-118`

Email verification is commented out, allowing unverified email addresses.

**Risk**: MEDIUM - Email takeover possible

#### 6. Authorization Handler Direct DbContext Access

**Location**: `/Authorization/HasGroupAuthorityHandler.cs:34`

```csharp
var isAdminOfGroup = _context.grupper_admin_kobling.Find(requirement.userId, requirement.gruppeId) != null;
```

**Issues**:
- Synchronous `Find()` in async pipeline
- Direct DbContext access violates repository pattern
- No error handling if database unavailable

**Recommendation**: Use repository with async methods and error handling

### 🟢 Good Security Practices

1. **JWT Implementation**: Proper token validation, issuer/audience validation, lifetime validation
2. **Input Validation**: Data annotations on DTOs with ValidateModel filter
3. **SQL Injection**: Protected by EF Core parameterization
4. **Role-Based Authorization**: Three-tier hierarchy (Admin > Gruppeadmin > Frivillig)
5. **Custom Authorization**: Group-level permissions implemented

---

## 4. Testing Strategy

### 4.1 Current State

**Statistics**:
- Total C# files: 118
- Test files: 11 (9% of codebase)
- Test methods: 30

**Test Framework**: MSTest with Moq for mocking

**Test Coverage**:
- ✓ Controllers: 9 test classes
- ✓ Utils: 1 test class (SemesterUtils)
- ✓ External Services: 1 test class (EmailSender)
- ✗ Services: NO TESTS
- ✗ Repositories: NO TESTS
- ✗ Authorization: NO TESTS
- ✗ Database Configuration: NO TESTS

### 4.2 Test Quality

**Sophisticated Test Infrastructure**:
- Test Factory Pattern (`/Controllers/TestSupport/ControllerTestFactory.cs`)
- Auto-creates controllers with DI
- Uses EF Core InMemory database
- Dynamic proxy pattern for interface stubs

**Test Quality Issues**:
1. **Shallow Testing**: Only happy paths, minimal edge cases
2. **Stub-Based**: Hardcoded return values instead of testing actual logic
3. **No Service/Repository Tests**: Critical business logic untested
4. **Limited Error Scenarios**: Minimal exception handling tests
5. **One Ignored Test**: EmailSender requires valid email account

**Good Pattern Example** (`/Utils/SemesterUtils.Tests.cs`):
```csharp
[DataRow(20251, 2025, 01, 01)]
[DataRow(20251, 2025, 06, 30)]
public void GetCurrentSemester_Ok(int expectedSemester, int year, int month, int day)
```

Data-driven tests effectively cover multiple scenarios.

### 4.3 Testing Gaps

**CRITICAL GAPS**:
1. No service layer tests (where business logic lives)
2. No repository tests (query correctness, N+1 issues)
3. No integration tests (end-to-end database operations)
4. No authorization policy tests
5. No email/blob storage integration tests

**Recommendation**: Prioritize service layer tests as they contain most business logic

---

## 5. Data Access Patterns

### 5.1 Architecture

**Pattern**: Repository Pattern with EF Core

**Base Repository** (`/Data/Repositories/RepositoryBase.cs`):
- Provides: GetById, GetAll, Add, Update, Delete, Exists, SaveChanges
- Generic implementation for code reuse
- 11 domain-specific repositories extend base

**DbContext**: `KvarteretDbContext` extends `IdentityDbContext<ApplicationUser, ApplicationRole, int>`
- 13 DbSets configured
- MySQL database (Pomelo provider)
- Code-first migrations

### 5.2 Positive Patterns

#### 1. AsNoTracking for Read-Only Queries

Found in 5 repositories - prevents change tracking overhead:

```csharp
// /Data/Repositories/Grupper/GrupperRepository.cs
public Task<bool> NameExists(string name, int? excludeId = null)
{
    return _context.grupper.AsNoTracking()
        .AnyAsync(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
}
```

#### 2. Batch Loading to Prevent N+1

**Example** (`/Data/Repositories/Personal/PersonalRepository.cs:154-172`):
```csharp
public async Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds)
{
    var pointsByPerson = await _context.historie
        .Where(h => personIds.Contains(h.id_personal))
        .Where(h => h.signert_kontrakt)
        .Where(h => h.verv != null)
        .GroupBy(h => h.id_personal)
        .Select(group => new {
            PersonId = group.Key,
            TotalPoints = group.Sum(h => h.verv.pingvinpoeng)
        })
        .ToDictionaryAsync(x => x.PersonId, x => x.TotalPoints);

    return pointsByPerson;
}
```

Efficiently aggregates data in single query instead of N queries.

#### 3. Selective Include Pattern

**Example** (`/Data/Repositories/Personal/PersonalRepository.cs`):

```csharp
public enum PersonalIncludes
{
    None = 0,
    Historie = 1,
    HistorieWithGrupper = 2,
    HistorieWithVerv = 4,
    HistorieKurs = 8,
    Paarorende = 16,
    Files = 32,
    Photo = 64,
    All = Historie | HistorieWithGrupper | HistorieWithVerv | HistorieKurs | Paarorende | Files | Photo
}
```

Flag-based includes load only necessary relationships, reducing over-fetching.

### 5.3 Performance Issues

#### 🟡 HIGH: Multiple Include Chains

**Issue** (`/Data/Repositories/Personal/PersonalRepository.cs:224-236`):
```csharp
query = query.Include(p => p.historie);
query = query.Include(p => p.historie).ThenInclude(h => h.gruppe);
query = query.Include(p => p.historie).ThenInclude(h => h.verv);
```

**Problem**: Generates separate queries instead of single optimized query

**Recommendation**: Chain includes:
```csharp
query = query.Include(p => p.historie)
    .ThenInclude(h => h.gruppe)
    .ThenInclude(h => h.verv);
```

#### 🟡 MEDIUM: No Pagination

**Issue**: `GetAll()` methods return entire tables without pagination

**Impact**: Could cause memory issues and slow responses with large datasets

**Recommendation**: Implement pagination:
```csharp
public async Task<PagedResult<T>> GetAllPaged(int page, int pageSize)
{
    var total = await _dbSet.CountAsync();
    var items = await _dbSet
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync();

    return new PagedResult<T>(items, total, page, pageSize);
}
```

#### 🟡 MEDIUM: Missing Database Indexes

**Issue**: No explicit index configuration in migrations or model configuration

**Impact**: Slow queries on frequently filtered columns

**Recommendation**: Add indexes for:
- `personal.epost` (email lookups)
- `historie.semester` (semester filtering)
- `personal_kort.kortnummer` (card number lookups)
- `grupper_admin_kobling` composite key (authorization checks)

#### 🟡 LOW: Cartesian Explosion Risk

**Issue**: Using `PersonalIncludes.All` with multiple ThenInclude chains can cause cartesian explosion

**Impact**: Exponentially increasing result set size

**Recommendation**: Use split queries:
```csharp
query = query.AsSplitQuery();
```

### 5.4 Database Schema

**Schema Characteristics**:
- Norwegian naming (grupper, paarorende, kjonn, etc.)
- Snake_case for tables/columns
- Auto-incrementing integer IDs
- Composite keys for junction tables

**Key Entities**:
- `personal` - Personnel records with history tracking
- `historie` - Work history (junction: person-group-role per semester)
- `grupper` - Groups with discount levels
- `verv` - Roles/positions with pingvinpoeng (points)
- `kurs` - Courses
- `paarorende` - Emergency contacts
- `personal_kort` - Access cards
- `grupper_admin_kobling` - Group admin permissions (composite key)
- `grupper_kurs_kobling` - Group-course associations (composite key)

**Relationships**:
- Personal → Many Historie (one-to-many)
- Historie → One Gruppe (many-to-one)
- Historie → One Verv (many-to-one, nullable)
- Grupper ↔ Kurs (many-to-many via junction)
- Grupper ↔ ApplicationUser (many-to-many for admins via junction)

### 5.5 Migration Strategy

**Location**: `/Migrations/`
- Identity migrations (ASP.NET Identity tables)
- KvarteretDb migrations (main schema)

**Approach**: Code-first with EF Core migrations

**Seeding**: `/Data/DbInitializer.cs`
- Seeds roles (Admin, Gruppeadmin, Frivillig)
- Seeds default admin user
- Development dummy data (only in dev environment)

---

## 6. Documentation Quality

### Good Documentation

**XML Comments on Controllers** (for Swagger):
```csharp
// /Controllers/Personal/PersonalController.cs:19-20
/// <summary>
/// Db.Personal endpoints for CRUD, history, and kort operations.
/// </summary>
```

**Business Rule Documentation**:
```csharp
// /Application/Services/Personal/PersonalService.cs:49-55
/// <summary>
/// Creates a new person in the database.
///
/// Business rules enforced:
/// - Email must be unique
/// - All required fields must be provided
/// </summary>
```

### Documentation Gaps

**No Documentation**:
- Repository implementations (3/10 documentation score)
- Database model properties (4/10 documentation score)
- Complex LINQ queries
- Magic numbers (60000000, 600000000, etc.)

**Commented-Out Code** (should be deleted):
- `/Controllers/Identity/AccountController.cs:113-118` - Email verification
- `/Controllers/Identity/AccountController.cs:164-169` - 2FA code

**Overall Documentation Score**:
- Controllers: 8/10
- Services: 7/10
- Repositories: 3/10
- Models: 4/10

---

## 7. Prioritized Recommendations

### 🔴 CRITICAL (Security - Address Immediately)

1. **Strengthen Password Requirements** (`/Program.cs:43-48`)
   - Increase length to 12+ characters
   - Require lowercase, uppercase, digit, non-alphanumeric

2. **Fix HTTPS Metadata Requirement** (`/Program.cs:59`)
   - Only disable in Development: `options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();`

3. **Move Hardcoded URLs to Configuration** (`/Controllers/Identity/AccountController.cs:238`)
   - Extract password reset URL to appsettings.json

4. **Fix CORS Configuration** (`/Program.cs:85`)
   - Remove trailing slashes from origins

5. **Fix Authorization Handler** (`/Authorization/HasGroupAuthorityHandler.cs:34`)
   - Use async repository methods
   - Add error handling
   - Remove direct DbContext access

### 🟡 HIGH (Code Quality - Next Sprint)

1. **Standardize Async/Await Usage**
   - Convert all synchronous repository/service methods to async
   - Remove `.Wait()` from Program.cs
   - Fix authorization handler sync operations

2. **Replace DateTime.Now with DateTime.UtcNow**
   - Search and replace all 15 instances
   - Fix Grupper UPDATE incorrectly modifying `opprettet` timestamp

3. **Remove SaveChanges() == 0 Anti-Pattern**
   - Replace with proper exception handling
   - Check for actual EF Core exceptions instead

4. **Replace Console.WriteLine with ILogger**
   - Found in 7 locations
   - Enables structured logging and log level filtering

5. **Implement Service Layer Tests**
   - Priority: PersonalService, GrupperService, HistorieService
   - Test business logic and validation rules
   - Use InMemory database for integration tests

### 🟢 MEDIUM (Maintainability - Future Iterations)

1. **Replace JSON Serialization Mapping**
   - Install AutoMapper
   - Replace `ToEntity()` JSON serialization with proper mapping

2. **Create Generic CRUD Base Controller**
   - Eliminate duplication across Kurs, Verv, Grupper controllers

3. **Add Database Indexes**
   - personal.epost
   - historie.semester
   - personal_kort.kortnummer

4. **Extract Magic Numbers to Constants**
   - Document units (MB, minutes, etc.)

5. **Enable Nullable Reference Types Project-Wide**
   - Currently only 20 files use `#nullable enable`

6. **Standardize Naming Convention**
   - Decision: Keep Norwegian database, English application OR fully migrate to English
   - Document mapping strategy

### 🔵 LOW (Nice to Have - Backlog)

1. **Implement Pagination for GetAll Queries**
   - Add PagedResult<T> wrapper
   - Implement Skip/Take with total count

2. **Add Repository/Complex Query Documentation**
   - XML comments on repository methods
   - Document LINQ query intent

3. **Implement RESTful Routing**
   - Replace action-based routing with HTTP verb routing
   - More RESTful API design

4. **Remove Commented-Out Code**
   - AccountController email verification code
   - Other commented blocks

5. **Add Integration Tests**
   - End-to-end database operations
   - External service integration tests

6. **Implement Unit of Work Pattern**
   - Centralize transaction management
   - Remove SaveChanges from repositories

---

## 8. Metrics Summary

| Metric | Value | Status |
|--------|-------|--------|
| **Total Files** | 118 C# files | ✓ |
| **Lines of Code** | ~7,550 production | ✓ |
| **Test Coverage** | 9% (11 test files) | ⚠️ LOW |
| **Service Tests** | 0 | 🔴 CRITICAL GAP |
| **Repository Tests** | 0 | 🔴 CRITICAL GAP |
| **Security Issues** | 6 critical/high | 🔴 NEEDS FIX |
| **Code Smells** | 8 high/medium | 🟡 ADDRESS SOON |
| **Async Consistency** | Mixed sync/async | 🔴 PERFORMANCE RISK |
| **Documentation** | 6/10 average | 🟡 COULD IMPROVE |
| **Architecture** | 8/10 | ✓ GOOD |

---

## 9. Conclusion

The Kvarteret Backend demonstrates solid architectural foundations with clear layering, domain organization, and modern .NET practices. The codebase shows evidence of recent refactoring toward better organization (domain-grouped services, introduction of DTOs).

**However**, before production deployment, the following must be addressed:

1. **Security hardening** (password requirements, HTTPS metadata, authorization handler)
2. **Async/await standardization** (performance and stability)
3. **DateTime.UtcNow migration** (data integrity across timezones)
4. **Test coverage expansion** (especially service layer where business logic resides)

The codebase is well-positioned for these improvements given its clean architecture and separation of concerns. Estimated effort for critical fixes: 2-3 days of focused development work.

**Next Steps**:
1. Create GitHub issues from Critical and High priority recommendations
2. Implement security fixes immediately
3. Add service layer tests in parallel with async standardization
4. Schedule architecture review meeting to discuss Norwegian vs English naming decision

---

*This review was conducted through automated code analysis and may require validation of findings through manual code review and developer consultation.*
