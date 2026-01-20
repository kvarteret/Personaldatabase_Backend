using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Data.Repositories
{
    /// <summary>
    /// Enum to specify which related entities to eagerly load.
    /// This prevents N+1 query problems by being explicit about what you need.
    ///
    /// Example usage:
    ///   var person = await repo.GetById(123, PersonalIncludes.Historie | PersonalIncludes.Grupper);
    ///
    /// Why: Makes it clear what data you're loading. No hidden performance issues.
    /// </summary>
    [Flags]
    public enum PersonalIncludes
    {
        None = 0,
        Historie = 1,              // Include history records
        HistorieWithGrupper = 2,   // Include history with group details
        HistorieWithVerv = 4,      // Include history with role details
        HistorieKurs = 8,          // Include course completions
        Paarorende = 16,           // Include emergency contacts
        Files = 32,                // Include file metadata
        Photo = 64,                // Include photo metadata

        // Convenience: commonly used combinations
        HistorieComplete = Historie | HistorieWithGrupper | HistorieWithVerv,
        All = Historie | HistorieWithGrupper | HistorieWithVerv | HistorieKurs | Paarorende | Files | Photo
    }

    /// <summary>
    /// Repository for Personal (personnel/volunteer) data access.
    ///
    /// This is a DEEP MODULE:
    /// - Simple interface with clear method names
    /// - Handles EF Core complexity internally (Include, ThenInclude, async)
    /// - Prevents N+1 queries by using eager loading
    ///
    /// Why: Developers just call methods with meaningful names. Performance optimization is hidden inside.
    /// </summary>
    public interface IPersonalRepository
    {
        // Basic CRUD operations
        Task<Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None);
        Task<List<Personal>> GetAll();
        Task<Personal> Create(Personal person);
        Task Update(Personal person);
        Task Delete(int personId);
        Task<bool> Exists(int personId);

        // Domain-specific queries with self-explanatory names
        Task<bool> EmailExists(string email, int? excludePersonId = null);
        Task<List<Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before);
        Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds);
        Task<Dictionary<int, int>> GetLastSemesterForPeople(List<int> personIds);
        Task<int> GetPingvinSum(int personId);
        Task<List<Historie>> GetHistorieForPerson(int personId);

        // Save changes
        Task<int> SaveChanges();
    }

    public class PersonalRepository : RepositoryBase<Personal>, IPersonalRepository
    {
        public PersonalRepository(KvarteretDbContext context, ILogger<PersonalRepository> logger)
            : base(context, logger)
        {
        }

        /// <summary>
        /// Gets a person by ID with optional eager loading.
        ///
        /// Why the includes pattern:
        /// - Explicit: You see exactly what data you're loading
        /// - Prevents N+1: All related data loaded in single query
        /// - Flexible: Load only what you need
        /// </summary>
        public async Task<Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None)
        {
            var query = _dbSet.AsQueryable();

            // Use meaningful variable names to explain WHAT we're checking
            var shouldIncludeHistorie = includes.HasFlag(PersonalIncludes.Historie) ||
                                       includes.HasFlag(PersonalIncludes.HistorieWithGrupper) ||
                                       includes.HasFlag(PersonalIncludes.HistorieWithVerv);

            if (shouldIncludeHistorie)
            {
                query = query.Include(p => p.historie);
            }

            // If historie included, optionally include gruppe details
            var shouldIncludeGrupper = includes.HasFlag(PersonalIncludes.HistorieWithGrupper);
            if (shouldIncludeGrupper)
            {
                query = query.Include(p => p.historie).ThenInclude(h => h.gruppe);
            }

            // If historie included, optionally include verv (role) details
            var shouldIncludeVerv = includes.HasFlag(PersonalIncludes.HistorieWithVerv);
            if (shouldIncludeVerv)
            {
                query = query.Include(p => p.historie).ThenInclude(h => h.verv);
            }

            return await query.FirstOrDefaultAsync(p => p.id == id);
        }

        /// <summary>
        /// Gets all personnel. Use with caution on large tables.
        /// Consider adding pagination if table grows large.
        /// </summary>
        public override async Task<List<Personal>> GetAll()
        {
            return await _dbSet
                .OrderByDescending(p => p.opprettet)
                .ToListAsync();
        }

        /// <summary>
        /// Creates a new person in the database.
        /// </summary>
        public async Task<Personal> Create(Personal person)
        {
            // Set creation timestamp if not already set
            if (person.opprettet == default)
            {
                person.opprettet = DateTime.UtcNow;
            }

            await _dbSet.AddAsync(person);
            return person;
        }

        /// <summary>
        /// Updates an existing person.
        /// </summary>
        public override Task Update(Personal person)
        {
            _dbSet.Update(person);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Deletes a person and all related records.
        /// Related records are deleted automatically via database cascade delete.
        /// </summary>
        public async Task Delete(int personId)
        {
            var person = await GetById(personId);

            if (person == null)
            {
                _logger.LogWarning("Attempted to delete non-existent person {PersonId}", personId);
                throw new KeyNotFoundException($"Person {personId} not found");
            }

            _dbSet.Remove(person);
        }

        /// <summary>
        /// Checks if a person with the given ID exists.
        /// </summary>
        public override async Task<bool> Exists(int personId)
        {
            return await _dbSet.AnyAsync(p => p.id == personId);
        }

        /// <summary>
        /// Checks if an email is already registered.
        ///
        /// Why the excludePersonId parameter:
        /// When updating a person, we want to check if email is taken by ANOTHER person.
        /// Example: Person 123 can keep their own email when updating.
        /// </summary>
        public async Task<bool> EmailExists(string email, int? excludePersonId = null)
        {
            // Early return: No email to check
            if (string.IsNullOrWhiteSpace(email))
                return false;

            // Check if email exists, excluding the specified person (if any)
            var emailIsUsedByAnotherPerson = await _dbSet.AnyAsync(p =>
                p.epost == email &&
                (!excludePersonId.HasValue || p.id != excludePersonId));

            return emailIsUsedByAnotherPerson;
        }

        /// <summary>
        /// Searches for people born within a date range.
        ///
        /// Why separate method:
        /// - Clear intent: "I'm searching by birth date"
        /// - Reusable logic
        /// - Easy to test
        /// </summary>
        public async Task<List<Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before)
        {
            var query = _dbSet.AsQueryable();

            // Use meaningful boolean variables instead of complex nested conditions
            var shouldFilterByAfterDate = after.HasValue;
            if (shouldFilterByAfterDate)
            {
                query = query.Where(p => p.fodselsdato > after);
            }

            var shouldFilterByBeforeDate = before.HasValue;
            if (shouldFilterByBeforeDate)
            {
                query = query.Where(p => p.fodselsdato < before);
            }

            return await query.OrderByDescending(p => p.opprettet).ToListAsync();
        }

        /// <summary>
        /// Calculates total pingvinpoeng (points) for multiple people in a SINGLE database query.
        ///
        /// Why this method:
        /// BEFORE: Loop through people, query database for each person's historie = N+1 queries
        /// AFTER: One query gets all historie records, calculates sums in database
        ///
        /// Performance: O(N) database calls → O(1) database call
        /// </summary>
        public async Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds)
        {
            // Early return: No people to calculate for
            if (personIds == null || !personIds.Any())
                return new Dictionary<int, int>();

            // Single database query using SQL aggregation
            // Database does the heavy lifting, not application code
            var pointsByPerson = await _context.historie
                .Where(h => personIds.Contains(h.id_personal))
                .Where(h => h.signert_kontrakt) // Only count if contract signed
                .Where(h => h.verv != null) // Only if role exists
                .GroupBy(h => h.id_personal)
                .Select(group => new
                {
                    PersonId = group.Key,
                    TotalPoints = group.Sum(h => h.verv.pingvinpoeng)
                })
                .ToDictionaryAsync(x => x.PersonId, x => x.TotalPoints);

            return pointsByPerson;
        }

        /// <summary>
        /// Gets the most recent semester for each person in a SINGLE database query.
        ///
        /// Why: Prevents N+1 queries when displaying "last active semester" for multiple people.
        /// </summary>
        public async Task<Dictionary<int, int>> GetLastSemesterForPeople(List<int> personIds)
        {
            // Early return: No people to check
            if (personIds == null || !personIds.Any())
                return new Dictionary<int, int>();

            // Single database query using SQL aggregation
            var lastSemesterByPerson = await _context.historie
                .Where(h => personIds.Contains(h.id_personal))
                .GroupBy(h => h.id_personal)
                .Select(group => new
                {
                    PersonId = group.Key,
                    LastSemester = group.Max(h => h.semester)
                })
                .ToDictionaryAsync(x => x.PersonId, x => x.LastSemester);

            return lastSemesterByPerson;
        }

        /// <summary>
        /// Gets total pingvinpoeng for a single person.
        /// </summary>
        public async Task<int> GetPingvinSum(int personId)
        {
            return await _context.historie
                .Where(h => h.id_personal == personId)
                .Where(h => h.signert_kontrakt)
                .Where(h => h.verv != null)
                .SumAsync(h => h.verv.pingvinpoeng);
        }

        /// <summary>
        /// Gets historie entries for a person, including gruppe and verv.
        /// </summary>
        public async Task<List<Historie>> GetHistorieForPerson(int personId)
        {
            return await _context.historie
                .Where(h => h.id_personal == personId)
                .Include(h => h.gruppe)
                .Include(h => h.verv)
                .OrderByDescending(h => h.semester)
                .ToListAsync();
        }

        /// <summary>
        /// Saves all pending changes to the database.
        /// Returns the number of entities affected.
        /// </summary>
        public override async Task<int> SaveChanges()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
