# Modern .NET Data Access Patterns - Eliminating Silly Abstractions

**Problem**: Repository methods that are just DbContext passthroughs are silly!

```csharp
// This is ridiculous - why does this exist?
public new void Add(Db.Historie_Kurs entity) => _context.historie_kurs.Add(entity);
public new void Update(Db.Historie_Kurs entity) => _context.historie_kurs.Update(entity);
public Db.Historie_Kurs? Get(int id) => _context.historie_kurs.Find(id);
```

**Reality**: You're abstracting an abstraction. EF Core's DbContext **IS ALREADY** the Repository + Unit of Work pattern!

---

## Modern Alternative Patterns

### Option 1: Direct DbContext (Recommended for Your Case) ⭐

**Kill the repository layer entirely. Use DbContext directly in services.**

#### Before (3 layers of abstraction):

```
Controller → Service → Repository → DbContext → Database
   80 lines   30 lines    50 lines
```

#### After (2 layers):

```
Controller → Service → DbContext → Database
   50 lines   30 lines
```

#### Implementation:

```csharp
// DELETE: IHistorieKursRepository, HistorieKursRepository entirely

// Services/Historie/HistorieService.cs
public class HistorieService : IHistorieService
{
    private readonly KvarteretDbContext _context;
    private readonly ILogger<HistorieService> _logger;

    public HistorieService(
        KvarteretDbContext context,
        ILogger<HistorieService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<int> CreateHistorieKursAsync(int personalId, int kursId)
    {
        var entity = new Historie_Kurs
        {
            id_personal = personalId,
            id_kurs = kursId,
            opprettet = DateTime.UtcNow
        };

        // Direct DbContext access - no silly wrapper
        _context.historie_kurs.Add(entity);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created historie_kurs for person {PersonId}, kurs {KursId}",
            personalId, kursId);

        return entity.id;
    }

    public async Task<List<Historie_Kurs>> GetKursForPersonAsync(int personalId)
    {
        // Complex queries inline - no repository abstraction needed
        return await _context.historie_kurs
            .Include(hk => hk.kurs)
            .Where(hk => hk.id_personal == personalId)
            .OrderByDescending(hk => hk.opprettet)
            .ToListAsync();
    }

    public async Task<Dictionary<int, Kurs>> GetKursByIdsAsync(HashSet<int> ids)
    {
        // Complex projections inline
        return await _context.kurs
            .AsNoTracking()
            .Where(k => ids.Contains(k.id))
            .ToDictionaryAsync(k => k.id);
    }
}
```

**Benefits**:
- ✅ **50% less code** - eliminate entire repository layer
- ✅ **More flexible** - full EF Core power in services
- ✅ **Easier to understand** - no jumping between layers
- ✅ **Standard pattern** - DbContext IS the repository
- ✅ **Better performance** - no unnecessary abstraction overhead

**Drawbacks**:
- ⚠️ **Testing harder** - must mock DbContext (or use InMemory provider)
- ⚠️ **DbContext leaks into business layer** - tight coupling to EF Core

**When to use**:
- ✅ When repository methods are just passthroughs
- ✅ When using EF Core (it's already abstracted)
- ✅ Small to medium projects
- ✅ When team understands EF Core well

---

### Option 2: CQRS with MediatR (Modern .NET Standard)

**Separate reads (queries) from writes (commands). No repositories at all.**

#### Installation:

```bash
dotnet add package MediatR
dotnet add package MediatR.Extensions.Microsoft.DependencyInjection
```

#### Implementation:

```csharp
// Application/Queries/GetKursForPerson.cs
public record GetKursForPersonQuery(int PersonId) : IRequest<List<HistorieKursDto>>;

public class GetKursForPersonHandler : IRequestHandler<GetKursForPersonQuery, List<HistorieKursDto>>
{
    private readonly KvarteretDbContext _context;

    public GetKursForPersonHandler(KvarteretDbContext context)
    {
        _context = context;
    }

    public async Task<List<HistorieKursDto>> Handle(
        GetKursForPersonQuery request,
        CancellationToken cancellationToken)
    {
        // Direct query - no repository
        return await _context.historie_kurs
            .Include(hk => hk.kurs)
            .Where(hk => hk.id_personal == request.PersonId)
            .Select(hk => new HistorieKursDto
            {
                Id = hk.id,
                KursName = hk.kurs.navn,
                Completed = hk.opprettet
            })
            .ToListAsync(cancellationToken);
    }
}

// Application/Commands/CreateHistorieKurs.cs
public record CreateHistorieKursCommand(int PersonId, int KursId) : IRequest<int>;

public class CreateHistorieKursHandler : IRequestHandler<CreateHistorieKursCommand, int>
{
    private readonly KvarteretDbContext _context;
    private readonly ILogger<CreateHistorieKursHandler> _logger;

    public CreateHistorieKursHandler(
        KvarteretDbContext context,
        ILogger<CreateHistorieKursHandler> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<int> Handle(
        CreateHistorieKursCommand request,
        CancellationToken cancellationToken)
    {
        var entity = new Historie_Kurs
        {
            id_personal = request.PersonId,
            id_kurs = request.KursId,
            opprettet = DateTime.UtcNow
        };

        _context.historie_kurs.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created historie_kurs {Id}", entity.id);

        return entity.id;
    }
}

// Controller usage
public class HistorieController : ControllerBase
{
    private readonly IMediator _mediator;

    [HttpGet("person/{personId}/kurs")]
    public async Task<IActionResult> GetKursForPerson(int personId)
    {
        var result = await _mediator.Send(new GetKursForPersonQuery(personId));
        return Ok(result);
    }

    [HttpPost("kurs")]
    public async Task<IActionResult> CreateHistorieKurs([FromBody] CreateHistorieKursRequest request)
    {
        var id = await _mediator.Send(
            new CreateHistorieKursCommand(request.PersonId, request.KursId));
        return Ok(id);
    }
}
```

**Benefits**:
- ✅ **Single Responsibility** - Each handler does ONE thing
- ✅ **Easy to test** - Mock IMediator or test handler directly
- ✅ **No repository layer** - Direct DbContext access
- ✅ **Clear intent** - Command names describe business operations
- ✅ **Easy to add cross-cutting** - Behaviors (logging, validation, caching)
- ✅ **Modern standard** - Used by Microsoft, Stack Overflow, etc.

**Drawbacks**:
- ⚠️ **More files** - One file per query/command
- ⚠️ **Learning curve** - Team must understand CQRS/MediatR

**When to use**:
- ✅ Complex business logic
- ✅ Large teams (clear separation of work)
- ✅ When you want to eliminate repositories

---

### Option 3: Specification Pattern (Only if Needed)

**Encapsulate complex queries as specifications. Use only when queries are reused.**

```csharp
// Specifications/KursForPersonSpecification.cs
public class KursForPersonSpecification : Specification<Historie_Kurs>
{
    public KursForPersonSpecification(int personalId)
    {
        AddInclude(hk => hk.kurs);
        AddCriteria(hk => hk.id_personal == personalId);
        ApplyOrderByDescending(hk => hk.opprettet);
    }
}

// Service usage
public async Task<List<Historie_Kurs>> GetKursForPersonAsync(int personalId)
{
    var spec = new KursForPersonSpecification(personalId);
    return await _context.historie_kurs
        .ApplySpecification(spec)
        .ToListAsync();
}
```

**When to use**:
- ✅ Complex queries reused in multiple places
- ✅ Need to compose query logic
- ❌ **NOT for simple queries** (overkill)

---

### Option 4: Dapper (For Performance-Critical Queries)

**Micro-ORM for raw SQL. Use alongside EF Core for hot paths.**

```bash
dotnet add package Dapper
```

```csharp
public class HistorieService
{
    private readonly IDbConnection _connection;  // SQL connection
    private readonly KvarteretDbContext _context;  // EF for writes

    public async Task<List<KursSummaryDto>> GetKursStatsAsync()
    {
        // Raw SQL for performance
        var sql = @"
            SELECT k.id, k.navn, COUNT(hk.id_personal) as PersonCount
            FROM kurs k
            LEFT JOIN historie_kurs hk ON k.id = hk.id_kurs
            GROUP BY k.id, k.navn
            ORDER BY PersonCount DESC";

        return (await _connection.QueryAsync<KursSummaryDto>(sql)).ToList();
    }

    public async Task CreateHistorieKursAsync(int personalId, int kursId)
    {
        // EF Core for writes (transaction support)
        var entity = new Historie_Kurs { ... };
        _context.historie_kurs.Add(entity);
        await _context.SaveChangesAsync();
    }
}
```

**When to use**:
- ✅ Performance-critical read queries
- ✅ Complex reporting queries
- ✅ Alongside EF Core (not replacing it)
- ❌ **NOT for all queries** (EF is usually fast enough)

---

## Comparison Table

| Pattern | Code Reduction | Testability | Complexity | When to Use |
|---------|----------------|-------------|------------|-------------|
| **Direct DbContext** | 50% | Medium | Low | Small-medium projects, EF-savvy team |
| **CQRS + MediatR** | 40% | High | Medium | Large projects, complex business logic |
| **Specification** | 20% | Medium | Medium | Reusable complex queries only |
| **Dapper** | 30% | High | Low | Performance hotspots only |
| **Repository (current)** | 0% (baseline) | High | High | Legacy, database-agnostic needs |

---

## Recommended Approach for Your Codebase

### Phase 1: Kill Silly Repositories (This Week)

**Delete repositories that are pure passthroughs**:

```csharp
// DELETE these files entirely:
// - Data/Repositories/Historie/HistorieKursRepository.cs
// - Data/Repositories/Historie/IHistorieKursRepository.cs
```

**Services use DbContext directly**:

```csharp
public class HistorieService
{
    private readonly KvarteretDbContext _context;

    // Direct access - no silly wrapper
    public async Task<List<Historie_Kurs>> GetKursForPersonAsync(int personalId)
    {
        return await _context.historie_kurs
            .Include(hk => hk.kurs)
            .Where(hk => hk.id_personal == personalId)
            .ToListAsync();
    }
}
```

**Savings**: ~50 lines per silly repository × 8 repositories = **400 lines**

### Phase 2: Extract Complex Queries to Extension Methods (Next Week)

**For queries used in multiple places**:

```csharp
// Data/Extensions/HistorieKursExtensions.cs
public static class HistorieKursExtensions
{
    public static IQueryable<Historie_Kurs> ForPerson(
        this IQueryable<Historie_Kurs> query,
        int personalId)
    {
        return query.Where(hk => hk.id_personal == personalId);
    }

    public static IQueryable<Historie_Kurs> WithKurs(
        this IQueryable<Historie_Kurs> query)
    {
        return query.Include(hk => hk.kurs);
    }

    public static IQueryable<Historie_Kurs> OrderByMostRecent(
        this IQueryable<Historie_Kurs> query)
    {
        return query.OrderByDescending(hk => hk.opprettet);
    }
}

// Service usage - composable, reusable
public async Task<List<Historie_Kurs>> GetKursForPersonAsync(int personalId)
{
    return await _context.historie_kurs
        .ForPerson(personalId)
        .WithKurs()
        .OrderByMostRecent()
        .ToListAsync();
}
```

**Benefits**:
- ✅ Reusable query fragments
- ✅ Composable (mix and match)
- ✅ No abstraction overhead
- ✅ IntelliSense friendly

### Phase 3: Consider MediatR (Later, If Needed)

**Only if**:
- Business logic gets complex
- Team wants clearer separation
- Need pipeline behaviors (logging, caching, validation)

---

## Testing Strategy

### With Direct DbContext

**Use EF Core InMemory provider**:

```csharp
[TestClass]
public class HistorieServiceTests
{
    private KvarteretDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<KvarteretDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new KvarteretDbContext(options);
    }

    [TestMethod]
    public async Task GetKursForPerson_ReturnsCorrectKurs()
    {
        // Arrange
        var context = CreateInMemoryContext();
        context.historie_kurs.Add(new Historie_Kurs
        {
            id_personal = 1,
            id_kurs = 100
        });
        await context.SaveChangesAsync();

        var service = new HistorieService(context, Mock.Of<ILogger<HistorieService>>());

        // Act
        var result = await service.GetKursForPersonAsync(1);

        // Assert
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(100, result[0].id_kurs);
    }
}
```

**Fast, reliable, no mocking needed.**

---

## Migration Path

### Step 1: Identify Silly Repositories

```bash
# Find repositories with only passthroughs
grep -l "=> _context\." Data/Repositories/**/*.cs
```

Your candidates:
- HistorieKursRepository ✓ (all methods are passthroughs)
- KursRepository (some passthroughs)
- VervRepository (some passthroughs)

### Step 2: Delete One at a Time

1. Pick HistorieKursRepository (100% passthroughs)
2. Update HistorieService to use DbContext
3. Update unit tests
4. Run all tests
5. Commit

### Step 3: Repeat for Others

For repositories with **some** complex queries:

**Keep complex query methods** as extension methods:

```csharp
// Data/Extensions/PersonalQueryExtensions.cs
public static class PersonalQueryExtensions
{
    public static async Task<Dictionary<int, int>> GetPingvinpoengSumsAsync(
        this KvarteretDbContext context,
        List<int> personIds)
    {
        return await context.historie
            .Where(h => personIds.Contains(h.id_personal))
            .Where(h => h.signert_kontrakt)
            .Where(h => h.verv != null)
            .GroupBy(h => h.id_personal)
            .Select(g => new { PersonId = g.Key, Total = g.Sum(h => h.verv.pingvinpoeng) })
            .ToDictionaryAsync(x => x.PersonId, x => x.Total);
    }
}

// Service usage
var sums = await _context.GetPingvinpoengSumsAsync(personIds);
```

---

## Conclusion

**Your observation is correct**: Those repository methods are silly!

**Solution**:
1. **Delete silly repositories** - use DbContext directly in services
2. **Extract reusable queries** - as extension methods on IQueryable
3. **Keep services** - they still coordinate business logic, transactions, validation

**Result**:
- ✅ **~400-600 lines removed**
- ✅ **Simpler, more direct code**
- ✅ **Full EF Core power in services**
- ✅ **Still testable** with InMemory provider
- ✅ **Industry standard** (Microsoft's own guidance)

**Start with**: Kill HistorieKursRepository this week. It's 100% passthroughs and adds zero value.
