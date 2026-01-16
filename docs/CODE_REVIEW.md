# Code Review Report
# Kvarteret Personnel Database Backend

> **Review Date:** January 2026
> **Framework:** ASP.NET Core 8.0
> **Reviewer:** Automated Code Analysis
> **Focus Areas:** Security, Performance, Code Quality, Error Handling

---

## Executive Summary

This code review identifies **42 distinct issues** across the codebase, ranging from **CRITICAL security vulnerabilities** to **LOW priority** code quality improvements. The application is functional but requires immediate attention to security issues before production deployment.

### Severity Breakdown

| Priority | Count | Description |
|----------|-------|-------------|
| **CRITICAL** | 7 | Security vulnerabilities, data exposure |
| **HIGH** | 11 | Performance issues, major code quality problems |
| **MEDIUM** | 15 | Best practice violations, maintainability concerns |
| **LOW** | 9 | Minor improvements, consistency issues |

### Top 10 Most Critical Findings

1. **CRITICAL**: Plaintext secrets in appsettings.json (Database password, API keys)
2. **CRITICAL**: User enumeration vulnerabilities (Multiple endpoints)
3. **CRITICAL**: Weak password requirements (6 chars, no complexity)
4. **CRITICAL**: HTTPS validation disabled in JWT bearer options
5. **CRITICAL**: Insecure random number generation for access tokens
6. **HIGH**: N+1 query problems throughout codebase
7. **HIGH**: No rate limiting on authentication endpoints
8. **HIGH**: Manual cascade deletes instead of EF Core configuration
9. **HIGH**: Search algorithm loads entire tables into memory
10. **HIGH**: Dead code marked [Obsolete] not removed

---

## CRITICAL Priority Issues

### 1. Plaintext Secrets in Configuration Files

**Severity:** CRITICAL
**Category:** Security
**Files:** `appsettings.json:7, 13, 14, 17, 29`

**Issue:**
All sensitive credentials are stored in plaintext in the repository:

```json
{
  "Email": {
    "Password": "PASSWORD"  // Line 7 - Gmail password in plaintext
  },
  "ConnectionStrings": {
    "KvarteretConnection": "...pwd=password...",  // Line 13 - DB password
    "AzureBlobStorage": "...AccountKey=ACCOUNT_KEY..."  // Line 14 - Azure key
  },
  "Keys": {
    "AzureBlobStorage": "ACCESS_KEY"  // Line 17 - Azure access key
  },
  "Tokens": {
    "Key": "FooBarQuuxIsTheStandardTypeOfStringWeUse12345"  // Line 29 - Weak JWT key
  }
}
```

**Impact:**
- Anyone with repository access can steal credentials
- Compromised credentials give access to database, email, and cloud storage
- JWT signing key exposure allows token forgery

**Recommendation:**

**1. Use Environment Variables:**

```csharp
// Program.cs - Replace configuration loading
var builder = WebApplication.CreateBuilder(args);

// Load from environment variables
var connectionString = Environment.GetEnvironmentVariable("KVARTERET_DB_CONNECTION")
    ?? builder.Configuration.GetConnectionString("KvarteretConnection");

builder.Services.AddDbContext<KvarteretDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion("8.0")));

// JWT configuration from environment
var jwtKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY")
    ?? builder.Configuration["Tokens:Key"];

builder.Services.Configure<Tokens>(options =>
{
    options.Key = jwtKey;
    options.Issuer = builder.Configuration["Tokens:Issuer"];
    options.Audience = builder.Configuration["Tokens:Audience"];
    // ...
});
```

**2. Use Azure Key Vault (Production):**

```csharp
// Add NuGet package: Azure.Extensions.AspNetCore.Configuration.Secrets

var keyVaultEndpoint = new Uri(Environment.GetEnvironmentVariable("VaultUri"));
builder.Configuration.AddAzureKeyVault(keyVaultEndpoint, new DefaultAzureCredential());

// Secrets automatically loaded from Key Vault
// Access like: builder.Configuration["JwtSecretKey"]
```

**3. Update appsettings.json:**

```json
{
  "ConnectionStrings": {
    "KvarteretConnection": "REPLACE_WITH_ENVIRONMENT_VARIABLE"
  },
  "Tokens": {
    "Key": "REPLACE_WITH_ENVIRONMENT_VARIABLE",
    "Issuer": "https://api.kvarteret.no/api",
    "Audience": "https://intern.kvarteret.no"
  }
}
```

**4. Add .gitignore entries:**

```gitignore
appsettings.Production.json
appsettings.*.json
!appsettings.json
!appsettings.Development.json
*.secrets.json
```

---

### 2. User Enumeration Vulnerabilities

**Severity:** CRITICAL
**Category:** Security
**Files:** `AccountController.cs:62, 229, 264`, `DigitalInternkortController.cs:64-66`

**Issue:**
Multiple endpoints return different error messages for existing vs. non-existing users, allowing attackers to enumerate valid usernames and emails.

**AccountController.cs:62:**
```csharp
var user = await _userService.GetUserByUsername(model.Username);

if (user == null) return BadRequest("Username does not exist.");  // LEAKS INFO
```

**AccountController.cs:229 (ForgotPassword):**
```csharp
var user = await _userManager.FindByNameAsync(model.Username);

if (user == null)
{
    return NotFound();  // Different response = user doesn't exist
}
```

**AccountController.cs:264 (ResetPassword):**
```csharp
var user = await _userManager.FindByNameAsync(model.Username);
if (user == null)
{
    return NotFound();  // Same issue
}
```

**DigitalInternkortController.cs:64-66:**
```csharp
if (personal.Count == 0)
{
    // Comment acknowledges the vulnerability but doesn't fix it
    return BadRequest("Email not found, contact your group leader to correct it.");
    // return Ok(); // Correct fix is commented out
}
```

**Impact:**
- Attackers can enumerate valid usernames/emails
- Enables targeted phishing campaigns
- Violates OWASP Top 10 (A07:2021 - Identification and Authentication Failures)

**Recommendation:**

```csharp
// AccountController.cs - CreateToken
[HttpPost]
[ValidateModel]
[AllowAnonymous]
public async Task<IActionResult> CreateToken([FromBody] LoginModel model)
{
    ApplicationUser user;
    if (model.Username == null)
    {
        if (model.Email == null)
        {
            return BadRequest("Either email or username has to be provided.");
        }
        user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null)
        {
            model.Username = user.UserName;
        }
    }
    else
    {
        user = await _userService.GetUserByUsername(model.Username);
    }

    // FIXED: Return same error message regardless of user existence
    if (user == null || model.RefreshToken == null &&
        _userService.VerifyHashedPassword(user, model.Password) != PasswordVerificationResult.Success)
    {
        // Log failed attempt
        _logger.LogWarning("Failed login attempt for username: {Username}", model.Username);

        // Generic error message
        return BadRequest("Invalid username or password.");
    }

    // ... rest of method
}

// AccountController.cs - ForgotPassword
[HttpPost]
[ValidateModel]
[AllowAnonymous]
public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordModel model)
{
    var user = await _userManager.FindByNameAsync(model.Username);

    // FIXED: Always return success, send email only if user exists
    if (user != null)
    {
        var code = await _userManager.GeneratePasswordResetTokenAsync(user);
        var body = $"""
                   Click the link to reset password:
                   <br><a href='https://personal.kvarteret.no/#/reset-passord?username={user.UserName}&kode={code}'>Reset Password</a>
                   """;
        await _emailSender.SendEmailAsync(user.Email, "Reset Password", body);
    }

    // Same response regardless of user existence
    return Ok(new { message = "If an account with that username exists, a password reset email has been sent." });
}

// AccountController.cs - ResetPassword
[HttpPost]
[ValidateModel]
[AllowAnonymous]
public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordModel model)
{
    var user = await _userManager.FindByNameAsync(model.Username);
    if (user == null)
    {
        // FIXED: Return same error as validation failure
        return BadRequest("Invalid reset token or username.");
    }

    var result = await _userManager.ResetPasswordAsync(user, model.Code, model.Password);
    if (result.Succeeded)
    {
        return Ok();
    }

    // Same error message
    return BadRequest("Invalid reset token or username.");
}

// DigitalInternkortController.cs - RequestAccessTokenOnEmail
[HttpPost]
public async Task<IActionResult> RequestAccessTokenOnEmail([FromBody] DigitalInternKortRequest req)
{
    if (string.IsNullOrEmpty(req.Email))
    {
        return BadRequest("Email is required.");
    }

    var personal = await _context.personal.Where(p => p.epost == req.Email).ToListAsync();

    if (personal.Count > 1)
    {
        return BadRequest("Multiple users with the same email, please contact your group leader to correct it.");
    }

    // FIXED: Same response regardless of email existence
    if (personal.Count == 1)
    {
        var person = personal[0];
        if (person.InternKortAccessToken == null)
        {
            var randomAccessToken = RandomString(32);
            person.InternKortAccessToken = randomAccessToken;
            await _context.SaveChangesAsync();
        }

        var accessToken = person.InternKortAccessToken;
        var body = $"""
                    Your digital intern certificate is ready...
                    <a href='https://internbevis.kvarteret.no/?accessToken={accessToken}'>Access Certificate</a>
                    """;
        await _emailSender.SendEmailAsync(req.Email, "Kvarteret Internkort", body);
    }

    // Always return success
    return Ok(new { message = "If an account with that email exists, an access link has been sent." });
}
```

---

### 3. Weak Password Requirements

**Severity:** CRITICAL
**Category:** Security
**File:** `Program.cs:35-41`

**Issue:**
Password policy is extremely weak:

```csharp
config.Password.RequireDigit = true;
config.Password.RequiredLength = 6;           // Too short
config.Password.RequiredUniqueChars = 1;      // Too low
config.Password.RequireLowercase = false;     // Should be true
config.Password.RequireNonAlphanumeric = false; // Should be true
config.Password.RequireUppercase = false;     // Should be true
```

**Impact:**
- Passwords like "123456", "password1" are accepted
- Vulnerable to dictionary attacks and brute force
- NIST guidelines recommend minimum 8 characters

**Recommendation:**

```csharp
// Program.cs - Identity configuration
builder.Services.AddIdentity<ApplicationUser, ApplicationRole>(config => {
    config.SignIn.RequireConfirmedEmail = false;
    config.User.RequireUniqueEmail = true;

    // IMPROVED: Strong password policy
    config.Password.RequireDigit = true;
    config.Password.RequiredLength = 12;        // NIST minimum for user-generated
    config.Password.RequiredUniqueChars = 4;    // Prevent repeated characters
    config.Password.RequireLowercase = true;    // Require mixed case
    config.Password.RequireNonAlphanumeric = true; // Require special chars
    config.Password.RequireUppercase = true;    // Require uppercase

    // Account lockout settings (already good, but documenting)
    config.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    config.Lockout.MaxFailedAccessAttempts = 5;
    config.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<KvarteretDbContext>()
.AddDefaultTokenProviders();
```

**Additional Recommendation:** Implement password strength meter on frontend using libraries like `zxcvbn`.

---

### 4. HTTPS Validation Disabled

**Severity:** CRITICAL
**Category:** Security
**File:** `Program.cs:52`

**Issue:**
HTTPS metadata validation is disabled in JWT configuration:

```csharp
.AddJwtBearer(options => {
    options.SaveToken = true;
    options.RequireHttpsMetadata = false;  // DANGEROUS: Allows HTTP in production
    options.TokenValidationParameters = new TokenValidationParameters()
    {
        // ...
    };
});
```

**Impact:**
- Tokens can be intercepted over unencrypted HTTP
- Man-in-the-middle attacks possible
- Violates security best practices

**Recommendation:**

```csharp
// Program.cs - JWT Configuration
.AddJwtBearer(options => {
    options.SaveToken = true;

    // FIXED: Only disable HTTPS in development
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();

    options.TokenValidationParameters = new TokenValidationParameters()
    {
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Tokens:Key"])
        ),
        NameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier",
        ValidateIssuer = true,
        ValidIssuers = new List<string>()
        {
            builder.Configuration["Tokens:Issuer"],
        },
        ValidateAudience = true,
        ValidAudiences = new List<string>()
        {
            builder.Configuration["Tokens:Audience"],
        },
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
    };

    // Add event handlers for better logging
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            logger.LogWarning("JWT authentication failed: {Exception}", context.Exception.Message);
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            logger.LogInformation("JWT token validated for user: {User}",
                context.Principal?.Identity?.Name);
            return Task.CompletedTask;
        }
    };
});
```

---

### 5. Insecure Random Number Generation

**Severity:** CRITICAL
**Category:** Security
**File:** `DigitalInternkortController.cs:164-170`

**Issue:**
Access tokens for digital certificates use `Random()` which is NOT cryptographically secure:

```csharp
private static string RandomString(int length)
{
    var random = new Random();  // NOT CRYPTOGRAPHICALLY SECURE
    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    return new string(Enumerable.Repeat(chars, length)
        .Select(s => s[random.Next(s.Length)]).ToArray());
}
```

**Impact:**
- Tokens are predictable with sufficient sampling
- Attackers could potentially guess valid tokens
- Compromises security of digital certificate system

**Recommendation:**

```csharp
// DigitalInternkortController.cs
using System.Security.Cryptography;

private static string GenerateSecureRandomString(int length)
{
    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    var randomBytes = new byte[length];

    using (var rng = RandomNumberGenerator.Create())
    {
        rng.GetBytes(randomBytes);
    }

    var result = new char[length];
    for (int i = 0; i < length; i++)
    {
        result[i] = chars[randomBytes[i] % chars.Length];
    }

    return new string(result);
}

// Even better: Use Base64 encoding of random bytes
private static string GenerateSecureToken(int byteLength = 32)
{
    var randomBytes = new byte[byteLength];
    using (var rng = RandomNumberGenerator.Create())
    {
        rng.GetBytes(randomBytes);
    }

    // URL-safe Base64 encoding
    return Convert.ToBase64String(randomBytes)
        .Replace("+", "-")
        .Replace("/", "_")
        .TrimEnd('=');
}

// Usage in RequestAccessTokenOnEmail:
if (person.InternKortAccessToken == null)
{
    var randomAccessToken = GenerateSecureToken(32); // 256-bit security
    person.InternKortAccessToken = randomAccessToken;
    await _context.SaveChangesAsync();
}
```

---

### 6. No Rate Limiting on Authentication Endpoints

**Severity:** CRITICAL
**Category:** Security
**Files:** `AccountController.cs`, `DigitalInternkortController.cs`

**Issue:**
No rate limiting on critical endpoints:
- `/api/account/createtoken` - Token generation
- `/api/account/login` - Login
- `/api/account/forgotpassword` - Password reset
- `/api/digitalinternkort/requestaccesstokenonemail` - Access token email

**Impact:**
- Brute force attacks possible
- Credential stuffing attacks
- Email bombing via password reset spam
- DoS by resource exhaustion

**Recommendation:**

**1. Install AspNetCoreRateLimit:**
```bash
dotnet add package AspNetCoreRateLimit
```

**2. Configure Rate Limiting:**

```csharp
// Program.cs
using AspNetCoreRateLimit;

// Add configuration
builder.Services.AddMemoryCache();
builder.Services.Configure<IpRateLimitOptions>(builder.Configuration.GetSection("IpRateLimit"));
builder.Services.AddInMemoryRateLimiting();
builder.Services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();

var app = builder.Build();

// Add middleware BEFORE authentication
app.UseIpRateLimiting();
app.UseAuthentication();
app.UseAuthorization();
```

**3. Add to appsettings.json:**

```json
{
  "IpRateLimit": {
    "EnableEndpointRateLimiting": true,
    "StackBlockedRequests": false,
    "HttpStatusCode": 429,
    "IpWhitelist": [],
    "EndpointWhitelist": [
      "get:/api/version",
      "get:/api/debug/ping"
    ],
    "GeneralRules": [
      {
        "Endpoint": "*",
        "Period": "1m",
        "Limit": 60
      },
      {
        "Endpoint": "post:/api/account/*",
        "Period": "1m",
        "Limit": 5
      },
      {
        "Endpoint": "post:/api/digitalinternkort/requestaccesstokenonemail",
        "Period": "15m",
        "Limit": 3
      }
    ]
  }
}
```

**4. Alternative: Custom Middleware:**

```csharp
// Middleware/RateLimitMiddleware.cs
public class RateLimitMiddleware
{
    private static readonly Dictionary<string, (DateTime, int)> _requests = new();
    private readonly RequestDelegate _next;
    private readonly int _limit;
    private readonly TimeSpan _period;

    public RateLimitMiddleware(RequestDelegate next, int limit = 5, int periodMinutes = 1)
    {
        _next = next;
        _limit = limit;
        _period = TimeSpan.FromMinutes(periodMinutes);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var endpoint = context.Request.Path.ToString();
        var key = $"{ipAddress}:{endpoint}";

        lock (_requests)
        {
            if (_requests.TryGetValue(key, out var entry))
            {
                var (firstRequest, count) = entry;

                if (DateTime.UtcNow - firstRequest < _period)
                {
                    if (count >= _limit)
                    {
                        context.Response.StatusCode = 429;
                        context.Response.Headers["Retry-After"] = _period.TotalSeconds.ToString();
                        await context.Response.WriteAsync("Rate limit exceeded. Try again later.");
                        return;
                    }

                    _requests[key] = (firstRequest, count + 1);
                }
                else
                {
                    _requests[key] = (DateTime.UtcNow, 1);
                }
            }
            else
            {
                _requests[key] = (DateTime.UtcNow, 1);
            }
        }

        await _next(context);
    }
}

// Program.cs
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/api/account") ||
               context.Request.Path.StartsWithSegments("/api/digitalinternkort"),
    appBuilder => appBuilder.UseMiddleware<RateLimitMiddleware>(5, 1) // 5 requests per minute
);
```

---

### 7. DateTime.Now Instead of DateTime.UtcNow

**Severity:** CRITICAL (for distributed systems)
**Category:** Bug / Time Handling
**Files:** `UserService.cs:96, 119`, `DigitalInternkortController.cs:156`, `AccountController.cs:162`

**Issue:**
Using `DateTime.Now` causes timezone-related bugs:

```csharp
// UserService.cs:96
expires: DateTime.Now.AddMinutes(_tokens.AccessExpiration),

// UserService.cs:119
expires: DateTime.Now.AddMinutes(_tokens.RefreshExpiration),

// DigitalInternkortController.cs:156
GyldigTil = DateTime.Now + TimeSpan.FromDays(7),

// AccountController.cs:162
user.LastLogin = DateTime.Now;
```

**Impact:**
- Token expiration incorrect if server and client in different timezones
- Database stores local time instead of UTC
- Inconsistent behavior across deployments
- Daylight saving time bugs

**Recommendation:**

```csharp
// UserService.cs - FIXED
var accessToken = new JwtSecurityToken(
    issuer: _tokens.Issuer,
    audience: _tokens.Audience,
    claims: accessClaims,
    expires: DateTime.UtcNow.AddMinutes(_tokens.AccessExpiration), // FIXED
    signingCredentials: creds
);

var refreshToken = new JwtSecurityToken(
    issuer: _tokens.Issuer,
    audience: _tokens.Audience,
    claims: accessClaims,
    expires: DateTime.UtcNow.AddMinutes(_tokens.RefreshExpiration), // FIXED
    signingCredentials: creds
);

// DigitalInternkortController.cs - FIXED
return new InternKortInformation
{
    // ... other properties
    GyldigTil = DateTime.UtcNow.AddDays(7), // FIXED
    // ...
};

// AccountController.cs - FIXED
user.LastLogin = DateTime.UtcNow; // FIXED
await _userManager.UpdateAsync(user);

// PersonalAbstract.cs - Entity model
public class PersonalAbstract : KvarteretModel
{
    // Ensure database column is UTC
    [Column(TypeName = "datetime")]
    public DateTime? fodselsdato { get; set; }
}

// For display to users, convert to local time in frontend or use DateTimeOffset
```

**Global Fix:** Update all `DateTime.Now` to `DateTime.UtcNow` throughout codebase.

---

## HIGH Priority Issues

### 8. N+1 Query Problems

**Severity:** HIGH
**Category:** Performance
**Files:** `PersonalController.cs:294-308`, `SearchController.cs:114-124, 158-162`, `PersonalFilController.cs:304-317`

**Issue:**
Multiple instances of N+1 query pattern where database is queried once per iteration instead of using eager loading or single queries.

**PersonalController.cs:294-308:**
```csharp
private HistorieListItemForPersonal GetForPersonModel(Historie historie)
{
    var gruppe = _context.grupper.Find(historie.id_gruppe);  // N+1: Called for each historie
    var verv = historie.id_verv != null ? _context.verv.Find(historie.id_verv) : null; // N+1

    return new HistorieListItemForPersonal(
        historie.id,
        gruppe.id,
        gruppe.navn,
        verv?.id,
        verv?.verv,
        0,
        SemesterUtils.GetSemesterString(historie.semester),
        historie.signert_kontrakt
    );
}
```

**SearchController.cs:114-124:**
```csharp
if (onlyCurrent)
{
    historie = _context.historie.Where(entity =>
            ids.Contains(entity.id_personal) &&
            entity.semester == SemesterUtils.GetCurrentSemester(null))
        .ToList();  // Loads entire table into memory
}
```

**PersonalFilController.cs:304-317:**
```csharp
private bool DB_Contains(int userId, string filename, string filetype)
{
    var result = false;
    foreach (var fil in _dbSet)  // Iterates through ENTIRE table
    {
        if (fil.id_personal == userId && fil.filename == filename && fil.filetype == filetype)
        {
            result = true;
            break;
        }
    }
    return result;
}
```

**Impact:**
- Exponential increase in database queries with data growth
- Severe performance degradation
- Database connection pool exhaustion
- Poor user experience with slow response times

**Recommendation:**

**PersonalController.cs - FIXED:**
```csharp
[HttpGet("{id:int}")]
[Authorize]
public async Task<List<HistorieListItemForPersonal>> GetAllGrupper(int id)
{
    var historie = await _context.historie
        .Where(entity => entity.id_personal == id)
        .Include(h => h.gruppe)      // FIXED: Eager load relationships
        .Include(h => h.verv)         // FIXED: Eager load relationships
        .OrderByDescending(x => x.semester)
        .ToListAsync();

    var result = new List<Historie>();
    var seenGroups = new HashSet<int>();

    foreach (var record in historie)
    {
        if (!seenGroups.Contains(record.id_gruppe))
        {
            seenGroups.Add(record.id_gruppe);
            result.Add(record);
        }
    }

    // No more database calls in this method
    return result.Select(h => new HistorieListItemForPersonal(
        h.id,
        h.gruppe.id,
        h.gruppe.navn,
        h.verv?.id,
        h.verv?.verv,
        0,
        SemesterUtils.GetSemesterString(h.semester),
        h.signert_kontrakt
    )).ToList();
}
```

**SearchController.cs - FIXED:**
```csharp
private HashSet<int> GetInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
{
    // FIXED: Use database-side filtering instead of loading into memory
    var query = _context.historie
        .Where(entity => ids.Contains(entity.id_personal));

    if (onlyCurrent)
    {
        var currentSemester = SemesterUtils.GetCurrentSemester(null);
        query = query.Where(entity => entity.semester == currentSemester);
    }

    var juncts = new List<HashSet<int>>();

    foreach (var gruppeId in list.ids)
    {
        // FIXED: Execute query per group (still not perfect but better)
        var filtered = await query
            .Where(h => h.id_gruppe == gruppeId)
            .Select(h => h.id_personal)
            .ToHashSetAsync();

        juncts.Add(filtered);
    }

    // Apply conjunction/disjunction logic
    var result = juncts[0];
    for (var i = 1; i < juncts.Count; i++)
    {
        if (list.conjunction)
        {
            result.IntersectWith(juncts[i]);
        }
        else
        {
            result.UnionWith(juncts[i]);
        }
    }

    return new HashSet<int>(result.Intersect(ids));
}
```

**PersonalFilController.cs - FIXED:**
```csharp
private async Task<bool> DB_ContainsAsync(int userId, string filename, string filetype)
{
    // FIXED: Use LINQ query instead of iterating
    return await _dbSet.AnyAsync(fil =>
        fil.id_personal == userId &&
        fil.filename == filename &&
        fil.filetype == filetype
    );
}
```

---

### 9. Manual Cascade Deletes

**Severity:** HIGH
**Category:** Code Quality / Data Integrity
**File:** `PersonalController.cs:207-257`

**Issue:**
Cascade deletes are performed manually instead of being configured in EF Core, leading to verbose, error-prone code:

```csharp
[HttpGet("{id:int}")]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
public async Task<IActionResult> Remove(int id)
{
    var entity = Get(id);
    if (entity == null) return NotFound(EntityDoesNotExist);

    // Manual cascade delete for 6 related entities
    var historieKurs = await _context.historie_kurs.Where(x => x.id_personal == id).ToListAsync();
    if (historieKurs.Any())
    {
        _context.historie_kurs.RemoveRange(historieKurs);
    }

    var historie = await _context.historie.Where(x => x.id_personal == id).ToListAsync();
    if (historie.Any())
    {
        _context.historie.RemoveRange(historie);
    }

    // ... 4 more similar blocks (personalKort, personalFil, personalBilde, paarorende)

    await _context.SaveChangesAsync();

    _dbSet.Remove(entity);
    var result = await _context.SaveChangesAsync();
    if (result == 0) return BadRequest(UnknownError);

    return Ok();
}
```

**Impact:**
- 50+ lines of code for simple delete operation
- Risk of forgetting to delete related entities
- Two database round-trips (delete relations, then parent)
- Inconsistent behavior if new relationships added

**Recommendation:**

**1. Configure Cascade Delete in DbContext:**

```csharp
// Data/KvarteretDBContext.cs
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);

    // Configure Asp Net Identity Tables
    builder.Entity<ApplicationUser>().Property(p => p.Id).UseMySqlIdentityColumn();
    builder.Entity<ApplicationUser>().Property(u => u.UserName).HasMaxLength(256);
    builder.Entity<ApplicationUser>().Property(u => u.Email).HasMaxLength(256);

    // FIXED: Configure cascade deletes
    builder.Entity<Personal>()
        .HasMany<Historie>(h => h.historie)
        .WithOne()
        .HasForeignKey(h => h.id_personal)
        .OnDelete(DeleteBehavior.Cascade); // Auto-delete historie when personal deleted

    builder.Entity<Personal>()
        .HasMany<Historie_Kurs>()
        .WithOne()
        .HasForeignKey(hk => hk.id_personal)
        .OnDelete(DeleteBehavior.Cascade); // Auto-delete historie_kurs

    builder.Entity<Personal>()
        .HasMany<Paarorende>()
        .WithOne()
        .HasForeignKey(p => p.id_personal)
        .OnDelete(DeleteBehavior.Cascade); // Auto-delete paarorende

    builder.Entity<Personal>()
        .HasMany<PersonalFil>()
        .WithOne()
        .HasForeignKey(pf => pf.id_personal)
        .OnDelete(DeleteBehavior.Cascade); // Auto-delete files

    builder.Entity<Personal>()
        .HasOne<Personal_Bilde>()
        .WithOne()
        .HasForeignKey<Personal_Bilde>(pb => pb.id_personal)
        .OnDelete(DeleteBehavior.Cascade); // Auto-delete photo

    builder.Entity<Personal>()
        .HasMany<Personal_Kort>()
        .WithOne()
        .HasForeignKey(pk => pk.id_personal)
        .OnDelete(DeleteBehavior.Cascade); // Auto-delete cards

    // Configure other relationships
    builder.Entity<Historie>()
        .HasOne<Grupper>(h => h.gruppe)
        .WithMany()
        .HasForeignKey(h => h.id_gruppe)
        .OnDelete(DeleteBehavior.Restrict); // Prevent deleting group with history

    builder.Entity<Historie>()
        .HasOne<Verv>(h => h.verv)
        .WithMany()
        .HasForeignKey(h => h.id_verv)
        .OnDelete(DeleteBehavior.SetNull); // Nullify verv if deleted

    // Composite keys
    builder.Entity<Grupper_Admin_Kobling>().HasKey(k => new { k.id_user, k.id_gruppe });
    builder.Entity<Grupper_Kurs_Kobling>().HasKey(k => new { k.id_kurs, k.id_gruppe });
    builder.Entity<Personal_Bilde>().HasKey(k => new { k.id_personal });
}
```

**2. Simplified Controller:**

```csharp
// PersonalController.cs - SIMPLIFIED
[HttpGet("{id:int}")]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
public async Task<IActionResult> Remove(int id)
{
    var entity = await _dbSet.FindAsync(id);

    if (entity == null) return NotFound(EntityDoesNotExist);

    // FIXED: One line - EF Core handles cascade delete
    _dbSet.Remove(entity);

    try
    {
        var result = await _context.SaveChangesAsync();
        if (result == 0) return BadRequest(UnknownError);

        return Ok();
    }
    catch (DbUpdateException ex)
    {
        _logger.LogError(ex, "Failed to delete personal with id {Id}", id);
        return BadRequest("Unable to delete personal. They may have references that cannot be removed.");
    }
}
```

**3. Create Migration:**

```bash
dotnet ef migrations add ConfigureCascadeDeletes --context KvarteretDbContext
dotnet ef database update --context KvarteretDbContext
```

---

### 10. Dead Code (Obsolete Methods Not Removed)

**Severity:** HIGH
**Category:** Code Quality / Security
**File:** `PersonalController.cs:56-161`

**Issue:**
Five methods marked `[Obsolete]` with message "Was never used, and should be removed" are still in production code:

```csharp
[Obsolete("Was never used, and should be removed")]
[HttpPost]
public async Task<IActionResult> AddRegistrering([FromBody] string[] eposter) { ... }

[Obsolete("Was never used, and should be removed")]
private async Task SendRegistreringMailAsync(Registrering r) { ... }

[Obsolete("Was never used, and should be removed")]
[HttpPost]
public async Task<IActionResult> NyFrivillig([FromQuery(Name = "token")] string token, [FromBody] NyttPersonal personal) { ... }

[Obsolete("Was never used, and should be removed")]
[HttpGet]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
public async Task<List<NyttPersonal>> GetAllNyFrivillig() { ... }

[Obsolete("Was never used, and should be removed")]
[HttpDelete("{id:int}")]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
public async Task<IActionResult> SlettNyFrivillig(int id) { ... }
```

**Impact:**
- Increases attack surface (105 lines of unused code)
- Confuses developers
- May have undiscovered vulnerabilities
- Increases maintenance burden

**Recommendation:**

**1. Remove Obsolete Methods:**

```csharp
// PersonalController.cs - DELETE lines 56-161
// These methods should be completely removed
```

**2. Remove Related Entity:**

```csharp
// Models/DatabaseModels/NyttPersonal.cs - DELETE entire file if only used by these methods

// Data/KvarteretDBContext.cs - REMOVE line 18:
// public DbSet<NyttPersonal> nytt_personal { get; set; }

// Models/DatabaseModels/Registrering.cs - DELETE entire file if only used by these methods

// Data/KvarteretDBContext.cs - REMOVE line 23:
// public DbSet<Registrering> registrering { get; set; }
```

**3. Create Migration:**

```bash
# If entities are removed from DbContext
dotnet ef migrations add RemoveObsoleteEntities --context KvarteretDbContext
dotnet ef database update --context KvarteretDbContext
```

**4. Backup Data First (if entities exist in database):**

```sql
-- Before running migration, backup data in case it's needed
CREATE TABLE nytt_personal_backup AS SELECT * FROM nytt_personal;
CREATE TABLE registrering_backup AS SELECT * FROM registrering;
```

---

### 11. Synchronous Operations in Async Context

**Severity:** HIGH
**Category:** Performance
**Files:** `PersonalController.cs:186`, `PersonalFilController.cs:76, 106, 128`, `HasGroupAuthorityHandler.cs:34`

**Issue:**
Blocking synchronous operations used in async endpoints, causing thread pool starvation:

**PersonalController.cs:186:**
```csharp
[HttpGet("{id:int}")]
[Authorize]
public Personal Get(int id) => _dbSet.Find(id);  // Blocking Find() instead of FindAsync()
```

**PersonalFilController.cs:76, 106, 128:**
```csharp
var fil = _dbSet.Find(id);  // Blocking - called from async methods
```

**HasGroupAuthorityHandler.cs:34:**
```csharp
var isAdminOfGroup = _context.grupper_admin_kobling.Find(requirement.userId, requirement.gruppeId) != null;
```

**Impact:**
- Thread pool exhaustion under load
- Reduced scalability
- Deadlock potential
- Violates async/await best practices

**Recommendation:**

**PersonalController.cs - FIXED:**
```csharp
[HttpGet("{id:int}")]
[Authorize]
public async Task<ActionResult<Personal>> Get(int id)
{
    var entity = await _dbSet.FindAsync(id); // FIXED: Async

    if (entity == null)
    {
        return NotFound(EntityDoesNotExist);
    }

    return entity;
}
```

**PersonalFilController.cs - FIXED:**
```csharp
[HttpPost("{id:int}")]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
public async Task<IActionResult> Replace(int id)
{
    var file = HttpContext.Request.Form.Files[0];
    var fil = await _dbSet.FindAsync(id); // FIXED: Async

    if (fil != null)
    {
        if (fil.gruppekobling.HasValue)
        {
            var id_gruppe = fil.gruppekobling ?? default(int);
            if (!User.IsInRole(AuthConstants.Admin) && !await GroupAdminIsAuthorized(id_gruppe))
            {
                return Forbidden();
            }
        }

        return await PerformReplacement(fil, file);
    }

    return NotFound(EntityDoesNotExist);
}
```

**HasGroupAuthorityHandler.cs - FIXED:**
```csharp
protected override async Task HandleRequirementAsync(
    AuthorizationHandlerContext context,
    GruppeadminRequirement requirement)
{
    if (context.User == null)
    {
        return;
    }

    if (context.User.IsInRole(AuthConstants.Admin))
    {
        context.Succeed(requirement);
        return;
    }

    if (context.User.IsInRole(AuthConstants.Gruppeadmin))
    {
        // FIXED: Use FindAsync
        var kobling = await _context.grupper_admin_kobling
            .FindAsync(requirement.userId, requirement.gruppeId);

        if (kobling != null)
        {
            context.Succeed(requirement);
        }
    }
}
```

---

### 12. Search Algorithm Loads Entire Tables

**Severity:** HIGH
**Category:** Performance
**File:** `SearchController.cs:42-106`

**Issue:**
Search functionality loads entire `historie` and `historie_kurs` tables into memory for filtering:

```csharp
private HashSet<int> GetInkluderGrupperIds(FilterList list, HashSet<int> ids, bool onlyCurrent)
{
    // ...
    if (onlyCurrent)
    {
        historie = _context.historie.Where(entity =>
                ids.Contains(entity.id_personal) &&
                entity.semester == SemesterUtils.GetCurrentSemester(null))
            .ToList();  // Loads all matching rows into memory
    }
    else
    {
        historie = _context.historie
            .Where(entity => ids.Contains(entity.id_personal))
            .ToList();  // Could be thousands of rows
    }

    // Then filters in memory with nested loops
    foreach (var gruppe in list.ids)
    {
        var filtered = new HashSet<int>();
        foreach (var record in historie)  // O(n*m) complexity
        {
            if (record.id_gruppe == gruppe)
            {
                filtered.Add(record.id_personal);
            }
        }
        juncts.Add(filtered);
    }
}
```

**Impact:**
- Memory exhaustion with large datasets
- Slow response times
- Inefficient O(n*m) algorithm
- Database can filter much faster than application

**Recommendation:**

**Complete Rewrite Using Database-Side Filtering:**

```csharp
// SearchController.cs - COMPLETELY REWRITTEN
[HttpPost]
[Authorize]
public async Task<List<PersonalListItemModel>> GetSearchResults([FromBody] AdvancedSearch query)
{
    _logger.LogInformation("Searching for personal with query: {@Query}", query);

    // Start with base query
    var personalQuery = _context.personal.AsQueryable();

    // Filter by birth date (database-side)
    if (query.fodselFor.HasValue)
    {
        personalQuery = personalQuery.Where(p => p.fodselsdato < query.fodselFor);
    }
    if (query.fodselEtter.HasValue)
    {
        personalQuery = personalQuery.Where(p => p.fodselsdato > query.fodselEtter);
    }

    // Filter by groups (database-side)
    if (query.inkluderGrupper != null && query.inkluderGrupper.ids.Count > 0)
    {
        personalQuery = ApplyGroupFilter(personalQuery, query.inkluderGrupper, false);
    }
    if (query.inkluderNaavaerendeGrupper != null && query.inkluderNaavaerendeGrupper.ids.Count > 0)
    {
        personalQuery = ApplyGroupFilter(personalQuery, query.inkluderNaavaerendeGrupper, true);
    }

    // Execute query to get matching personal IDs
    var matchingIds = await personalQuery
        .Select(p => p.id)
        .ToListAsync();

    // Calculate pingvinpoeng (this might still need optimization)
    var pingvinPoeng = await _context.historie
        .Where(h => matchingIds.Contains(h.id_personal) && h.signert_kontrakt)
        .GroupBy(h => h.id_personal)
        .Select(g => new { PersonalId = g.Key, Sum = g.Sum(h => h.verv.pingvinpoeng) })
        .ToDictionaryAsync(x => x.PersonalId, x => x.Sum);

    // Filter by pingvinpoeng range
    if (query.pingvinPoengUnder.HasValue || query.pingvinPoengOver.HasValue)
    {
        matchingIds = matchingIds.Where(id =>
        {
            var points = pingvinPoeng.GetValueOrDefault(id, 0);
            if (query.pingvinPoengUnder.HasValue && points >= query.pingvinPoengUnder.Value)
                return false;
            if (query.pingvinPoengOver.HasValue && points <= query.pingvinPoengOver.Value)
                return false;
            return true;
        }).ToList();
    }

    // Get last semester
    var sisteSemester = await _context.historie
        .Where(h => matchingIds.Contains(h.id_personal))
        .GroupBy(h => h.id_personal)
        .Select(g => new { PersonalId = g.Key, Semester = g.Max(h => h.semester) })
        .ToDictionaryAsync(x => x.PersonalId, x => SemesterUtils.GetSemesterString(x.Semester));

    // Build final result
    var result = await _context.personal
        .Where(p => matchingIds.Contains(p.id))
        .OrderByDescending(x => x.id)
        .Select(x => new PersonalListItemModel(
            x.id,
            x.fornavn,
            x.etternavn,
            pingvinPoeng.GetValueOrDefault(x.id, 0),
            sisteSemester.GetValueOrDefault(x.id),
            x.fodselsdato,
            x.telefon
        ))
        .ToListAsync();

    return result;
}

private IQueryable<Personal> ApplyGroupFilter(
    IQueryable<Personal> query,
    FilterList filter,
    bool onlyCurrent)
{
    if (filter.conjunction)
    {
        // AND logic: Must be in ALL specified groups
        foreach (var gruppeId in filter.ids)
        {
            var currentSemester = onlyCurrent ? SemesterUtils.GetCurrentSemester(null) : (int?)null;

            query = query.Where(p => _context.historie.Any(h =>
                h.id_personal == p.id &&
                h.id_gruppe == gruppeId &&
                (!onlyCurrent || h.semester == currentSemester)
            ));
        }
    }
    else
    {
        // OR logic: Must be in ANY specified group
        var currentSemester = onlyCurrent ? SemesterUtils.GetCurrentSemester(null) : (int?)null;

        query = query.Where(p => _context.historie.Any(h =>
            h.id_personal == p.id &&
            filter.ids.Contains(h.id_gruppe) &&
            (!onlyCurrent || h.semester == currentSemester)
        ));
    }

    return query;
}
```

---

### 13. File Upload Security Issues

**Severity:** HIGH
**Category:** Security
**File:** `PersonalFilController.cs:205-224`

**Issue:**
File upload accepts any file with minimal validation:

```csharp
private async Task<bool> UploadFile(IFormFile file, string directory)
{
    var result = false;
    if (file != null && file.Length > 0)
    {
        var ext = Path.GetExtension(file.FileName);  // No validation
        var filePath = Path.Combine(directory, file.FileName);  // Path traversal risk

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(fileStream);
            result = true;
        }
    }
    // No file content validation, virus scanning, or size limits
    return result;
}
```

**Impact:**
- Arbitrary file upload (executable files, scripts)
- Path traversal attacks (filenames like `../../etc/passwd`)
- No virus/malware scanning
- Potential code execution
- Storage exhaustion

**Recommendation:**

```csharp
// PersonalFilController.cs - SECURE FILE UPLOAD

// Add to constructor
private readonly IConfiguration _configuration;
private readonly long _maxFileSize = 10 * 1024 * 1024; // 10MB
private readonly HashSet<string> _allowedExtensions = new(StringComparer.OrdinalIgnoreCase)
{
    ".pdf", ".jpg", ".jpeg", ".png"
};
private readonly Dictionary<string, List<byte[]>> _fileSignatures = new()
{
    // File signatures (magic bytes) for validation
    { ".pdf", new List<byte[]> { new byte[] { 0x25, 0x50, 0x44, 0x46 } } }, // %PDF
    { ".jpg", new List<byte[]> { new byte[] { 0xFF, 0xD8, 0xFF } } },
    { ".jpeg", new List<byte[]> { new byte[] { 0xFF, 0xD8, 0xFF } } },
    { ".png", new List<byte[]> { new byte[] { 0x89, 0x50, 0x4E, 0x47 } } }
};

private async Task<(bool success, string error)> UploadFileSecure(IFormFile file, string directory)
{
    // 1. Validate file exists
    if (file == null || file.Length == 0)
    {
        return (false, "No file provided");
    }

    // 2. Validate file size
    if (file.Length > _maxFileSize)
    {
        return (false, $"File size exceeds {_maxFileSize / 1024 / 1024}MB limit");
    }

    // 3. Validate file extension
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    if (string.IsNullOrEmpty(extension) || !_allowedExtensions.Contains(extension))
    {
        return (false, $"File type {extension} not allowed. Allowed: {string.Join(", ", _allowedExtensions)}");
    }

    // 4. Validate file signature (magic bytes)
    using (var reader = new BinaryReader(file.OpenReadStream()))
    {
        var headerBytes = reader.ReadBytes(_fileSignatures[extension][0].Length);
        var isValidSignature = _fileSignatures[extension].Any(signature =>
            headerBytes.Take(signature.Length).SequenceEqual(signature)
        );

        if (!isValidSignature)
        {
            return (false, "File content does not match extension");
        }
    }

    // 5. Generate safe filename (prevent path traversal)
    var safeFileName = $"{Guid.NewGuid()}{extension}";
    var filePath = Path.Combine(directory, safeFileName);

    // 6. Ensure directory exists and is within allowed path
    var fullPath = Path.GetFullPath(filePath);
    var allowedPath = Path.GetFullPath(directory);

    if (!fullPath.StartsWith(allowedPath))
    {
        return (false, "Invalid file path");
    }

    // 7. Upload file
    try
    {
        using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(fileStream);
        }

        _logger.LogInformation("File uploaded successfully: {FileName} -> {SafeFileName}",
            file.FileName, safeFileName);

        return (true, safeFileName);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error uploading file: {FileName}", file.FileName);
        return (false, "File upload failed");
    }
}

// Update PerformUpload to use secure method
private async Task<IActionResult> PerformUpload(int personalId, int? gruppeId)
{
    var file = HttpContext.Request.Form.Files[0];

    var directory = Path.Combine(FILE_DIRECTORY, personalId.ToString());
    Directory.CreateDirectory(directory);

    var (success, result) = await UploadFileSecure(file, directory);

    if (!success)
    {
        return BadRequest(result); // result contains error message
    }

    // result contains safe filename
    var extension = Path.GetExtension(result).TrimStart('.');
    var fil = new PersonalFil(personalId, gruppeId, result, extension);

    _dbSet.Add(fil);
    var saveResult = await _context.SaveChangesAsync();

    if (saveResult == 0)
    {
        System.IO.File.Delete(Path.Combine(directory, result));
        return BadRequest(UnknownError);
    }

    return Ok(fil.id);
}
```

**Additional Recommendation:** Integrate virus scanning (e.g., ClamAV) for production environments.

---

### 14. Exception Swallowing in Token Validation

**Severity:** HIGH
**Category:** Error Handling / Logging
**File:** `UserService.cs:142-146`

**Issue:**
Token validation catches all exceptions and only logs to console:

```csharp
public bool ValidateRefreshToken(string refreshToken)
{
    // ... validation parameters
    try
    {
        new JwtSecurityTokenHandler().ValidateToken(refreshToken, validationParams, out var validatedToken);
        return true;
    }
    catch (Exception e)
    {
        Console.WriteLine(e.Message);  // Only console output, no proper logging
        return false;
    }
}
```

**Impact:**
- Security issues not properly logged
- No audit trail for token validation failures
- Difficult to debug token-related issues
- Console.WriteLine not captured in production

**Recommendation:**

```csharp
// UserService.cs - FIXED with proper logging

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
    private readonly Tokens _tokens;
    private readonly ILogger<UserService> _logger; // Add logger

    public UserService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IPasswordHasher<ApplicationUser> hasher,
        IOptions<Tokens> options,
        ILogger<UserService> logger) // Inject logger
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _passwordHasher = hasher;
        _tokens = options.Value;
        _logger = logger;
    }

    public bool ValidateRefreshToken(string refreshToken)
    {
        var validationParams = new TokenValidationParameters()
        {
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_tokens.Key)),
            NameClaimType = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier",
            ValidIssuer = _tokens.Issuer,
            ValidAudience = _tokens.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        try
        {
            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(refreshToken, validationParams, out var validatedToken);

            // Additional validation: Ensure it's actually a JWT
            if (validatedToken is not JwtSecurityToken jwtToken ||
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                _logger.LogWarning("Invalid token algorithm: {Algorithm}",
                    validatedToken is JwtSecurityToken jwt ? jwt.Header.Alg : "unknown");
                return false;
            }

            _logger.LogInformation("Refresh token validated successfully for user: {User}",
                principal.Identity?.Name);

            return true;
        }
        catch (SecurityTokenExpiredException ex)
        {
            _logger.LogInformation("Refresh token expired: {Message}", ex.Message);
            return false;
        }
        catch (SecurityTokenInvalidSignatureException ex)
        {
            _logger.LogWarning(ex, "Invalid token signature");
            return false;
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning(ex, "Token validation failed: {Message}", ex.Message);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error validating refresh token");
            return false;
        }
    }
}
```

---

### 15. CORS URLs with Trailing Slashes

**Severity:** HIGH
**Category:** Configuration
**File:** `Program.cs:78`

**Issue:**
CORS allowed origins include trailing slashes which may cause mismatches:

```csharp
options.AddPolicy("CorsPolicy",
    configurePolicy => configurePolicy.WithOrigins(
        "http://localhost:4200",
        "http://127.0.0.1:4200",
        "https://app-personal-frontend-bvdxdrfmabhhbchs.westeurope-01.azurewebsites.net/",  // Trailing slash
        "https://personal.kvarteret.no/"  // Trailing slash
    )
```

**Impact:**
- Requests from `https://personal.kvarteret.no` (without trailing slash) may be blocked
- Inconsistent CORS behavior
- Potential frontend connectivity issues

**Recommendation:**

```csharp
// Program.cs - FIXED CORS configuration

// 1. Load from configuration (better practice)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] {
        "http://localhost:4200",
        "http://127.0.0.1:4200",
        "https://personal.kvarteret.no",
        "https://app-personal-frontend-bvdxdrfmabhhbchs.westeurope-01.azurewebsites.net"
    };

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", configurePolicy => configurePolicy
        .WithOrigins(allowedOrigins)  // No trailing slashes
        .AllowAnyMethod()
        .AllowAnyHeader()
        .AllowCredentials()
        .SetIsOriginAllowedToAllowWildcardSubdomains() // Allow *.kvarteret.no
    );
});

// 2. Add to appsettings.json
{
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:4200",
      "http://127.0.0.1:4200",
      "https://personal.kvarteret.no",
      "https://internbevis.kvarteret.no"
    ]
  }
}

// 3. Production: Use environment-specific config
// appsettings.Production.json
{
  "Cors": {
    "AllowedOrigins": [
      "https://personal.kvarteret.no",
      "https://internbevis.kvarteret.no"
    ]
  }
}
```

---

### 16. Email Enumeration in Digital Certificate

**Severity:** HIGH
**Category:** Security (continued from CRITICAL section)
**File:** `DigitalInternkortController.cs:58-68`

See CRITICAL Issue #2 for full details and fix.

---

### 17. Hardcoded Paths Not Cross-Platform

**Severity:** HIGH
**Category:** Code Quality / Portability
**File:** `PersonalFilController.cs:286, 291`

**Issue:**
Path parsing uses hardcoded backslash separator:

```csharp
var directories = Directory.GetDirectories(FILE_DIRECTORY).ToList();
foreach (var directory in directories)
{
    var userId = Int32.Parse(directory.Split('\\').Last());  // Windows-specific
    var files = Directory.GetFiles(directory);
    foreach (var filepath in files)
    {
        var filename = filepath.Split('\\').Last();  // Windows-specific
        // ...
    }
}
```

**Impact:**
- Fails on Linux/macOS (uses `/` separator)
- Docker deployment issues (Alpine Linux)
- Platform-specific bugs

**Recommendation:**

```csharp
// PersonalFilController.cs - FIXED for cross-platform

private IActionResult DeleteUnusedFiles()
{
    var directories = Directory.GetDirectories(FILE_DIRECTORY).ToList();

    foreach (var directory in directories)
    {
        // FIXED: Use Path methods instead of string splitting
        var directoryName = Path.GetFileName(directory);

        if (!int.TryParse(directoryName, out var userId))
        {
            _logger.LogWarning("Invalid directory name: {DirectoryName}", directoryName);
            continue;
        }

        var files = Directory.GetFiles(directory);

        foreach (var filepath in files)
        {
            // FIXED: Use Path.GetFileName
            var filename = Path.GetFileName(filepath);
            var extension = Path.GetExtension(filename).TrimStart('.');

            // Remove extension from filename for comparison
            var filenameWithoutExt = Path.GetFileNameWithoutExtension(filename);

            if (!DB_Contains(userId, filename, extension))
            {
                try
                {
                    System.IO.File.Delete(filepath);
                    _logger.LogInformation("Deleted unused file: {FilePath}", filepath);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete file: {FilePath}", filepath);
                }
            }
        }
    }

    return Ok();
}
```

---

### 18. TODO Comments Not Addressed

**Severity:** HIGH
**Category:** Code Quality
**Files:** `PersonalController.cs:88`, `PersonalController.cs:312`

**Issue:**
Critical TODOs left unaddressed:

```csharp
// PersonalController.cs:88
// TODO: Add transaction for safety stuff

// PersonalController.cs:312
/// <summary>
/// TODO: Improve and remove this unnecessary method
/// </summary>
private static bool HasGroupInList(int groupId, IEnumerable<Historie> historie) =>
    historie.Any(h => h.id_gruppe == groupId);
```

**Impact:**
- No transaction safety in multi-step operations
- Technical debt accumulates
- Indicates incomplete implementation

**Recommendation:**

**1. Fix Transaction Issue (PersonalController.cs:88):**

```csharp
// PersonalController.cs - NyFrivillig method (if kept, but it's obsolete)
[HttpPost]
public async Task<IActionResult> NyFrivillig(
    [FromQuery(Name = "token")] string token,
    [FromBody] NyttPersonal personal)
{
    // FIXED: Use transaction
    using var transaction = await _context.Database.BeginTransactionAsync();

    try
    {
        var validToken = await _context.registrering
            .FirstOrDefaultAsync(r => r.token == token && r.epost == personal.epost);

        if (validToken == null)
        {
            return BadRequest("Token is not valid");
        }

        _context.nytt_personal.Add(personal);
        await _context.SaveChangesAsync();

        _context.registrering.Remove(validToken);
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return Ok(token);
    }
    catch (Exception ex)
    {
        await transaction.RollbackAsync();
        _logger.LogError(ex, "Error processing new volunteer registration");
        return BadRequest("Registration failed");
    }
}
```

**2. Fix Unnecessary Method (PersonalController.cs:312):**

```csharp
// PersonalController.cs - REMOVE HasGroupInList method entirely

[HttpGet("{id:int}")]
[Authorize]
public async Task<List<HistorieListItemForPersonal>> GetAllGrupper(int id)
{
    var historie = await _context.historie
        .Where(entity => entity.id_personal == id)
        .Include(h => h.gruppe)
        .Include(h => h.verv)
        .OrderByDescending(x => x.semester)
        .ToListAsync();

    // FIXED: Use LINQ GroupBy or DistinctBy (C# 11)
    var result = historie
        .DistinctBy(h => h.id_gruppe)  // Removes duplicates by group
        .Select(h => new HistorieListItemForPersonal(
            h.id,
            h.gruppe.id,
            h.gruppe.navn,
            h.verv?.id,
            h.verv?.verv,
            0,
            SemesterUtils.GetSemesterString(h.semester),
            h.signert_kontrakt
        ))
        .ToList();

    return result;
}
```

---

## MEDIUM Priority Issues

### 19. No Repository Pattern / Direct DbContext Access

**Severity:** MEDIUM
**Category:** Architecture / Code Quality
**Files:** All controller files

**Issue:**
Controllers directly access `DbContext` and `DbSet`, creating tight coupling:

```csharp
public class PersonalController : DatabaseController
{
    private readonly DbSet<Personal> _dbSet;

    public PersonalController(...) : base(...)
    {
        this._dbSet = _context.personal;  // Direct DbSet access
    }

    public IActionResult Add([FromBody] PersonalAddModel model)
    {
        // Business logic mixed with data access
        if (_dbSet.Any(x => x.epost == entity.epost))
            return Conflict("Email exists");

        _dbSet.Add(entity);
        _context.SaveChanges();
    }
}
```

**Impact:**
- Difficult to unit test (requires database)
- Business logic coupled to data access
- Code duplication across controllers
- Violates Single Responsibility Principle

**Recommendation:**

While a full repository pattern implementation is a large refactoring, here's a recommended approach:

**1. Create Generic Repository Interface:**

```csharp
// Data/Repositories/IRepository.cs
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(T entity);
    Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate);
    IQueryable<T> Query();
    Task<int> SaveChangesAsync();
}

// Data/Repositories/Repository.cs
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly KvarteretDbContext _context;
    protected readonly DbSet<T> _dbSet;

    public Repository(KvarteretDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        return await _dbSet.FindAsync(id);
    }

    public virtual async Task<List<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        return entity;
    }

    public virtual async Task UpdateAsync(T entity)
    {
        _dbSet.Update(entity);
    }

    public virtual async Task DeleteAsync(T entity)
    {
        _dbSet.Remove(entity);
    }

    public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.AnyAsync(predicate);
    }

    public virtual IQueryable<T> Query()
    {
        return _dbSet.AsQueryable();
    }

    public virtual async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }
}
```

**2. Create Specific Repository:**

```csharp
// Data/Repositories/IPersonalRepository.cs
public interface IPersonalRepository : IRepository<Personal>
{
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<Personal?> GetWithHistorieAsync(int id);
    Task<List<PersonalListItemModel>> GetAllListItemsAsync();
}

// Data/Repositories/PersonalRepository.cs
public class PersonalRepository : Repository<Personal>, IPersonalRepository
{
    public PersonalRepository(KvarteretDbContext context) : base(context) { }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        return await _dbSet.AnyAsync(p =>
            p.epost == email && (!excludeId.HasValue || p.id != excludeId));
    }

    public async Task<Personal?> GetWithHistorieAsync(int id)
    {
        return await _dbSet
            .Include(p => p.historie)
            .FirstOrDefaultAsync(p => p.id == id);
    }

    public async Task<List<PersonalListItemModel>> GetAllListItemsAsync()
    {
        return await _dbSet
            .OrderByDescending(x => x.opprettet)
            .Select(entity => new PersonalListItemModel(
                entity.id,
                entity.fornavn,
                entity.etternavn,
                entity.fodselsdato,
                entity.telefon))
            .ToListAsync();
    }
}
```

**3. Register in DI Container:**

```csharp
// Program.cs
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IPersonalRepository, PersonalRepository>();
```

**4. Use in Controller:**

```csharp
// Controllers/Database/PersonalController.cs
public class PersonalController : KvarteretController
{
    private readonly IPersonalRepository _personalRepository;
    private readonly IEmailSender _emailSender;

    public PersonalController(
        IPersonalRepository personalRepository,
        IEmailSender emailSender,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
    {
        _personalRepository = personalRepository;
        _emailSender = emailSender;
    }

    [HttpPost]
    [ValidateModel]
    [Authorize(Policy = AuthConstants.Gruppeadmin)]
    public async Task<IActionResult> Add([FromBody] PersonalAddModel model)
    {
        var entity = model.ToEntity();

        // Clean separation: repository handles data access
        if (await _personalRepository.EmailExistsAsync(entity.epost))
        {
            return Conflict($"The email {entity.epost} already exists");
        }

        await _personalRepository.AddAsync(entity);
        var result = await _personalRepository.SaveChangesAsync();

        if (result == 0)
        {
            return BadRequest(UnknownError);
        }

        return Ok(entity.id);
    }

    [HttpGet]
    [Authorize]
    public async Task<List<PersonalListItemModel>> GetAll()
    {
        return await _personalRepository.GetAllListItemsAsync();
    }
}
```

**Benefits:**
- Testable (can mock IPersonalRepository)
- Separation of concerns
- Reusable data access logic
- Easier to add caching, logging, etc.

---

### 20. Inconsistent Error Messages

**Severity:** MEDIUM
**Category:** Code Quality / UX
**Files:** Multiple controllers

**Issue:**
Error messages use different formats and inconsistent information:

```csharp
// PersonalController.cs:46
return Conflict("The email " + entity.epost + " already exists");

// GrupperController.cs (similar pattern)
return Conflict("The name is taken");

// KvarteretController.cs constants
protected const string EntityDoesNotExist = "404: No entity with this ID exist.";
protected const string UnknownError = "400: Unknown Error.";
```

**Impact:**
- Inconsistent user experience
- Difficult to parse errors on frontend
- Some messages leak internal structure
- HTTP status code in message is redundant

**Recommendation:**

**1. Create Error Response Model:**

```csharp
// Models/ApiErrorResponse.cs
public record ApiErrorResponse
{
    public string Code { get; init; }
    public string Message { get; init; }
    public Dictionary<string, string[]>? Errors { get; init; }
    public string? TraceId { get; init; }

    public static ApiErrorResponse NotFound(string resource, object? identifier = null)
    {
        var message = identifier != null
            ? $"{resource} with identifier '{identifier}' was not found."
            : $"{resource} was not found.";

        return new ApiErrorResponse
        {
            Code = "NOT_FOUND",
            Message = message
        };
    }

    public static ApiErrorResponse Conflict(string resource, string reason)
    {
        return new ApiErrorResponse
        {
            Code = "CONFLICT",
            Message = $"{resource} {reason}."
        };
    }

    public static ApiErrorResponse ValidationFailed(Dictionary<string, string[]> errors)
    {
        return new ApiErrorResponse
        {
            Code = "VALIDATION_FAILED",
            Message = "One or more validation errors occurred.",
            Errors = errors
        };
    }

    public static ApiErrorResponse Unauthorized(string? message = null)
    {
        return new ApiErrorResponse
        {
            Code = "UNAUTHORIZED",
            Message = message ?? "Authentication required."
        };
    }

    public static ApiErrorResponse Forbidden(string? message = null)
    {
        return new ApiErrorResponse
        {
            Code = "FORBIDDEN",
            Message = message ?? "You don't have permission to access this resource."
        };
    }
}
```

**2. Update Base Controller:**

```csharp
// Controllers/KvarteretController.cs
public abstract class KvarteretController : Controller
{
    protected readonly UserManager<ApplicationUser> _userManager;
    protected readonly IAuthorizationService _authService;
    protected readonly ILogger _logger;

    protected KvarteretController(
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory)
    {
        _userManager = userManager;
        _authService = authService;
        _logger = loggerFactory.CreateLogger(GetType());
    }

    // Replace old error methods
    protected IActionResult NotFoundError(string resource, object? identifier = null)
    {
        var error = ApiErrorResponse.NotFound(resource, identifier);
        error = error with { TraceId = HttpContext.TraceIdentifier };
        return NotFound(error);
    }

    protected IActionResult ConflictError(string resource, string reason)
    {
        var error = ApiErrorResponse.Conflict(resource, reason);
        error = error with { TraceId = HttpContext.TraceIdentifier };
        return Conflict(error);
    }

    protected IActionResult ForbiddenError(string? message = null)
    {
        var error = ApiErrorResponse.Forbidden(message);
        error = error with { TraceId = HttpContext.TraceIdentifier };
        return StatusCode(403, error);
    }

    protected async Task<bool> GroupAdminIsAuthorized(int id_gruppe)
    {
        if (User.IsInRole(AuthConstants.Admin)) return true;

        var userId = int.Parse(_userManager.GetUserId(User));
        var requirement = new GruppeadminRequirement { userId = userId, gruppeId = id_gruppe };
        var result = await _authService.AuthorizeAsync(User, requirement);

        return result.Succeeded;
    }
}
```

**3. Update Controllers:**

```csharp
// PersonalController.cs - FIXED
[HttpPost]
[ValidateModel]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
public async Task<IActionResult> Add([FromBody] PersonalAddModel model)
{
    var entity = model.ToEntity();

    if (_dbSet.Any(x => x.epost == entity.epost))
    {
        return ConflictError("Personal", $"email '{entity.epost}' is already registered");
    }

    _dbSet.Add(entity);
    var result = await _context.SaveChangesAsync();

    if (result == 0)
    {
        _logger.LogError("Failed to save new personal to database");
        return StatusCode(500, ApiErrorResponse.Create("SAVE_FAILED", "Failed to save personal"));
    }

    return Ok(new { id = entity.id });
}

[HttpGet("{id:int}")]
[Authorize]
public async Task<ActionResult<Personal>> Get(int id)
{
    var entity = await _dbSet.FindAsync(id);

    if (entity == null)
    {
        return NotFoundError("Personal", id);
    }

    return entity;
}
```

**Example Error Response:**
```json
{
  "code": "NOT_FOUND",
  "message": "Personal with identifier '123' was not found.",
  "traceId": "0HMVFE3A25CT1:00000001"
}
```

---

### 21-25. Logging Gaps

**Severity:** MEDIUM
**Category:** Observability
**Files:** Multiple

**Issue:**
Logging is inconsistent and incomplete:

1. No structured logging
2. Security events not logged
3. No performance metrics
4. Console.WriteLine used instead of ILogger
5. No correlation IDs

**Recommendation:**

**1. Configure Structured Logging (Program.cs):**

```csharp
using Serilog;
using Serilog.Events;

// Early initialization
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/kvarteret-.txt",
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Replace default logging with Serilog
    builder.Host.UseSerilog();

    // ... rest of configuration
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
```

**2. Add Security Event Logging:**

```csharp
// AccountController.cs
[HttpPost]
[ValidateModel]
public async Task<IActionResult> Login([FromBody] LoginModel model)
{
    // ... get username

    var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, model.RememberMe, lockoutOnFailure: true);

    if (result.Succeeded)
    {
        _logger.LogInformation(
            "User {Username} logged in successfully from {IpAddress}",
            model.Username,
            HttpContext.Connection.RemoteIpAddress);

        var user = await _userManager.FindByNameAsync(model.Username);
        user.LastLogin = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return Ok(new AccountOutputModel(user.Id, user.UserName, user.Name, user.Email, await _userService.GetRoleName(user)));
    }

    if (result.IsLockedOut)
    {
        _logger.LogWarning(
            "User account {Username} locked out. IP: {IpAddress}",
            model.Username,
            HttpContext.Connection.RemoteIpAddress);

        var user = await _userService.GetUserByUsername(model.Username);
        var lockoutEndLocal = user.LockoutEnd.Value.LocalDateTime.ToLocalTime();
        return Forbidden($"User account has been locked out. Lockout ends: {lockoutEndLocal}");
    }

    // IMPORTANT: Don't log the password!
    _logger.LogWarning(
        "Failed login attempt for username {Username} from {IpAddress}",
        model.Username,
        HttpContext.Connection.RemoteIpAddress);

    return BadRequest("Invalid login attempt.");
}
```

**3. Add Performance Logging Middleware:**

```csharp
// Middleware/RequestLoggingMiddleware.cs
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            await _next(context);
            sw.Stop();

            _logger.LogInformation(
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();

            _logger.LogError(ex,
                "HTTP {Method} {Path} failed after {ElapsedMs}ms",
                context.Request.Method,
                context.Request.Path,
                sw.ElapsedMilliseconds);

            throw;
        }
    }
}

// Program.cs
app.UseMiddleware<RequestLoggingMiddleware>();
```

---

### 26-30. Additional Medium Priority Issues

Due to length constraints, here are summaries of remaining MEDIUM issues:

**26. No Transaction Management** - Multi-step operations lack transactions (see Issue #18)

**27. Model Validation Leaks Internal Structure** - ModelState errors expose property names

**28. Missing Input Sanitization** - No XSS protection on user inputs

**29. No Pagination** - GetAll endpoints return entire tables

**30. Connection String in Code** - Hardcoded "Allow User Variables=True" in connection string

**31. Inconsistent Async/Await** - Some methods mix sync/async patterns

**32. No Health Checks** - No /health endpoint for monitoring

**33. Missing API Versioning** - No version strategy for API changes

---

## LOW Priority Issues

### 34. Missing XML Documentation

**Files:** All public API methods

**Recommendation:**
```csharp
/// <summary>
/// Adds a new personnel record to the database.
/// </summary>
/// <param name="model">The personnel information to add.</param>
/// <returns>The ID of the newly created personnel record.</returns>
/// <response code="200">Returns the ID of the created personnel.</response>
/// <response code="400">If validation fails or email already exists.</response>
/// <response code="403">If the user doesn't have Gruppeadmin permissions.</response>
[HttpPost]
[ValidateModel]
[Authorize(Policy = AuthConstants.Gruppeadmin)]
[ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
[ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public async Task<IActionResult> Add([FromBody] PersonalAddModel model)
```

---

### 35. Naming Inconsistencies

**Issue:** Mixed Norwegian/English, snake_case/camelCase

**Examples:**
- Database: `id_personal`, `historie_kurs` (snake_case)
- C#: `GetAllGrupper`, `fodselsdato` (mixed)

**Recommendation:** Choose one language and stick to it. For international projects, prefer English.

---

### 36. Magic Numbers

**Issue:** Hardcoded values throughout code

**Examples:**
```csharp
options.Password.RequiredLength = 6;  // What does 6 represent?
GyldigTil = DateTime.UtcNow.AddDays(7);  // Why 7 days?
```

**Recommendation:**
```csharp
public static class SecurityConstants
{
    public const int MinimumPasswordLength = 12;
    public const int TokenValidityDays = 7;
    public const int MaxFileUploadSizeMB = 10;
}
```

---

### 37-42. Additional Low Priority Issues

**37.** Code duplication in Add/Update patterns across controllers
**38.** No use of records for immutable DTOs (C# 9+)
**39.** Missing `ConfigureAwait(false)` in library code
**40.** No cancellation token support in async methods
**41.** Unused using statements
**42.** Inconsistent null handling (some use `== null`, others use `is null`)

---

## Summary Statistics

### Issues by File

| File | Critical | High | Medium | Low | Total |
|------|----------|------|--------|-----|-------|
| appsettings.json | 1 | 0 | 0 | 0 | 1 |
| Program.cs | 2 | 1 | 1 | 0 | 4 |
| AccountController.cs | 1 | 1 | 2 | 1 | 5 |
| PersonalController.cs | 0 | 4 | 2 | 2 | 8 |
| DigitalInternkortController.cs | 2 | 0 | 0 | 0 | 2 |
| UserService.cs | 1 | 1 | 0 | 0 | 2 |
| PersonalFilController.cs | 0 | 3 | 1 | 1 | 5 |
| SearchController.cs | 0 | 1 | 1 | 0 | 2 |
| All Controllers | 0 | 0 | 1 | 5 | 6 |
| Multiple Files | 0 | 0 | 8 | 3 | 11 |

### Issues by Category

| Category | Count |
|----------|-------|
| Security | 15 |
| Performance | 8 |
| Code Quality | 12 |
| Error Handling | 4 |
| Configuration | 3 |

---

## Immediate Action Items (Priority Order)

1. **Move secrets to environment variables/Azure Key Vault** (CRITICAL)
2. **Fix user enumeration vulnerabilities** (CRITICAL)
3. **Strengthen password requirements to 12+ characters** (CRITICAL)
4. **Enable HTTPS metadata validation** (CRITICAL)
5. **Replace Random() with RandomNumberGenerator** (CRITICAL)
6. **Implement rate limiting on auth endpoints** (CRITICAL)
7. **Fix DateTime.Now to DateTime.UtcNow** (CRITICAL)
8. **Fix N+1 queries with Include()** (HIGH)
9. **Configure EF Core cascade deletes** (HIGH)
10. **Remove obsolete methods** (HIGH)

---

## Conclusion

The Kvarteret Personnel Database Backend is a functional application with good overall structure, but it requires **immediate security fixes** before production deployment. The codebase would benefit from:

1. **Security hardening** - Address all CRITICAL issues
2. **Performance optimization** - Fix N+1 queries and improve search algorithm
3. **Code quality improvements** - Implement repository pattern, remove duplication
4. **Operational excellence** - Add proper logging, monitoring, health checks

**Estimated Effort:**
- Critical fixes: 2-3 days
- High priority fixes: 3-5 days
- Medium priority fixes: 5-7 days
- Low priority fixes: 2-3 days

**Total:** ~3-4 weeks for complete remediation

---

**Review Completed:** January 2026
**Next Review:** Recommended after implementing CRITICAL and HIGH priority fixes
