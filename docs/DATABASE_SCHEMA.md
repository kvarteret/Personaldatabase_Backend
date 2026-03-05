# Database Schema

Generated from the live MySQL schema created by `../infra` on 2026-03-04. Source of truth for this document is `information_schema` inside the running `kvarteret-mysql` container, with EF Core models used only to explain logical links that are not enforced as foreign keys.

## Enforced ER Diagram

```mermaid
erDiagram
    AspNetRoles {
        int Id PK
        string Name
        string NormalizedName UK
        string ConcurrencyStamp
    }

    AspNetRoleClaims {
        int Id PK
        int RoleId
        string ClaimType
        string ClaimValue
    }

    AspNetUsers {
        int Id PK
        string Name
        datetime LastLogin
        datetime Created
        string UserName
        string NormalizedUserName UK
        string Email
        string NormalizedEmail
        bool EmailConfirmed
        string PasswordHash
        string SecurityStamp
        string ConcurrencyStamp
        string PhoneNumber
        bool PhoneNumberConfirmed
        bool TwoFactorEnabled
        datetime LockoutEnd
        bool LockoutEnabled
        int AccessFailedCount
    }

    AspNetUserClaims {
        int Id PK
        int UserId
        string ClaimType
        string ClaimValue
    }

    AspNetUserLogins {
        string LoginProvider PK
        string ProviderKey PK
        string ProviderDisplayName
        int UserId
    }

    AspNetUserRoles {
        int UserId PK
        int RoleId PK
    }

    AspNetUserTokens {
        int UserId PK
        string LoginProvider PK
        string Name PK
        string Value
    }

    __EFMigrationsHistory {
        string MigrationId PK
        string ProductVersion
    }

    grupper {
        int id PK
        string navn
        string beskrivelse
        bool aktiv
        int aktiv_til_og_med
        int id_overgruppe
        int rabatt_trinn
        datetime opprettet
    }

    grupper_admin_kobling {
        int id_user PK
        int id_gruppe PK
    }

    grupper_kurs_kobling {
        int id_kurs PK
        int id_gruppe PK
    }

    historie {
        int id PK
        int id_personal
        int id_gruppe
        int id_verv
        int semester
        bool signert_kontrakt
        datetime opprettet
    }

    historie_kurs {
        int id PK
        int id_personal
        int id_kurs
        int gjennomfort_dato
        datetime opprettet
    }

    kurs {
        int id PK
        string navn
        string beskrivelse
        datetime opprettet
    }

    nytt_personal {
        int id PK
        datetime opprettet
        string fornavn
        string etternavn
        int brukerkonto
        string epost
        int arb_status
        string kjonn
        datetime fodselsdato
        string gateadresse
        string postnummerid
        string telefon
        string InternKortAccessToken
    }

    paarorende {
        int id PK
        int id_personal
        string navn
        string telefon
        datetime opprettet
    }

    personal {
        int id PK
        datetime opprettet
        string fornavn
        string etternavn
        int brukerkonto
        string epost
        int arb_status
        string kjonn
        datetime fodselsdato
        string gateadresse
        string postnummerid
        string telefon
        string InternKortAccessToken
    }

    personal_bilde {
        int id_personal PK
        string sha1
        string filetype
        datetime opprettet
    }

    personal_fil {
        int id PK
        int id_personal
        int gruppekobling
        string filename
        string filetype
        datetime opprettet
    }

    personal_kort {
        int id PK
        int id_personal
        string kortnummer
        datetime opprettet
    }

    registrering {
        int id PK
        string token
        string epost
        datetime opprettet
    }

    verv {
        int id PK
        string verv
        int id_gruppe
        int pingvinpoeng
        datetime opprettet
    }

    %% Enforced relations (your original enforced ER)
    AspNetRoles ||--o{ AspNetRoleClaims : "Id -> RoleId"
    AspNetUsers ||--o{ AspNetUserClaims : "Id -> UserId"
    AspNetUsers ||--o{ AspNetUserLogins : "Id -> UserId"
    AspNetRoles ||--o{ AspNetUserRoles : "Id -> RoleId"
    AspNetUsers ||--o{ AspNetUserRoles : "Id -> UserId"
    AspNetUsers ||--o{ AspNetUserTokens : "Id -> UserId"
    grupper ||--o{ historie : "id -> id_gruppe"
    personal ||--o{ historie : "id -> id_personal"
    verv ||--o{ historie : "id -> id_verv"
    grupper ||--o{ verv : "id -> id_gruppe"

    %% Logical (not enforced in MySQL) - still useful to show
    grupper ||--o{ grupper : "id -> id_overgruppe"
    AspNetUsers ||--o{ grupper_admin_kobling : "Id -> id_user"
    grupper ||--o{ grupper_admin_kobling : "id -> id_gruppe"
    kurs ||--o{ grupper_kurs_kobling : "id -> id_kurs"
    grupper ||--o{ grupper_kurs_kobling : "id -> id_gruppe"
    personal ||--o{ historie_kurs : "id -> id_personal"
    kurs ||--o{ historie_kurs : "id -> id_kurs"
    personal ||--o{ paarorende : "id -> id_personal"
    AspNetUsers ||--o{ personal : "Id -> brukerkonto"
    AspNetUsers ||--o{ nytt_personal : "Id -> brukerkonto"
    personal ||--|| personal_bilde : "id -> id_personal"
    personal ||--o{ personal_fil : "id -> id_personal"
    grupper ||--o{ personal_fil : "id -> gruppekobling"
    personal ||--o{ personal_kort : "id -> id_personal"
```

## Logical Relations Not Enforced In MySQL

| From | Column | To | Notes |
| --- | --- | --- | --- |
| `grupper` | `id_overgruppe` | `grupper.id` | Self-reference for parent group; column exists but no FK in MySQL |
| `grupper_admin_kobling` | `id_user` | `AspNetUsers.Id` | Join table in code; not enforced as FK |
| `grupper_admin_kobling` | `id_gruppe` | `grupper.id` | Join table in code; not enforced as FK |
| `grupper_kurs_kobling` | `id_kurs` | `kurs.id` | Join table in code; not enforced as FK |
| `grupper_kurs_kobling` | `id_gruppe` | `grupper.id` | Join table in code; not enforced as FK |
| `historie_kurs` | `id_personal` | `personal.id` | Looks like course completion for a person; not enforced as FK |
| `historie_kurs` | `id_kurs` | `kurs.id` | Looks like course completion for a course; not enforced as FK |
| `paarorende` | `id_personal` | `personal.id` | Emergency contact belongs to a person; not enforced as FK |
| `personal` | `brukerkonto` | `AspNetUsers.Id` | Likely optional account link; not enforced as FK |
| `nytt_personal` | `brukerkonto` | `AspNetUsers.Id` | Likely optional account link; not enforced as FK |
| `personal_bilde` | `id_personal` | `personal.id` | One-to-one image row per person by key; not enforced as FK |
| `personal_fil` | `id_personal` | `personal.id` | File belongs to a person; not enforced as FK |
| `personal_fil` | `gruppekobling` | `grupper.id` | Optional group scoping for a file; not enforced as FK |
| `personal_kort` | `id_personal` | `personal.id` | Card belongs to a person; not enforced as FK |

## Tables

### `AspNetRoleClaims`

- `Id`: int, PK, NOT NULL, auto_increment
- `RoleId`: int, INDEX, NOT NULL
- `ClaimType`: longtext, NULL
- `ClaimValue`: longtext, NULL

### `AspNetRoles`

- `Id`: int, PK, NOT NULL, auto_increment
- `Name`: varchar(256), NULL
- `NormalizedName`: varchar(256), UNIQUE, NULL
- `ConcurrencyStamp`: longtext, NULL

### `AspNetUserClaims`

- `Id`: int, PK, NOT NULL, auto_increment
- `UserId`: int, INDEX, NOT NULL
- `ClaimType`: longtext, NULL
- `ClaimValue`: longtext, NULL

### `AspNetUserLogins`

- `LoginProvider`: varchar(255), PK, NOT NULL
- `ProviderKey`: varchar(255), PK, NOT NULL
- `ProviderDisplayName`: longtext, NULL
- `UserId`: int, INDEX, NOT NULL

### `AspNetUserRoles`

- `UserId`: int, PK, NOT NULL
- `RoleId`: int, PK, NOT NULL

### `AspNetUserTokens`

- `UserId`: int, PK, NOT NULL
- `LoginProvider`: varchar(255), PK, NOT NULL
- `Name`: varchar(255), PK, NOT NULL
- `Value`: longtext, NULL

### `AspNetUsers`

- `Id`: int, PK, NOT NULL, auto_increment
- `Name`: varchar(256), NULL
- `LastLogin`: datetime(6), NOT NULL
- `Created`: datetime(6), NOT NULL
- `UserName`: varchar(256), NULL
- `NormalizedUserName`: varchar(256), UNIQUE, NULL
- `Email`: varchar(256), NULL
- `NormalizedEmail`: varchar(256), INDEX, NULL
- `EmailConfirmed`: tinyint(1), NOT NULL
- `PasswordHash`: longtext, NULL
- `SecurityStamp`: longtext, NULL
- `ConcurrencyStamp`: longtext, NULL
- `PhoneNumber`: longtext, NULL
- `PhoneNumberConfirmed`: tinyint(1), NOT NULL
- `TwoFactorEnabled`: tinyint(1), NOT NULL
- `LockoutEnd`: datetime(6), NULL
- `LockoutEnabled`: tinyint(1), NOT NULL
- `AccessFailedCount`: int, NOT NULL

### `__EFMigrationsHistory`

- `MigrationId`: varchar(150), PK, NOT NULL
- `ProductVersion`: varchar(32), NOT NULL

### `grupper`

- `id`: int, PK, NOT NULL, auto_increment
- `navn`: longtext, NULL
- `beskrivelse`: longtext, NULL
- `aktiv`: tinyint(1), NOT NULL
- `aktiv_til_og_med`: int, NOT NULL
- `id_overgruppe`: int, NULL
- `rabatt_trinn`: int, NULL
- `opprettet`: datetime(6), NOT NULL

### `grupper_admin_kobling`

- `id_user`: int, PK, NOT NULL
- `id_gruppe`: int, PK, NOT NULL

### `grupper_kurs_kobling`

- `id_kurs`: int, PK, NOT NULL
- `id_gruppe`: int, PK, NOT NULL

### `historie`

- `id`: int, PK, NOT NULL, auto_increment
- `id_personal`: int, INDEX, NOT NULL
- `id_gruppe`: int, INDEX, NOT NULL
- `id_verv`: int, INDEX, NULL
- `semester`: int, NOT NULL
- `signert_kontrakt`: tinyint(1), NOT NULL
- `opprettet`: datetime(6), NOT NULL

### `historie_kurs`

- `id`: int, PK, NOT NULL, auto_increment
- `id_personal`: int, NOT NULL
- `id_kurs`: int, NOT NULL
- `gjennomfort_dato`: int, NOT NULL
- `opprettet`: datetime(6), NOT NULL

### `kurs`

- `id`: int, PK, NOT NULL, auto_increment
- `navn`: longtext, NULL
- `beskrivelse`: longtext, NULL
- `opprettet`: datetime(6), NOT NULL

### `nytt_personal`

- `id`: int, PK, NOT NULL, auto_increment
- `opprettet`: datetime(6), NOT NULL
- `fornavn`: longtext, NULL
- `etternavn`: longtext, NULL
- `brukerkonto`: int, NULL
- `epost`: longtext, NULL
- `arb_status`: int, NULL
- `kjonn`: longtext, NULL
- `fodselsdato`: datetime(6), NULL
- `gateadresse`: longtext, NULL
- `postnummerid`: longtext, NULL
- `telefon`: longtext, NULL
- `InternKortAccessToken`: longtext, NULL

### `paarorende`

- `id`: int, PK, NOT NULL, auto_increment
- `id_personal`: int, NOT NULL
- `navn`: longtext, NULL
- `telefon`: longtext, NULL
- `opprettet`: datetime(6), NOT NULL

### `personal`

- `id`: int, PK, NOT NULL, auto_increment
- `opprettet`: datetime(6), NOT NULL
- `fornavn`: longtext, NULL
- `etternavn`: longtext, NULL
- `brukerkonto`: int, NULL
- `epost`: longtext, NULL
- `arb_status`: int, NULL
- `kjonn`: longtext, NULL
- `fodselsdato`: datetime(6), NULL
- `gateadresse`: longtext, NULL
- `postnummerid`: longtext, NULL
- `telefon`: longtext, NULL
- `InternKortAccessToken`: longtext, NULL

### `personal_bilde`

- `id_personal`: int, PK, NOT NULL, auto_increment
- `sha1`: longtext, NULL
- `filetype`: longtext, NULL
- `opprettet`: datetime(6), NOT NULL

### `personal_fil`

- `id`: int, PK, NOT NULL, auto_increment
- `id_personal`: int, NOT NULL
- `gruppekobling`: int, NULL
- `filename`: longtext, NULL
- `filetype`: longtext, NULL
- `opprettet`: datetime(6), NOT NULL

### `personal_kort`

- `id`: int, PK, NOT NULL, auto_increment
- `id_personal`: int, NOT NULL
- `kortnummer`: longtext, NULL
- `opprettet`: datetime(6), NOT NULL

### `registrering`

- `id`: int, PK, NOT NULL, auto_increment
- `token`: longtext, NULL
- `epost`: longtext, NULL
- `opprettet`: datetime(6), NOT NULL

### `verv`

- `id`: int, PK, NOT NULL, auto_increment
- `verv`: longtext, NULL
- `id_gruppe`: int, INDEX, NOT NULL
- `pingvinpoeng`: int, NOT NULL
- `opprettet`: datetime(6), NOT NULL
