using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Personal
{
    [Flags]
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
        HistorieComplete = Historie | HistorieWithGrupper | HistorieWithVerv,
        All = Historie | HistorieWithGrupper | HistorieWithVerv | HistorieKurs | Paarorende | Files | Photo
    }

    public interface IPersonalRepository
    {
        Task<Db.Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None);
        Task<Db.Personal?> GetByEmail(string email, PersonalIncludes includes = PersonalIncludes.None);
        Task<List<Db.Personal>> GetByEmailList(string email);
        Task<Db.Personal?> GetByEmailAndAccessToken(string email, string accessToken);
        Task<List<Db.Personal>> GetByPhone(string phoneSuffix);
        Task<Db.Personal?> GetByPhoneAndAccessToken(string phoneSuffix, string accessToken);
        Task<List<Db.Personal>> GetByIds(HashSet<int> ids);
        Task<List<Db.Personal>> GetAll();
        Task<Db.Personal> Create(Db.Personal person);
        Task Update(Db.Personal person);
        Task Delete(int personId);
        Task<bool> Exists(int personId);
        Task<bool> EmailExists(string email, int? excludePersonId = null);
        Task<List<Db.Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before);
        Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds);
        Task<Dictionary<int, int>> GetLastSemesterForPeople(List<int> personIds);
        Task<int> GetPingvinSum(int personId);
        Task<List<Db.Historie>> GetHistorieForPerson(int personId);
        Task<int> SaveChanges();
    }

    public class PersonalRepository : RepositoryBase<Db.Personal>, IPersonalRepository
    {
        public PersonalRepository(KvarteretDbContext context, ILogger<PersonalRepository> logger)
            : base(context, logger)
        {
        }

        public async Task<Db.Personal?> GetById(int id, PersonalIncludes includes = PersonalIncludes.None)
        {
            var query = ApplyIncludes(_dbSet.AsQueryable(), includes);
            return await query.FirstOrDefaultAsync(p => p.id == id);
        }

        public async Task<Db.Personal?> GetByEmail(string email, PersonalIncludes includes = PersonalIncludes.None)
        {
            var query = ApplyIncludes(_dbSet.AsQueryable(), includes);
            return await query.FirstOrDefaultAsync(p => p.epost == email);
        }

        public Task<List<Db.Personal>> GetByEmailList(string email) =>
            _dbSet.Where(p => p.epost == email).ToListAsync();

        public Task<Db.Personal?> GetByEmailAndAccessToken(string email, string accessToken)
        {
            return _dbSet.FirstOrDefaultAsync(p =>
                p.epost == email &&
                p.InternKortAccessToken == accessToken);
        }

        public Task<List<Db.Personal>> GetByPhone(string phoneSuffix) =>
            _dbSet.Where(p => EF.Functions.Like(p.telefon, $"%{phoneSuffix}")).ToListAsync();

        public Task<Db.Personal?> GetByPhoneAndAccessToken(string phoneSuffix, string accessToken) =>
            _dbSet.FirstOrDefaultAsync(p =>
                EF.Functions.Like(p.telefon, $"%{phoneSuffix}") &&
                p.InternKortAccessToken == accessToken);

        public Task<List<Db.Personal>> GetByIds(HashSet<int> ids) =>
            _dbSet.Where(p => ids.Contains(p.id)).ToListAsync();

        public override async Task<List<Db.Personal>> GetAll()
        {
            return await _dbSet
                .OrderByDescending(p => p.opprettet)
                .ToListAsync();
        }

        public async Task<Db.Personal> Create(Db.Personal person)
        {
            if (person.opprettet == default)
            {
                person.opprettet = DateTime.UtcNow;
            }

            await _dbSet.AddAsync(person);
            return person;
        }

        public new Task Update(Db.Personal person)
        {
            _dbSet.Update(person);
            return Task.CompletedTask;
        }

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

        public override async Task<bool> Exists(int personId)
        {
            return await _dbSet.AnyAsync(p => p.id == personId);
        }

        public async Task<bool> EmailExists(string email, int? excludePersonId = null)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            var emailIsUsedByAnotherPerson = await _dbSet.AnyAsync(p =>
                p.epost == email &&
                (!excludePersonId.HasValue || p.id != excludePersonId));

            return emailIsUsedByAnotherPerson;
        }

        public async Task<List<Db.Personal>> SearchByBirthDateRange(DateTime? after, DateTime? before)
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

        public async Task<Dictionary<int, int>> GetPingvinpoengSums(List<int> personIds)
        {
            if (personIds == null || !personIds.Any())
                return new Dictionary<int, int>();

            var pointsByPerson = await _context.historie
                .Where(h => personIds.Contains(h.id_personal))
                .Where(h => h.signert_kontrakt)
                .Where(h => h.verv != null)
                .GroupBy(h => h.id_personal)
                .Select(group => new
                {
                    PersonId = group.Key,
                    TotalPoints = group.Sum(h => h.verv.pingvinpoeng)
                })
                .ToDictionaryAsync(x => x.PersonId, x => x.TotalPoints);

            return pointsByPerson;
        }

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

        public async Task<int> GetPingvinSum(int personId)
        {
            return await _context.historie
                .Where(h => h.id_personal == personId)
                .Where(h => h.signert_kontrakt)
                .Where(h => h.verv != null)
                .SumAsync(h => h.verv.pingvinpoeng);
        }

        public async Task<List<Db.Historie>> GetHistorieForPerson(int personId)
        {
            return await _context.historie
                .Where(h => h.id_personal == personId)
                .Include(h => h.gruppe)
                .Include(h => h.verv)
                .OrderByDescending(h => h.semester)
                .ToListAsync();
        }

        public override async Task<int> SaveChanges()
        {
            return await _context.SaveChangesAsync();
        }

        private IQueryable<Db.Personal> ApplyIncludes(IQueryable<Db.Personal> query, PersonalIncludes includes)
        {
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

            return query;
        }
    }
}
