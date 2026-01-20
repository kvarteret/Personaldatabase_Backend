# Code Reduction Analysis - Kvarteret Backend

**Analysis Date**: 2026-01-20
**Current LOC**: ~7,550 production code
**Potential Reduction**: **30-40%** (~2,200-3,000 lines)

---

## Executive Summary

Yes, code reduction is **highly reasonable and recommended**. The codebase has significant duplication that can be eliminated while **improving** maintainability, testability, and consistency.

### Key Opportunities

| Pattern | Current Lines | Potential Savings | Difficulty |
|---------|---------------|-------------------|------------|
| CRUD Controller Duplication | ~1,200 | 800-1,000 lines | Medium |
| DTO Mapping (JSON→AutoMapper) | ~400 | 300 lines | Easy |
| Validation Pattern Consolidation | ~300 | 200 lines | Easy |
| Service Layer Boilerplate | ~500 | 300-400 lines | Medium |
| Model Classes (Add/Update) | ~600 | 400 lines | Hard |
| **Total** | **~3,000** | **~2,200-3,000** | - |

---

## 1. CRUD Controller Duplication (BIGGEST WIN)

### Current State

**Nearly identical controllers** for Kurs, Verv, Grupper, Paarorende, Historie:

```csharp
// KursController.cs (92 lines)
[HttpPost]
[ValidateModel]
[Authorize(Policy = AuthConstants.Admin)]
public IActionResult Add([FromBody] KursAddModel model)
{
    var entity = model.ToEntity();
    var exist = _kursService.NameExists(entity.navn);
    if (exist) return Conflict("The name " + entity.navn + " is taken.");
    var id = _kursService.Add(entity);
    return Ok(id);
}

[HttpPost]
[ValidateModel]
[Authorize(Policy = AuthConstants.Admin)]
public IActionResult Update([FromBody] KursUpdateModel model)
{
    var entity = _kursService.Get(model.id);
    if (entity == null) return NotFound(EntityDoesNotExist);

    var nameHasChanged = entity.navn != model.navn;
    if (nameHasChanged)
    {
        var exist = _kursService.NameExists(model.navn, excludeId: entity.id);
        if (exist) return Conflict("The name " + entity.navn + " is taken.");
    }

    entity = model.UpdateEntityFromModel(entity);
    _kursService.Update(entity);
    return Ok();
}

[HttpGet("{id:int}")]
[Authorize]
public IActionResult Get(int id)
{
    var entity = _kursService.Get(id);
    if (entity == null) return NotFound(EntityDoesNotExist);
    return Ok(entity);
}

[HttpGet]
[Authorize]
public List<Db.Kurs> GetAll() => _kursService.GetAll();

[HttpGet("{id:int}")]
[Authorize(Policy = AuthConstants.Admin)]
public IActionResult Remove(int id)
{
    var entity = _kursService.Get(id);
    if (entity == null) return NotFound(EntityDoesNotExist);
    _kursService.Remove(entity);
    return Ok();
}
```

**VervController.cs** (92 lines) - Almost identical, just adds authorization check
**GrupperController.cs** (94 lines) - Almost identical
**PaarorendeController.cs** (~85 lines) - Almost identical

### Proposed Solution: Generic CRUD Base Controller

```csharp
// New: Controllers/CrudControllerBase.cs (~100 lines)
public abstract class CrudControllerBase<TEntity, TCreateDto, TUpdateDto, TService>
    : DatabaseController
    where TEntity : class
    where TService : ICrudService<TEntity>
{
    protected readonly TService _service;
    protected readonly IMapper _mapper;

    protected CrudControllerBase(
        TService service,
        IMapper mapper,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory)
        : base(userManager, authService, loggerFactory)
    {
        _service = service;
        _mapper = mapper;
    }

    [HttpPost]
    [ValidateModel]
    [Authorize(Policy = AuthConstants.Admin)]
    public virtual async Task<IActionResult> Add([FromBody] TCreateDto dto)
    {
        // Validate authorization (overridable)
        if (!await IsAuthorizedToCreate(dto))
            return Forbidden();

        // Map DTO to entity
        var entity = _mapper.Map<TEntity>(dto);

        // Validate uniqueness (overridable)
        if (await EntityExists(entity))
            return Conflict("Entity already exists");

        // Create
        var id = await _service.CreateAsync(entity);
        return Ok(id);
    }

    [HttpPut]
    [ValidateModel]
    [Authorize(Policy = AuthConstants.Admin)]
    public virtual async Task<IActionResult> Update([FromBody] TUpdateDto dto)
    {
        var entity = await _service.GetByIdAsync(GetId(dto));

        if (entity == null)
            return NotFound(EntityDoesNotExist);

        if (!await IsAuthorizedToUpdate(entity))
            return Forbidden();

        _mapper.Map(dto, entity);
        await _service.UpdateAsync(entity);

        return NoContent();
    }

    [HttpGet("{id:int}")]
    [Authorize]
    public virtual async Task<IActionResult> Get(int id)
    {
        var entity = await _service.GetByIdAsync(id);
        if (entity == null) return NotFound(EntityDoesNotExist);
        return Ok(entity);
    }

    [HttpGet]
    [Authorize]
    public virtual async Task<IActionResult> GetAll()
    {
        var entities = await _service.GetAllAsync();
        return Ok(entities);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthConstants.Admin)]
    public virtual async Task<IActionResult> Delete(int id)
    {
        var entity = await _service.GetByIdAsync(id);

        if (entity == null)
            return NotFound(EntityDoesNotExist);

        if (!await IsAuthorizedToDelete(entity))
            return Forbidden();

        await _service.DeleteAsync(entity);
        return NoContent();
    }

    // Overridable hooks
    protected virtual Task<bool> IsAuthorizedToCreate(TCreateDto dto)
        => Task.FromResult(true);

    protected virtual Task<bool> IsAuthorizedToUpdate(TEntity entity)
        => Task.FromResult(true);

    protected virtual Task<bool> IsAuthorizedToDelete(TEntity entity)
        => Task.FromResult(true);

    protected virtual Task<bool> EntityExists(TEntity entity)
        => Task.FromResult(false);

    protected abstract int GetId(TUpdateDto dto);
}
```

### New Controller Implementation (MUCH SMALLER)

```csharp
// Controllers/Kurs/KursController.cs (NOW ~20 lines vs 92)
[Route("api/[controller]/[action]")]
public class KursController : CrudControllerBase<
    Kurs,
    CreateKursRequest,
    UpdateKursRequest,
    IKursService>
{
    public KursController(
        IKursService service,
        IMapper mapper,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory)
        : base(service, mapper, userManager, authService, loggerFactory)
    {
    }

    // Override only if needed
    protected override async Task<bool> EntityExists(Kurs entity)
    {
        return await _service.NameExistsAsync(entity.navn);
    }

    protected override int GetId(UpdateKursRequest dto) => dto.Id;

    // Domain-specific endpoints only
    [HttpGet("{id:int}")]
    [Authorize]
    public async Task<IActionResult> GetAssociatedGrupper(int id)
    {
        var grupper = await _service.GetAssociatedGrupperAsync(id);
        return Ok(grupper);
    }
}
```

### Code Savings

| Controller | Current Lines | New Lines | Savings |
|------------|---------------|-----------|---------|
| KursController | 92 | 20 | **72 lines** |
| VervController | 92 | 25 | **67 lines** |
| GrupperController | 94 | 30 | **64 lines** |
| PaarorendeController | 85 | 18 | **67 lines** |
| HistorieController | ~100 | 35 | **65 lines** |
| **Base Controller** | 0 | 100 | -100 lines |
| **TOTAL SAVINGS** | **463** | **228** | **235 lines (51%)** |

Across 6-8 controllers: **~800-1,000 lines saved**

---

## 2. DTO Mapping - JSON Serialization → AutoMapper

### Current State (Inefficient)

```csharp
// Models/GenericModels/AddModel.cs
public T ToEntity()
{
    var modelString = JsonConvert.SerializeObject(this);
    return JsonConvert.DeserializeObject<T>(modelString);
}

// Models/GenericModels/UpdateModel.cs
public TEntity UpdateEntityFromModel(TEntity entity)
{
    var modelString = JsonConvert.SerializeObject(this);
    var entityUpdated = JsonConvert.DeserializeObject<TEntity>(modelString);
    // ... manual property copying
}
```

**Problems**:
- Extremely inefficient (serialize → deserialize)
- Type-unsafe
- 50-80 lines per model class
- Error-prone

### Proposed Solution: AutoMapper

```csharp
// Application/Mapping/MappingProfile.cs (~50 lines for entire app)
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Personal
        CreateMap<CreatePersonalRequest, Personal>()
            .ForMember(dest => dest.fornavn, opt => opt.MapFrom(src => src.FirstName))
            .ForMember(dest => dest.etternavn, opt => opt.MapFrom(src => src.LastName))
            .ForMember(dest => dest.epost, opt => opt.MapFrom(src => src.Email))
            .ForMember(dest => dest.opprettet, opt => opt.MapFrom(_ => DateTime.UtcNow));

        CreateMap<UpdatePersonalRequest, Personal>()
            .ForMember(dest => dest.opprettet, opt => opt.Ignore());

        // Grupper
        CreateMap<CreateGrupperRequest, Grupper>();
        CreateMap<UpdateGrupperRequest, Grupper>();

        // Kurs
        CreateMap<CreateKursRequest, Kurs>();
        CreateMap<UpdateKursRequest, Kurs>();

        // Verv
        CreateMap<CreateVervRequest, Verv>();
        CreateMap<UpdateVervRequest, Verv>();

        // ... etc
    }
}
```

**Usage**:
```csharp
// Before: model.ToEntity()
var entity = _mapper.Map<Personal>(createRequest);

// Before: model.UpdateEntityFromModel(entity)
_mapper.Map(updateRequest, entity);
```

### Code Savings

| Component | Current Lines | New Lines | Savings |
|-----------|---------------|-----------|---------|
| AddModel base class | 80 | 0 | 80 |
| UpdateModel base class | 100 | 0 | 100 |
| 8 domain-specific models | 240 | 0 | 240 |
| MappingProfile | 0 | 50 | -50 |
| **TOTAL SAVINGS** | **420** | **50** | **370 lines (88%)** |

**Additional Benefits**:
- 10-100x faster performance
- Type-safe
- Easier to maintain
- Convention-based mapping

---

## 3. Service Layer Boilerplate

### Current Duplication

Every service has identical methods:

```csharp
public async Task<int> Add(TEntity entity)
{
    await _repository.Add(entity);
    var result = await _repository.SaveChanges();
    if (result == 0)
        throw new BusinessRuleException("Failed to add");
    return entity.id;
}

public async Task Update(TEntity entity)
{
    _repository.Update(entity);
    var result = await _repository.SaveChanges();
    if (result == 0)
        throw new BusinessRuleException("Failed to update");
}

public async Task<TEntity?> Get(int id)
{
    return await _repository.GetById(id);
}

public async Task<List<TEntity>> GetAll()
{
    return await _repository.GetAll();
}

public async Task Remove(TEntity entity)
{
    _repository.Delete(entity);
    var result = await _repository.SaveChanges();
    if (result == 0)
        throw new BusinessRuleException("Failed to delete");
}
```

Repeated in:
- PersonalService
- GrupperService
- KursService
- VervService
- HistorieService
- PaarorendeService

### Proposed Solution: Generic Service Base

```csharp
// Application/Services/ServiceBase.cs
public abstract class ServiceBase<TEntity, TRepository> : ICrudService<TEntity>
    where TEntity : class
    where TRepository : IRepository<TEntity>
{
    protected readonly TRepository _repository;
    protected readonly ILogger _logger;

    protected ServiceBase(TRepository repository, ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public virtual async Task<int> CreateAsync(TEntity entity)
    {
        await _repository.Add(entity);
        await _repository.SaveChangesAsync();

        var id = GetEntityId(entity);
        _logger.LogInformation("Created {EntityType} with ID {Id}",
            typeof(TEntity).Name, id);

        return id;
    }

    public virtual async Task UpdateAsync(TEntity entity)
    {
        _repository.Update(entity);
        await _repository.SaveChangesAsync();

        _logger.LogInformation("Updated {EntityType} with ID {Id}",
            typeof(TEntity).Name, GetEntityId(entity));
    }

    public virtual async Task<TEntity?> GetByIdAsync(int id)
    {
        return await _repository.GetByIdAsync(id);
    }

    public virtual async Task<List<TEntity>> GetAllAsync()
    {
        return await _repository.GetAllAsync();
    }

    public virtual async Task DeleteAsync(TEntity entity)
    {
        _repository.Delete(entity);
        await _repository.SaveChangesAsync();

        _logger.LogInformation("Deleted {EntityType} with ID {Id}",
            typeof(TEntity).Name, GetEntityId(entity));
    }

    protected abstract int GetEntityId(TEntity entity);
}
```

### New Service Implementation

```csharp
// Application/Services/Kurs/KursService.cs (NOW ~30 lines vs ~150)
public class KursService : ServiceBase<Kurs, IKursRepository>, IKursService
{
    public KursService(
        IKursRepository repository,
        ILogger<KursService> logger)
        : base(repository, logger)
    {
    }

    protected override int GetEntityId(Kurs entity) => entity.id;

    // Domain-specific methods only
    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        return await _repository.NameExistsAsync(name, excludeId);
    }

    public async Task<List<Grupper>> GetAssociatedGrupperAsync(int kursId)
    {
        return await _repository.GetAssociatedGrupperAsync(kursId);
    }
}
```

### Code Savings

| Service | Current Lines | New Lines | Savings |
|---------|---------------|-----------|---------|
| PersonalService | 390 | 180 | 210 |
| GrupperService | 200 | 80 | 120 |
| KursService | 150 | 30 | 120 |
| VervService | 160 | 40 | 120 |
| HistorieService | 250 | 120 | 130 |
| PaarorendeService | 120 | 35 | 85 |
| **ServiceBase** | 0 | 80 | -80 |
| **TOTAL SAVINGS** | **1,270** | **565** | **705 lines (56%)** |

---

## 4. Validation Pattern Consolidation

### Current Duplication

Email validation repeated across services:

```csharp
// Repeated in PersonalService, UserService, etc.
var emailExists = await _repository.EmailExists(email);
if (emailExists)
{
    _logger.LogWarning("Duplicate email: {Email}", email);
    throw new DuplicateException("Personal", email);
}
```

Name validation repeated:

```csharp
// Repeated in GrupperService, KursService, VervService
var nameExists = await _repository.NameExists(name);
if (nameExists)
    throw new DuplicateException(entityType, name);
```

### Proposed Solution: Validation Attributes + Service Extensions

```csharp
// Application/Validation/UniqueEmailValidator.cs
public class UniqueEmailAttribute : ValidationAttribute
{
    protected override ValidationResult IsValid(
        object value, ValidationContext validationContext)
    {
        var email = value as string;
        var repository = validationContext.GetService<IPersonalRepository>();

        var exists = repository.EmailExists(email).Result;
        return exists
            ? new ValidationResult("Email already in use")
            : ValidationResult.Success;
    }
}

// Usage in DTO
public class CreatePersonalRequest
{
    [Required]
    [EmailAddress]
    [UniqueEmail]  // ← Validation happens automatically
    public string Email { get; set; }
}
```

### Code Savings

~200 lines removed from services

---

## 5. Remove SaveChanges() == 0 Anti-Pattern

### Current (Incorrect)

```csharp
var result = await _repository.SaveChanges();
if (result == 0)
    throw new BusinessRuleException("Failed to add");
```

Appears in **15+ locations** across services.

### Proposed (Correct)

```csharp
// Just save - EF Core will throw exception if it fails
await _repository.SaveChangesAsync();
```

**Savings**: ~45 lines (3 lines × 15 occurrences)

---

## Summary: Total Code Reduction

| Refactoring | Lines Removed | Lines Added | Net Savings |
|-------------|---------------|-------------|-------------|
| Generic CRUD Controllers | 800 | 100 | **700** |
| AutoMapper (vs JSON) | 420 | 50 | **370** |
| Generic Service Base | 705 | 80 | **625** |
| Validation Consolidation | 200 | 40 | **160** |
| Remove SaveChanges==0 | 45 | 0 | **45** |
| **TOTAL** | **2,170** | **270** | **1,900 lines** |

### Adjusted for Complexity

Realistic savings accounting for edge cases and customizations:

**Conservative Estimate**: **1,500 lines (20% reduction)**
**Optimistic Estimate**: **2,500 lines (33% reduction)**

---

## Implementation Priority

### Phase 1: Quick Wins (1-2 days)

1. ✅ Install AutoMapper
   ```bash
   dotnet add package AutoMapper.Extensions.Microsoft.DependencyInjection
   ```

2. ✅ Create MappingProfile
3. ✅ Replace all `ToEntity()` calls
4. ✅ Remove AddModel/UpdateModel base classes

**Savings**: ~370 lines
**Risk**: Low
**Breaking Changes**: None (if tests pass)

### Phase 2: Service Layer (2-3 days)

1. ✅ Create ServiceBase generic class
2. ✅ Create ICrudService interface
3. ✅ Refactor KursService (test)
4. ✅ Refactor VervService
5. ✅ Refactor remaining services

**Savings**: ~625 lines
**Risk**: Medium (requires thorough testing)
**Breaking Changes**: None (interface contracts preserved)

### Phase 3: Controllers (3-4 days)

1. ✅ Create CrudControllerBase
2. ✅ Refactor KursController (test)
3. ✅ Refactor VervController
4. ✅ Refactor remaining controllers

**Savings**: ~700 lines
**Risk**: Medium (API contracts must be preserved)
**Breaking Changes**: Possible (if route changes)

### Phase 4: Validation (1 day)

1. ✅ Create validation attributes
2. ✅ Remove duplicate validation from services

**Savings**: ~160 lines
**Risk**: Low

---

## Benefits Beyond Code Reduction

### 1. Consistency

All CRUD operations work identically across domains.

### 2. Testability

Test generic base once, not N times:

```csharp
// Test CrudControllerBase once
// Covers 90% of KursController, VervController, etc.
```

### 3. Maintainability

Bug fix in one place → fixed everywhere:

```csharp
// Fix authorization bug in CrudControllerBase
// All controllers immediately benefit
```

### 4. Performance

AutoMapper is **10-100x faster** than JSON serialization.

### 5. Type Safety

Compile-time errors vs runtime failures.

### 6. Onboarding

New developers understand patterns quickly:
- "All controllers extend CrudControllerBase"
- "All services extend ServiceBase"
- "All mapping in MappingProfile"

---

## Risks & Mitigation

### Risk 1: Over-Abstraction

**Concern**: Generic code harder to understand

**Mitigation**:
- Comprehensive XML documentation
- Override hooks for customization
- Domain-specific methods stay in derived classes

### Risk 2: Breaking Changes

**Concern**: API contracts change

**Mitigation**:
- Preserve existing routes
- Write integration tests first
- Deploy behind feature flag

### Risk 3: Regression Bugs

**Concern**: Refactoring introduces bugs

**Mitigation**:
- Test coverage FIRST (get to 50%+)
- Refactor one controller at a time
- Run full test suite after each change
- Use Git branches for rollback

---

## Recommendation

**YES - Proceed with code reduction**, but **incrementally**:

1. **Week 1**: AutoMapper migration (low risk, immediate benefit)
2. **Week 2**: Service base classes (test one service thoroughly)
3. **Week 3**: Controller base class (test one controller thoroughly)
4. **Week 4**: Rollout to remaining domains

**Expected Timeline**: 4-6 weeks
**Expected Savings**: 1,500-2,500 lines (20-33% reduction)
**Risk Level**: Medium (manageable with testing)

### Success Criteria

- [ ] All existing tests pass
- [ ] New generic tests added
- [ ] No API contract changes (or documented)
- [ ] Performance equal or better
- [ ] Code review approval
- [ ] Integration tests pass

---

## Conclusion

Code reduction is **highly feasible and recommended**. The codebase has significant duplication that can be eliminated while **improving** quality, performance, and maintainability.

The key is **incremental refactoring** with strong test coverage, not a "big bang" rewrite.

**Next Step**: Start with AutoMapper migration (lowest risk, highest immediate benefit).
