# Norwegian to English Translation Mapping
## Kvarteret Personnel Database Backend

> **Purpose:** Authoritative reference for translating all Norwegian names to English equivalents throughout the codebase and database schema.
>
> **Status:** Phase 0 - Translation Strategy Document
> **Date:** 2026-01-19

---

## Table of Contents

1. [Database Tables](#database-tables)
2. [Column Mappings by Table](#column-mappings-by-table)
3. [Entity Class Mappings](#entity-class-mappings)
4. [Property Name Patterns](#property-name-patterns)
5. [Controller Mappings](#controller-mappings)
6. [File Path Changes](#file-path-changes)
7. [Breaking Changes](#breaking-changes)

---

## Database Tables

| Current (Norwegian) | New (English) | Description |
|---------------------|---------------|-------------|
| `personal` | `persons` | Individual person records |
| `grupper` | `groups` | Organization groups |
| `historie` | `membership_history` | Person-group membership history |
| `verv` | `roles` | Organizational roles/positions |
| `kurs` | `courses` | Training courses |
| `paarorende` | `emergency_contacts` | Emergency contact information |
| `historie_kurs` | `course_history` | Course completion records |
| `personal_fil` | `person_files` | Person document files |
| `personal_bilde` | `person_photos` | Person profile photos |
| `personal_kort` | `person_cards` | Digital member cards |
| `grupper_admin_kobling` | `group_admin_links` | Group administrator associations |
| `grupper_kurs_kobling` | `group_course_links` | Group-course associations |
| `nytt_personal` | *(to be removed)* | Obsolete volunteer registration |
| `registrering` | *(to be removed)* | Obsolete registration records |

---

## Column Mappings by Table

### Table: personal → persons

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `fornavn` | `first_name` | VARCHAR(255) | NO | First name |
| `etternavn` | `last_name` | VARCHAR(255) | NO | Last name |
| `epost` | `email` | VARCHAR(255) | NO | Email address (unique) |
| `kjonn` | `gender` | VARCHAR(50) | NO | Gender |
| `telefon` | `phone` | VARCHAR(50) | YES | Phone number |
| `fodselsdato` | `birth_date` | DATETIME | YES | Date of birth |
| `gateadresse` | `street_address` | VARCHAR(255) | YES | Street address |
| `postnummerid` | `postal_code` | VARCHAR(20) | YES | Postal code |
| `brukerkonto` | `user_account_id` | INT | YES | Foreign key to AspNetUsers |
| `arb_status` | `employment_status` | INT | YES | Employment status code |
| `opprettet` | `created_at` | DATETIME | NO | Creation timestamp |

### Table: grupper → groups

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `navn` | `name` | VARCHAR(255) | NO | Group name (unique) |
| `beskrivelse` | `description` | TEXT | YES | Group description |
| `aktiv` | `is_active` | BOOLEAN | NO | Active status |
| `aktiv_til_og_med` | `active_until_semester` | INT | YES | Last active semester |
| `id_overgruppe` | `parent_group_id` | INT | YES | Parent group FK |
| `rabatt_trinn` | `discount_level` | INT | NO | Discount tier (0-3) |
| `opprettet` | `created_at` | DATETIME | NO | Creation timestamp |

### Table: historie → membership_history

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `id_personal` | `person_id` | INT | NO | Foreign key to persons |
| `id_gruppe` | `group_id` | INT | NO | Foreign key to groups |
| `id_verv` | `role_id` | INT | YES | Foreign key to roles |
| `semester` | `semester` | INT | NO | Semester code (YYYYS) |
| `signert_kontrakt` | `contract_signed` | BOOLEAN | NO | Contract signed status |

### Table: verv → roles

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `id_gruppe` | `group_id` | INT | NO | Foreign key to groups |
| `verv` | `role_name` | VARCHAR(255) | NO | Role/position name |
| `beskrivelse` | `description` | TEXT | YES | Role description |
| `pingvinpoeng` | `pingvin_points` | INT | NO | Points awarded |
| `opprettet` | `created_at` | DATETIME | NO | Creation timestamp |

### Table: kurs → courses

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `navn` | `name` | VARCHAR(255) | NO | Course name |
| `beskrivelse` | `description` | TEXT | YES | Course description |
| `opprettet` | `created_at` | DATETIME | NO | Creation timestamp |

### Table: paarorende → emergency_contacts

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `id_personal` | `person_id` | INT | NO | Foreign key to persons |
| `navn` | `name` | VARCHAR(255) | NO | Contact name |
| `telefon` | `phone` | VARCHAR(50) | NO | Contact phone number |
| `relasjon` | `relationship` | VARCHAR(100) | YES | Relationship type |

### Table: historie_kurs → course_history

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `id_personal` | `person_id` | INT | NO | Foreign key to persons |
| `id_kurs` | `course_id` | INT | NO | Foreign key to courses |
| `gjennomfort_dato` | `completion_date` | DATETIME | NO | Date completed |
| `gruppekobling` | `group_link_id` | INT | YES | Associated group |

### Table: personal_fil → person_files

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `id_personal` | `person_id` | INT | NO | Foreign key to persons |
| `filnavn` | `filename` | VARCHAR(255) | NO | File name |
| `filtype` | `file_type` | VARCHAR(50) | NO | File MIME type |
| `fildata` | `file_data` | LONGBLOB | NO | Binary file data |
| `opplastet` | `uploaded_at` | DATETIME | NO | Upload timestamp |

### Table: personal_bilde → person_photos

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id_personal` | `person_id` | INT | NO | Primary/Foreign key |
| `bilde` | `photo_data` | LONGBLOB | NO | Binary photo data |
| `opplastet` | `uploaded_at` | DATETIME | NO | Upload timestamp |

### Table: personal_kort → person_cards

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id` | `id` | INT | NO | Primary key |
| `id_personal` | `person_id` | INT | NO | Foreign key to persons |
| `kortnummer` | `card_number` | VARCHAR(50) | NO | Physical card number |
| `internkort` | `digital_card` | LONGTEXT | YES | Digital card QR data |
| `opprettet` | `created_at` | DATETIME | NO | Creation timestamp |

### Table: grupper_admin_kobling → group_admin_links

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id_user` | `user_id` | INT | NO | Composite PK, FK to users |
| `id_gruppe` | `group_id` | INT | NO | Composite PK, FK to groups |

### Table: grupper_kurs_kobling → group_course_links

| Current Column (Norwegian) | New Column (English) | Data Type | Nullable | Description |
|---------------------------|---------------------|-----------|----------|-------------|
| `id_kurs` | `course_id` | INT | NO | Composite PK, FK to courses |
| `id_gruppe` | `group_id` | INT | NO | Composite PK, FK to groups |

---

## Entity Class Mappings

### Models/Database/*.cs

| Current Class Name | New Class Name | File Path Change |
|-------------------|----------------|------------------|
| `Personal` | `Person` | `Personal.cs` → `Person.cs` |
| `PersonalAbstract` | `PersonAbstract` | `PersonalAbstract.cs` → `PersonAbstract.cs` |
| `Grupper` | `Group` | `Grupper.cs` → `Group.cs` |
| `Historie` | `MembershipHistory` | `Historie.cs` → `MembershipHistory.cs` |
| `Verv` | `Role` | `Verv.cs` → `Role.cs` |
| `Kurs` | `Course` | `Kurs.cs` → `Course.cs` |
| `Paarorende` | `EmergencyContact` | `Paarorende.cs` → `EmergencyContact.cs` |
| `Historie_Kurs` | `CourseHistory` | `Historie_Kurs.cs` → `CourseHistory.cs` |
| `PersonalFil` | `PersonFile` | `PersonalFil.cs` → `PersonFile.cs` |
| `Personal_Bilde` | `PersonPhoto` | `Personal_Bilde.cs` → `PersonPhoto.cs` |
| `Personal_Kort` | `PersonCard` | `Personal_Kort.cs` → `PersonCard.cs` |
| `Grupper_Admin_Kobling` | `GroupAdminLink` | `Grupper_Admin_Kobling.cs` → `GroupAdminLink.cs` |
| `Grupper_Kurs_Kobling` | `GroupCourseLink` | `Grupper_Kurs_Kobling.cs` → `GroupCourseLink.cs` |
| `NyttPersonal` | *(delete)* | *(remove file)* |
| `Registrering` | *(delete)* | *(remove file)* |

---

## Property Name Patterns

### Common Norwegian → English Property Translations

These patterns apply across multiple entity classes:

| Norwegian Property | English Property | Type | Description |
|-------------------|------------------|------|-------------|
| `id` | `Id` | int | Primary key (keep as Id) |
| `navn` | `Name` | string | Name field |
| `beskrivelse` | `Description` | string | Description field |
| `opprettet` | `CreatedAt` | DateTime | Creation timestamp |
| `opplastet` | `UploadedAt` | DateTime | Upload timestamp |
| `aktiv` | `IsActive` | bool | Active status |
| `aktiv_til_og_med` | `ActiveUntilSemester` | int? | Active until |
| `id_personal` | `PersonId` | int | FK to Person |
| `id_gruppe` | `GroupId` | int | FK to Group |
| `id_verv` | `RoleId` | int? | FK to Role |
| `id_kurs` | `CourseId` | int | FK to Course |
| `id_overgruppe` | `ParentGroupId` | int? | FK to parent Group |
| `id_user` | `UserId` | int | FK to User |

### Person Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `fornavn` | `FirstName` | string |
| `etternavn` | `LastName` | string |
| `epost` | `Email` | string |
| `kjonn` | `Gender` | string |
| `telefon` | `Phone` | string? |
| `fodselsdato` | `BirthDate` | DateTime? |
| `gateadresse` | `StreetAddress` | string? |
| `postnummerid` | `PostalCode` | string? |
| `brukerkonto` | `UserAccountId` | int? |
| `arb_status` | `EmploymentStatus` | int? |
| `historie` | `MembershipHistory` | IEnumerable<MembershipHistory> |

### MembershipHistory Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `semester` | `Semester` | int |
| `signert_kontrakt` | `ContractSigned` | bool |
| `gruppe` | `Group` | Group |
| `verv` | `Role` | Role? |

### Role Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `verv` | `RoleName` | string |
| `pingvinpoeng` | `PingvinPoints` | int |

### Group Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `rabatt_trinn` | `DiscountLevel` | int |

### CourseHistory Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `gjennomfort_dato` | `CompletionDate` | DateTime |
| `gruppekobling` | `GroupLinkId` | int? |

### PersonFile Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `filnavn` | `Filename` | string |
| `filtype` | `FileType` | string |
| `fildata` | `FileData` | byte[] |

### PersonPhoto Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `bilde` | `PhotoData` | byte[] |

### PersonCard Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `kortnummer` | `CardNumber` | string |
| `internkort` | `DigitalCard` | string? |

### EmergencyContact Entity Specific Properties

| Norwegian Property | English Property | Type |
|-------------------|------------------|------|
| `relasjon` | `Relationship` | string? |

---

## Controller Mappings

| Current Controller | New Controller | Route Change |
|-------------------|----------------|--------------|
| `PersonalController` | `PersonsController` | `/api/Personal` → `/api/v2/Persons` |
| `GrupperController` | `GroupsController` | `/api/Grupper` → `/api/v2/Groups` |
| `HistorieController` | `MembershipHistoryController` | `/api/Historie` → `/api/v2/MembershipHistory` |
| `VervController` | `RolesController` | `/api/Verv` → `/api/v2/Roles` |
| `KursController` | `CoursesController` | `/api/Kurs` → `/api/v2/Courses` |
| `PaarorendeController` | `EmergencyContactsController` | `/api/Paarorende` → `/api/v2/EmergencyContacts` |
| `HistorieKursController` | `CourseHistoryController` | `/api/HistorieKurs` → `/api/v2/CourseHistory` |
| `PersonalFilController` | `PersonFilesController` | `/api/PersonalFil` → `/api/v2/PersonFiles` |
| `PersonalBildeController` | `PersonPhotosController` | `/api/PersonalBilde` → `/api/v2/PersonPhotos` |
| `PersonalKortController` | `PersonCardsController` | `/api/PersonalKort` → `/api/v2/PersonCards` |

---

## File Path Changes

### Models

```
Models/Database/
├── Personal.cs → Person.cs
├── PersonalAbstract.cs → PersonAbstract.cs
├── Grupper.cs → Group.cs
├── Historie.cs → MembershipHistory.cs
├── Verv.cs → Role.cs
├── Kurs.cs → Course.cs
├── Paarorende.cs → EmergencyContact.cs
├── Historie_Kurs.cs → CourseHistory.cs
├── PersonalFil.cs → PersonFile.cs
├── Personal_Bilde.cs → PersonPhoto.cs
├── Personal_Kort.cs → PersonCard.cs
├── Grupper_Admin_Kobling.cs → GroupAdminLink.cs
├── Grupper_Kurs_Kobling.cs → GroupCourseLink.cs
├── NyttPersonal.cs → DELETE
└── Registrering.cs → DELETE
```

### Controllers

```
Controllers/Database/
├── PersonalController.cs → PersonsController.cs
├── GrupperController.cs → GroupsController.cs
├── HistorieController.cs → MembershipHistoryController.cs
├── VervController.cs → RolesController.cs
├── KursController.cs → CoursesController.cs
├── PaarorendeController.cs → EmergencyContactsController.cs
├── HistorieKursController.cs → CourseHistoryController.cs
├── PersonalFilController.cs → PersonFilesController.cs
├── PersonalBildeController.cs → PersonPhotosController.cs
└── PersonalKortController.cs → PersonCardsController.cs
```

### Services

```
Application/Services/
├── PersonalService.cs → PersonService.cs
├── IPersonalService → IPersonService
└── (New services with English names)
```

### Repositories

```
Data/Repositories/
├── PersonalRepository.cs → PersonRepository.cs
├── IPersonalRepository → IPersonRepository
└── (New repositories with English names)
```

### DTOs

```
Application/DTOs/
├── Personal/ → Person/
│   ├── CreatePersonalRequest.cs → CreatePersonRequest.cs
│   ├── UpdatePersonalRequest.cs → UpdatePersonRequest.cs
│   ├── PersonalDetails.cs → PersonDetails.cs
│   └── PersonalSummary.cs → PersonSummary.cs
└── (New DTO folders for other entities)
```

---

## Breaking Changes

### API Endpoints (HIGH IMPACT)

**Frontend must update all API calls:**

| Old Endpoint | New Endpoint | Method |
|-------------|--------------|--------|
| `GET /api/Personal` | `GET /api/v2/Persons` | All |
| `GET /api/Personal/{id}` | `GET /api/v2/Persons/{id}` | All |
| `GET /api/Grupper` | `GET /api/v2/Groups` | All |
| `GET /api/Historie` | `GET /api/v2/MembershipHistory` | All |
| `GET /api/Verv` | `GET /api/v2/Roles` | All |
| `GET /api/Kurs` | `GET /api/v2/Courses` | All |
| *(all other endpoints)* | *(all with /api/v2/ prefix)* | All |

**Mitigation Strategy:** Use API versioning (`/api/v2/`) to keep old endpoints working temporarily during frontend migration.

### Response JSON Property Names (MEDIUM IMPACT)

**Response bodies will have different property names:**

#### Before (Norwegian):
```json
{
  "id": 1,
  "fornavn": "John",
  "etternavn": "Doe",
  "epost": "john@example.com",
  "telefon": "12345678",
  "fodselsdato": "1990-01-01",
  "opprettet": "2025-01-01T00:00:00Z"
}
```

#### After (English camelCase):
```json
{
  "id": 1,
  "firstName": "John",
  "lastName": "Doe",
  "email": "john@example.com",
  "phone": "12345678",
  "birthDate": "1990-01-01",
  "createdAt": "2025-01-01T00:00:00Z"
}
```

**Mitigation:** Frontend must update all property name references in TypeScript interfaces, API service layers, and component code.

### Database Schema Changes (CRITICAL IMPACT)

**Direct database queries from external tools will break:**

- All table names changed
- All column names changed  - Foreign key constraint names changed

**Mitigation:**
1. Create database migrations (not manual SQL)
2. Test extensively in staging environment
3. Create rollback migration
4. Schedule maintenance window for production deployment
5. Update any external scripts, reports, or admin tools

### Configuration Changes (LOW IMPACT)

**DbContext DbSet property names change:**

#### Before:
```csharp
_context.personal.Where(...)
_context.grupper.Where(...)
_context.historie.Where(...)
```

#### After:
```csharp
_context.Persons.Where(...)
_context.Groups.Where(...)
_context.MembershipHistories.Where(...)
```

**Mitigation:** Handled automatically by code refactoring, no external impact.

---

## Implementation Checklist

### Phase 1: Database Schema Migration

- [ ] Create migration for table renames (14 tables)
- [ ] Create migration for column renames (~60 columns)
- [ ] Update foreign key constraint names
- [ ] Test migration in local environment
- [ ] Test migration in staging environment
- [ ] Create rollback migration
- [ ] Document backup/restore procedure

### Phase 2: Entity Model Updates

- [ ] Rename entity class files (13 files)
- [ ] Update class names in code
- [ ] Update property names to PascalCase English
- [ ] Update navigation property types
- [ ] Update DbContext entity configurations
- [ ] Update `ToTable()` mappings
- [ ] Add `[Column("snake_case")]` attributes where needed

### Phase 3: Repository Updates

- [ ] Rename PersonalRepository → PersonRepository
- [ ] Update IPersonalRepository → IPersonRepository
- [ ] Update PersonalIncludes → PersonIncludes enum
- [ ] Update all query methods to use new property names
- [ ] Create new repositories with English names

### Phase 4: Service Updates

- [ ] Rename PersonalService → PersonService
- [ ] Update IPersonalService → IPersonService
- [ ] Update all service methods to use new property names
- [ ] Create new services with English names

### Phase 5: DTO Updates

- [ ] Rename DTO folders (Personal/ → Person/)
- [ ] Rename DTO class files
- [ ] Update class names
- [ ] Properties already in English (no change needed)

### Phase 6: Controller Updates

- [ ] Rename controller files (10 files)
- [ ] Update controller class names
- [ ] Update route attributes to `/api/v2/[controller]`
- [ ] Update dependency injection references
- [ ] Refactor to thin controllers (5-10 lines per action)

### Phase 7: Dependency Injection Updates

- [ ] Update Program.cs service registrations
- [ ] Update interface/implementation mappings
- [ ] Test DI resolution

### Phase 8: Testing

- [ ] Unit test repositories
- [ ] Unit test services
- [ ] Integration test controllers
- [ ] Test cascade deletes
- [ ] Test API endpoints with Postman/Swagger
- [ ] Verify JSON response formats

### Phase 9: Documentation Updates

- [ ] Update ARCHITECTURE.md
- [ ] Update API documentation
- [ ] Update frontend integration guide
- [ ] Create migration guide for frontend team

---

## Notes for Developers

### C# Naming Conventions

**Class Names:** PascalCase (e.g., `Person`, `MembershipHistory`)
**Property Names:** PascalCase (e.g., `FirstName`, `BirthDate`)
**Method Names:** PascalCase (e.g., `GetPersonById`)
**Variable Names:** camelCase (e.g., `firstName`, `birthDate`)
**Database Tables:** snake_case (e.g., `persons`, `membership_history`)
**Database Columns:** snake_case (e.g., `first_name`, `birth_date`)

### EF Core Column Mapping

When C# property names differ from database column names, use `[Column]` attribute:

```csharp
public class Person
{
    public int Id { get; set; }

    [Column("first_name")]
    public string FirstName { get; set; }

    [Column("last_name")]
    public string LastName { get; set; }

    [Column("email")]
    public string Email { get; set; }
}
```

Or configure in DbContext:

```csharp
protected override void OnModelCreating(ModelBuilder builder)
{
    builder.Entity<Person>(entity =>
    {
        entity.ToTable("persons");
        entity.Property(p => p.FirstName).HasColumnName("first_name");
        entity.Property(p => p.LastName).HasColumnName("last_name");
        entity.Property(p => p.Email).HasColumnName("email");
    });
}
```

### JSON Serialization

ASP.NET Core is configured to use camelCase for JSON (already set in Program.cs):

```csharp
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
})
```

This means:
- C# Property: `FirstName` → JSON: `"firstName"`
- C# Property: `BirthDate` → JSON: `"birthDate"`

---

## Translation Status Tracking

| Component | Files Affected | Status | Notes |
|-----------|---------------|--------|-------|
| Database Tables | 14 tables | ⏳ Not Started | Migration needed |
| Database Columns | ~60 columns | ⏳ Not Started | Migration needed |
| Entity Models | 13 files | ⏳ Not Started | Rename + refactor |
| Repositories | 1 existing + 8 new | ⏳ Not Started | Update existing, create new |
| Services | 1 existing + 5 new | ⏳ Not Started | Update existing, create new |
| Controllers | 10 files | ⏳ Not Started | Rename + refactor |
| DTOs | 4 existing + 20 new | ✅ Already English | Create new folders |
| DbContext | 1 file | ⏳ Not Started | Update DbSet names + mappings |
| Program.cs | 1 file | ⏳ Not Started | Update DI registrations |

**Total Files to Change:** 47+ files
**Total Database Objects to Rename:** 74+ (14 tables + 60 columns)

---

## Risk Assessment

### High Risk Changes

1. **Database Migration**
   - **Risk:** Data loss, constraint violations, downtime
   - **Mitigation:** Thorough testing, backup, rollback plan, maintenance window

2. **Breaking API Changes**
   - **Risk:** Frontend stops working
   - **Mitigation:** API versioning, gradual migration, keep v1 endpoints temporarily

3. **Foreign Key Renames**
   - **Risk:** Orphaned records, constraint violations
   - **Mitigation:** Test cascade deletes thoroughly in staging

### Medium Risk Changes

1. **Entity Class Renames**
   - **Risk:** Compilation errors throughout codebase
   - **Mitigation:** Use IDE refactoring tools, comprehensive testing

2. **Controller Refactoring**
   - **Risk:** Business logic bugs
   - **Mitigation:** Unit tests, integration tests, code review

### Low Risk Changes

1. **DTO Updates**
   - **Risk:** Minimal (DTOs already use English names)
   - **Mitigation:** Verify JSON serialization

2. **Service Layer Creation**
   - **Risk:** Low (new code, well-tested pattern)
   - **Mitigation:** Follow PersonService example

---

## Success Criteria

Translation is complete when:

- ✅ Zero Norwegian property names in C# code
- ✅ Zero Norwegian table/column names in database
- ✅ All API endpoints use `/api/v2/` with English names
- ✅ All JSON responses use English camelCase property names
- ✅ All entity classes follow C# naming conventions (PascalCase)
- ✅ All unit tests pass
- ✅ All integration tests pass
- ✅ Swagger documentation shows English names
- ✅ Frontend successfully migrated to new API
- ✅ No compilation warnings or errors
- ✅ Database migrations applied successfully to production

---

**Document Version:** 1.0
**Last Updated:** 2026-01-19
**Next Review:** After Phase 1 completion
