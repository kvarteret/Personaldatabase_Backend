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
        /// </summary>
        public async Task<Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None)
        {
            var query = _dbSet.AsQueryable();

            var shouldIncludeHistorie = includes.HasFlag(PersonalIncludes.Historie) ||
                                       includes.HasFlag(PersonalIncludes.HistorieWithGrupper) ||
                                       includes.HasFlag(PersonalIncludes.HistorieWithVerv);

            if (shouldIncludeHistorie)
            {
                query = query.Include(p => p.historie);
            }

            var shouldIncludeGrupper = includes.HasFlag(PersonalIncludes.HistorieWithGrupper);
            if (shouldIncludeGrupper)
            {
                query = query.Include(p => p.historie).ThenInclude(h => h.gruppe);
            }

            var shouldIncludeVerv = includes.HasFlag(PersonalIncludes.HistorieWithVerv);
            if (shouldIncludeVerv)
            {
                query = query.Include(p => p.historie).ThenInclude(h => h.verv);
            }

            return await query.FirstOrDefaultAsync(p => p.id == id);
        }

        /// <summary>
        /// Gets all personnel.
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
        public new Task Update(Personal person)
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
        /// </summary>
        public async Task<bool> EmailExists(string email, int? excludePersonId = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            var emailIsUsedByAnotherPerson = await _dbSet.AnyAsync(p =>
                p.epost == email &&
                (!excludePersonId.HasValue || p.id != excludePersonId));

            return emailIsUsedByAnotherPerson;
        }

        /// <summary>
        /// Searches for people born within a date range.
        /// </summary>
        public async Task<List<Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before)
        {
            var query = _dbSet.AsQueryable();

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
        /// Calculates total pingvinpoeng (points) for multiple people.
        /// </summary>
        public async Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds)
        {
            if (personIds == null || !personIds.Any())
                return new Dictionary<int, int>();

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
        /// Gets the most recent semester for each person.
        /// </summary>
        public async Task<Dictionary<int, int>> GetLastSemesterForPeople(List<int> personIds)
        {
            if (personIds == null || !personIds.Any())
                return new Dictionary<int, int>();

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
        /// </summary>
        public override async Task<int> SaveChanges()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
