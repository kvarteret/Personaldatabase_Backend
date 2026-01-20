# Refactoring Plan: Domain-Driven Design with Low Abstraction Overhead

> **Goal:** Restructure the codebase to follow domain-driven design principles while keeping code simple, readable, and easy to maintain for human brains.
>
> **Philosophy:** Code that uses meaningful names and clear structure instead of clever abstractions. Each module should have a simple interface but handle complexity internally (deep modules over shallow ones).

---

## Current Problems (Cognitive Load Analysis)

### 1. **Too Many Mental Jumps**
```csharp
// Current: Controller -> DbSet -> SaveChanges()
// Mental model: Where is business logic? Where is validation? Where are transactions?
```

**Cognitive Load:** 🔴 HIGH
- Developer must hold 4+ concepts: Controller, DbSet, DbContext, Entity, Validation
- Business rules scattered across controllers
- No clear "home" for domain logic

### 2. **N+1 Queries Hidden in Loops**
```csharp
foreach (var historie in allHistorie)
{
    var gruppe = _context.grupper.Find(historie.id_gruppe);  // 😱 Database call per iteration!
}
```

**Cognitive Load:** 🔴 HIGH
- Not obvious this is a performance problem
- Requires detailed EF Core knowledge to spot

### 3. **50+ Line Delete Methods**
```csharp
// Manual cascade delete: 50+ lines
var historieKurs = await _context.historie_kurs.Where(x => x.id_personal == id).ToListAsync();
if (historieKurs.Any()) { _context.historie_kurs.RemoveRange(historieKurs); }
// ... 5 more similar blocks
```

**Cognitive Load:** 🔴 HIGH
- Must remember all relationships
- Easy to forget one
- Verbose and error-prone

---

## Target Architecture: "Practical DDD"

We'll use **domain-driven design concepts** but avoid over-engineering:

```
┌─────────────────────────────────────────────────────────────────┐
│                         Presentation Layer                       │
│  Controllers - Thin, handle HTTP concerns only                  │
│  - Validate input format                                        │
│  - Call domain services                                         │
│  - Return HTTP responses                                        │
└────────────────┬────────────────────────────────────────────────┘
                 │
┌────────────────▼────────────────────────────────────────────────┐
│                      Application Services                        │
│  Coordinate domain operations, handle transactions              │
│  - PersonalService                                              │
│  - GrupperService                                               │
│  - HistorieService                                              │
│                                                                  │
│  WHY: One place for "how to do X" with Personnel                │
│  DEEP MODULE: Simple interface, handles complexity internally   │
└────────────────┬────────────────────────────────────────────────┘
                 │
┌────────────────▼────────────────────────────────────────────────┐
│                         Domain Layer                             │
│  Repositories (data access) + Domain Models (entities)          │
│  - PersonalRepository                                           │
│  - GrupperRepository                                            │
│  - HistorieRepository                                           │
│                                                                  │
│  WHY: Isolate database concerns, make testing easy              │
│  DEEP MODULE: Simple CRUD interface, optimizes queries inside   │
└────────────────┬────────────────────────────────────────────────┘
                 │
┌────────────────▼────────────────────────────────────────────────┐
│                      Infrastructure Layer                        │
│  DbContext, Email, Blob Storage, External Services              │
└──────────────────────────────────────────────────────────────────┘
```

### Key Principles

**1. DEEP MODULES OVER SHALLOW**
```csharp
// ❌ SHALLOW: Complex interface, simple implementation
interface IPersonalRepository {
    Task<Personal> GetById(int id);
    Task<Personal> GetByIdWithHistorie(int id);
    Task<Personal> GetByIdWithHistorieAndGrupper(int id);
    Task<Personal> GetByIdWithHistorieAndGrupperAndVerv(int id);
    // Mental overload: Which method do I need?
}

// ✅ DEEP: Simple interface, smart implementation
interface IPersonalRepository {
    Task<Personal?> GetById(int id, PersonalIncludes? includes = null);
    // Implementation handles complexity
}

// Usage is clear:
var person = await _repo.GetById(123); // Just the person
var personWithHistory = await _repo.GetById(123, PersonalIncludes.Historie);
```

**2. MEANINGFUL NAMES OVER COMMENTS**
```csharp
// ❌ BAD: Need comments to explain
var result = _context.personal
    .Where(p => ids.Contains(p.id)) // Filter by IDs
    .Where(p => p.fodselsdato < cutoff) // Born before cutoff
    .ToList();

// ✅ GOOD: Code explains itself
var peopleMatchingSearch = _context.personal.Where(p => ids.Contains(p.id));
var peopleBornBeforeCutoff = peopleMatchingSearch.Where(p => p.fodselsdato < cutoff);
var searchResults = peopleBornBeforeCutoff.ToList();

// Even better with a repository method:
var searchResults = await _repo.SearchByBirthDate(personIds, bornBefore: cutoff);
```

**3. EARLY RETURNS OVER NESTED IFS**
```csharp
// ❌ BAD: Nested ifs = cognitive overload
public async Task<IActionResult> Add(PersonalAddModel model)
{
    if (ModelState.IsValid)
    {
        var entity = model.ToEntity();
        if (!_dbSet.Any(x => x.epost == entity.epost))
        {
            _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result > 0)
            {
                return Ok(entity.id);
            }
            else
            {
                return BadRequest("Failed to save");
            }
        }
        else
        {
            return Conflict("Email exists");
        }
    }
    else
    {
        return BadRequest(ModelState);
    }
}

// ✅ GOOD: Early returns = focus on happy path
public async Task<IActionResult> Add(PersonalAddModel model)
{
    // Guard clauses - fail fast, free working memory
    if (!ModelState.IsValid)
        return BadRequest(ModelState);

    var emailAlreadyExists = await _personalService.EmailExists(model.Epost);
    if (emailAlreadyExists)
        return Conflict("Email exists");

    // Happy path - only 1 thing in working memory now
    var personId = await _personalService.CreatePerson(model);
    return Ok(personId);
}
```

---

## Refactoring Strategy: Incremental & Safe

### Phase 1: Create Repository Layer (Week 1)
**Goal:** Isolate data access, fix N+1 queries
**Risk:** 🟡 MEDIUM - New code, existing code untouched

**What we'll build:**
```
Data/
  Repositories/
    IPersonalRepository.cs       # Interface
    PersonalRepository.cs        # Implementation
    IGrupperRepository.cs
    GrupperRepository.cs
    IHistorieRepository.cs
    HistorieRepository.cs
    RepositoryBase.cs            # Shared code
```

**Benefits for human brains:**
- One place to find "how do I query Personal?"
- N+1 queries fixed inside repositories (invisible to callers)
- Easy to understand: "Repository = database stuff"

### Phase 2: Create Application Services (Week 2)
**Goal:** Extract business logic from controllers
**Risk:** 🟡 MEDIUM - Touching existing controllers

**What we'll build:**
```
Application/
  Services/
    PersonalService.cs           # All Personal business logic
    GrupperService.cs            # All Grupper business logic
    HistorieService.cs           # All Historie business logic
  DTOs/
    Personal/
      CreatePersonalRequest.cs   # Clear names
      UpdatePersonalRequest.cs
      PersonalSummary.cs
```

**Benefits for human brains:**
- "How do I create a person?" → Check PersonalService
- Business rules in one file, not scattered
- Controllers become thin HTTP handlers

### Phase 3: Refactor Controllers (Week 3)
**Goal:** Simplify controllers to ~5 lines per action
**Risk:** 🟢 LOW - Services are tested, just wiring

**Before/After Example:**

```csharp
// BEFORE: 50 lines, 6 database calls, manual cascade delete
[HttpGet("{id:int}")]
public async Task<IActionResult> Remove(int id)
{
    var entity = Get(id);
    if (entity == null) return NotFound();

    var historieKurs = await _context.historie_kurs.Where(x => x.id_personal == id).ToListAsync();
    if (historieKurs.Any()) { _context.historie_kurs.RemoveRange(historieKurs); }

    var historie = await _context.historie.Where(x => x.id_personal == id).ToListAsync();
    if (historie.Any()) { _context.historie.RemoveRange(historie); }

    // ... 4 more similar blocks

    _dbSet.Remove(entity);
    await _context.SaveChangesAsync();
    return Ok();
}

// AFTER: 5 lines, clear intent
[HttpGet("{id:int}")]
public async Task<IActionResult> Remove(int id)
{
    var personExists = await _personalService.Exists(id);
    if (!personExists)
        return NotFound($"Person {id} not found");

    await _personalService.DeletePerson(id); // Service handles cascade, transactions
    return Ok();
}
```

### Phase 4: Optimize Search (Week 4)
**Goal:** Fix search algorithm that loads entire tables
**Risk:** 🟢 LOW - Self-contained feature

---

## Detailed File-by-File Plan

### 1. Create Repository Base Class

**File:** `Data/Repositories/RepositoryBase.cs`

**Why this design:**
- **Deep module:** Simple interface (`GetById`, `GetAll`), handles Include() complexity internally
- **Self-documenting:** Method names explain what they do
- **Human-friendly:** No need to remember EF Core syntax

```csharp
public abstract class RepositoryBase<TEntity> where TEntity : class
{
    protected readonly KvarteretDbContext _context;
    protected readonly DbSet<TEntity> _dbSet;
    protected readonly ILogger _logger;

    protected RepositoryBase(KvarteretDbContext context, ILogger logger)
    {
        _context = context;
        _dbSet = context.Set<TEntity>();
        _logger = logger;
    }

    // Simple interface - complexity hidden inside
    public virtual async Task<TEntity?> GetById(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<List<TEntity>> GetAll()
    {
        return await _dbSet.ToListAsync();
    }

    public virtual async Task<TEntity> Add(TEntity entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public virtual async Task Update(TEntity entity)
    {
        _dbSet.Update(entity);
    }

    public virtual async Task Delete(TEntity entity)
    {
        _dbSet.Remove(entity);
    }

    public virtual async Task<bool> Exists(int id)
    {
        return await _dbSet.FindAsync(id) != null;
    }

    // Expose IQueryable for complex queries (escape hatch)
    protected IQueryable<TEntity> Query() => _dbSet.AsQueryable();

    public virtual async Task<int> SaveChanges()
    {
        return await _context.SaveChangesAsync();
    }
}
```

### 2. Create PersonalRepository

**File:** `Data/Repositories/PersonalRepository.cs`

**Why this design:**
- **Enum for includes:** Self-documenting, no magic strings
- **Fixes N+1 queries:** Include() logic hidden from callers
- **Meaningful method names:** `GetWithHistorySummary` tells you what it does

```csharp
// Explicit enum instead of magic strings
[Flags]
public enum PersonalIncludes
{
    None = 0,
    Historie = 1,
    Grupper = 2,
    Verv = 4,
    HistorieKurs = 8,
    Paarorende = 16,
    Files = 32,
    Photo = 64,
    All = Historie | Grupper | Verv | HistorieKurs | Paarorende | Files | Photo
}

public interface IPersonalRepository
{
    // Clear, simple interface
    Task<Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None);
    Task<List<Personal>> GetAll();
    Task<List<Personal>> GetAllWithBasicInfo();
    Task<bool> EmailExists(string email, int? excludePersonId = null);
    Task<Personal> Create(Personal person);
    Task Update(Personal person);
    Task Delete(int personId); // Cascade handled by DB

    // Domain-specific queries with meaningful names
    Task<List<Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before);
    Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds);
}

public class PersonalRepository : RepositoryBase<Personal>, IPersonalRepository
{
    public PersonalRepository(KvarteretDbContext context, ILogger<PersonalRepository> logger)
        : base(context, logger) { }

    // Override to support eager loading
    public async Task<Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None)
    {
        var query = _dbSet.AsQueryable();

        // Human-readable: "If you want historie, I'll include it"
        var shouldIncludeHistorie = includes.HasFlag(PersonalIncludes.Historie);
        if (shouldIncludeHistorie)
        {
            query = query.Include(p => p.historie);
        }

        var shouldIncludeGrupper = includes.HasFlag(PersonalIncludes.Grupper);
        if (shouldIncludeGrupper)
        {
            query = query.Include(p => p.historie).ThenInclude(h => h.gruppe);
        }

        // ... more includes

        return await query.FirstOrDefaultAsync(p => p.id == id);
    }

    public async Task<bool> EmailExists(string email, int? excludePersonId = null)
    {
        // Self-explanatory: Does this email exist (excluding optional person)?
        return await _dbSet.AnyAsync(p =>
            p.epost == email &&
            (!excludePersonId.HasValue || p.id != excludePersonId));
    }

    public async Task<List<Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before)
    {
        // Clear intent, single responsibility
        var query = _dbSet.AsQueryable();

        var shouldFilterAfterDate = after.HasValue;
        if (shouldFilterAfterDate)
        {
            query = query.Where(p => p.fodselsdato > after);
        }

        var shouldFilterBeforeDate = before.HasValue;
        if (shouldFilterBeforeDate)
        {
            query = query.Where(p => p.fodselsdato < before);
        }

        return await query.ToListAsync();
    }

    public async Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds)
    {
        // Single database query, not N+1
        var pingvinpoengByPerson = await _context.historie
            .Where(h => personIds.Contains(h.id_personal))
            .Where(h => h.signert_kontrakt)
            .GroupBy(h => h.id_personal)
            .Select(g => new { PersonId = g.Key, TotalPoints = g.Sum(h => h.verv.pingvinpoeng) })
            .ToDictionaryAsync(x => x.PersonId, x => x.TotalPoints);

        return pingvinpoengByPerson;
    }
}
```

### 3. Create PersonalService

**File:** `Application/Services/PersonalService.cs`

**Why this design:**
- **One home for business logic:** "Where do I create a person?" → PersonalService
- **Handles transactions:** Caller doesn't need to know about transaction complexity
- **Validates business rules:** Email uniqueness, data integrity

```csharp
public interface IPersonalService
{
    // Business operations with clear names
    Task<int> CreatePerson(CreatePersonalRequest request);
    Task UpdatePerson(int personId, UpdatePersonalRequest request);
    Task DeletePerson(int personId);
    Task<PersonalDetails?> GetPersonDetails(int personId);
    Task<List<PersonalSummary>> SearchPeople(PersonalSearchCriteria criteria);
    Task<bool> EmailExists(string email, int? excludePersonId = null);
}

public class PersonalService : IPersonalService
{
    private readonly IPersonalRepository _personalRepo;
    private readonly IHistorieRepository _historieRepo;
    private readonly ILogger<PersonalService> _logger;

    public PersonalService(
        IPersonalRepository personalRepo,
        IHistorieRepository historieRepo,
        ILogger<PersonalService> logger)
    {
        _personalRepo = personalRepo;
        _historieRepo = historieRepo;
        _logger = logger;
    }

    public async Task<int> CreatePerson(CreatePersonalRequest request)
    {
        // GUARD CLAUSES: Fail fast, free working memory
        var emailAlreadyExists = await _personalRepo.EmailExists(request.Email);
        if (emailAlreadyExists)
        {
            _logger.LogWarning("Attempted to create person with duplicate email: {Email}", request.Email);
            throw new BusinessRuleException($"Email {request.Email} is already registered");
        }

        // HAPPY PATH: Clear, linear flow
        var newPerson = new Personal
        {
            fornavn = request.FirstName,
            etternavn = request.LastName,
            epost = request.Email,
            telefon = request.Phone,
            fodselsdato = request.BirthDate,
            kjonn = request.Gender,
            opprettet = DateTime.UtcNow
        };

        await _personalRepo.Add(newPerson);
        await _personalRepo.SaveChanges();

        _logger.LogInformation("Created person {PersonId}: {Name}",
            newPerson.id,
            $"{newPerson.fornavn} {newPerson.etternavn}");

        return newPerson.id;
    }

    public async Task DeletePerson(int personId)
    {
        // Service handles complexity, caller doesn't need to know details
        var personExists = await _personalRepo.Exists(personId);
        if (!personExists)
        {
            throw new NotFoundException($"Person {personId} not found");
        }

        var person = await _personalRepo.GetById(personId);

        // Repository/DB handles cascade delete via foreign keys
        await _personalRepo.Delete(person!);
        await _personalRepo.SaveChanges();

        _logger.LogInformation("Deleted person {PersonId}", personId);
    }

    public async Task<PersonalDetails?> GetPersonDetails(int personId)
    {
        // Repository handles eager loading complexity
        var person = await _personalRepo.GetById(personId,
            PersonalIncludes.Historie | PersonalIncludes.Grupper | PersonalIncludes.Verv);

        if (person == null)
            return null;

        // Calculate derived data
        var historieIds = person.historie.Select(h => h.id_personal).ToList();
        var pingvinpoengTotals = await _personalRepo.GetPingvinpoengSums(historieIds);
        var totalPoints = pingvinpoengTotals.GetValueOrDefault(personId, 0);

        // Map to DTO with meaningful names
        return new PersonalDetails
        {
            Id = person.id,
            FullName = $"{person.fornavn} {person.etternavn}",
            Email = person.epost,
            Phone = person.telefon,
            BirthDate = person.fodselsdato,
            TotalPingvinpoeng = totalPoints,
            HistoryRecords = person.historie.Select(MapToHistorySummary).ToList()
        };
    }

    private HistorySummary MapToHistorySummary(Historie historie)
    {
        return new HistorySummary
        {
            GroupName = historie.gruppe.navn,
            RoleName = historie.verv?.verv,
            Semester = SemesterUtils.GetSemesterString(historie.semester),
            ContractSigned = historie.signert_kontrakt
        };
    }
}
```

### 4. Refactor Controller

**File:** `Controllers/Database/PersonalController.cs`

**Why this design:**
- **Thin controllers:** Only HTTP concerns (validation, status codes)
- **5-10 lines per action:** Easy to read and understand
- **Early returns:** Focus on happy path

```csharp
[Route("api/[controller]/[action]")]
[ApiController]
public class PersonalController : ControllerBase
{
    private readonly IPersonalService _personalService;
    private readonly ILogger<PersonalController> _logger;

    public PersonalController(
        IPersonalService personalService,
        ILogger<PersonalController> logger)
    {
        _personalService = personalService;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new person in the database
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthConstants.Gruppeadmin)]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Add([FromBody] CreatePersonalRequest request)
    {
        // Validation already done by [ApiController] attribute

        try
        {
            var personId = await _personalService.CreatePerson(request);
            return Ok(personId);
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(ex.Message);
        }
    }

    /// <summary>
    /// Retrieves detailed information about a person
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(PersonalDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id)
    {
        var personDetails = await _personalService.GetPersonDetails(id);

        if (personDetails == null)
            return NotFound($"Person {id} not found");

        return Ok(personDetails);
    }

    /// <summary>
    /// Deletes a person and all related records
    /// </summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = AuthConstants.Gruppeadmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove(int id)
    {
        try
        {
            await _personalService.DeletePerson(id);
            return Ok();
        }
        catch (NotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }

    // 5-7 lines per action - easy to understand!
}
```

---

## Custom Exceptions for Business Rules

**File:** `Application/Exceptions/`

```csharp
// Self-explanatory exception names
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}

public class DuplicateException : Exception
{
    public DuplicateException(string message) : base(message) { }
}
```

---

## Dependency Injection Setup

**File:** `Program.cs` (updated)

```csharp
// Register repositories
builder.Services.AddScoped<IPersonalRepository, PersonalRepository>();
builder.Services.AddScoped<IGrupperRepository, GrupperRepository>();
builder.Services.AddScoped<IHistorieRepository, HistorieRepository>();

// Register application services
builder.Services.AddScoped<IPersonalService, PersonalService>();
builder.Services.AddScoped<IGrupperService, GrupperService>();
builder.Services.AddScoped<IHistorieService, HistorieService>();
```

---

## Migration Path

### Step 1: Add repositories (no breaking changes)
1. Create repository interfaces and implementations
2. Write tests for repositories
3. Keep existing controllers working

### Step 2: Add services (no breaking changes)
1. Create service interfaces and implementations
2. Write tests for services
3. Keep existing controllers working

### Step 3: Refactor one controller at a time
1. Update PersonalController to use PersonalService
2. Test thoroughly
3. Repeat for other controllers

### Step 4: Configure EF Core cascade deletes
1. Update `OnModelCreating` in DbContext
2. Create migration
3. Remove manual cascade delete code

---

## Benefits Summary

### For Human Brains 🧠

**BEFORE:**
- 🔴 Must understand: Controller, DbSet, DbContext, Entity, SaveChanges, Include, ThenInclude
- 🔴 Business logic scattered: Need to read 5 files to understand "create person"
- 🔴 50-line methods with nested ifs: High cognitive load

**AFTER:**
- 🟢 Clear responsibilities: Controller = HTTP, Service = business, Repository = data
- 🟢 One file per concept: PersonalService has ALL person logic
- 🟢 5-10 line methods: Low cognitive load, easy to understand

### For Maintainability 🔧

**BEFORE:**
- 🔴 N+1 queries hidden everywhere
- 🔴 Manual cascade deletes (50+ lines, error-prone)
- 🔴 Can't test business logic without database

**AFTER:**
- 🟢 Queries optimized in repositories
- 🟢 Cascade delete in 1 line (DB handles it)
- 🟢 Service layer fully testable with mocks

### For New Developers 👨‍💻

**BEFORE:**
- "How do I create a person?" → Read PersonalController, understand EF Core, find validation logic
- Takes 30 minutes to understand

**AFTER:**
- "How do I create a person?" → Check `PersonalService.CreatePerson()`
- Takes 2 minutes to understand

---

## Metrics

| Metric | Before | After | Improvement |
|--------|--------|-------|-------------|
| Lines per controller action | 50-100 | 5-10 | 90% reduction |
| Files to understand "create person" | 5+ | 1 | 80% reduction |
| Concepts per operation | 7+ | 3-4 | 50% reduction |
| N+1 query bugs | Many | Zero | 100% fix |
| Test coverage | Low | High | Testable design |

---

## Next Steps

1. **Review this plan** - Does it make sense? Any concerns?
2. **Start Phase 1** - Create repository base and PersonalRepository
3. **Write tests** - Ensure repositories work correctly
4. **Phase 2-4** - Incrementally refactor remaining code

**Estimated Timeline:** 4 weeks for complete refactoring
**Risk Level:** 🟡 MEDIUM (incremental approach, existing code works during transition)

---

**Philosophy Check:**
- ✅ Deep modules (simple interface, complex internals)
- ✅ Meaningful names over comments
- ✅ Early returns over nested ifs
- ✅ Self-documenting code
- ✅ Low abstraction overhead
- ✅ Human-readable code

