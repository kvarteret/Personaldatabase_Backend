using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IHistorieRepository
    {
        void Add(Historie entity);
        void Update(Historie entity);
        Task<Historie?> Get(int id);
        Task<List<Historie>> GetAllForPerson(int personalId);
        Task<List<Historie>> GetAllForGroup(int gruppeId);
        Task<Dictionary<int, Verv>> GetVervByIds(HashSet<int> ids);
        Task<Dictionary<int, Grupper>> GetGrupperByIds(HashSet<int> ids);
        Task<Dictionary<int, Personal>> GetPersonalByIds(HashSet<int> ids);
        Task<Dictionary<int, List<Personal_Kort>>> GetPersonalKortByPersonalIds(HashSet<int> ids);
        Task<bool> Exists(int personalId, int gruppeId, int semester);
        Task<bool> HasHistoryInGroup(int personalId, int gruppeId);
        Task<int> GetPingvinPoengSum(int personalId);
        Task<List<Historie>> GetActiveHistorieForPerson(int personalId, int semester);
        Task<List<Historie>> GetHistorieForPeople(HashSet<int> ids, int? semester = null);
        void Remove(Historie entity);
        Task<int> SaveChanges();
    }

    public class HistorieRepository : RepositoryBase<Historie>, IHistorieRepository
    {
        public HistorieRepository(KvarteretDbContext context, ILogger<HistorieRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Historie entity) => _context.historie.Add(entity);

        public new void Update(Historie entity) => _context.historie.Update(entity);

        public Task<Historie?> Get(int id) =>
            _context.historie.FirstOrDefaultAsync(h => h.id == id);

        public Task<List<Historie>> GetAllForPerson(int personalId) =>
            _context.historie
                .Where(entity => entity.id_personal == personalId)
                .OrderByDescending(x => x.semester)
                .ToListAsync();

        public Task<List<Historie>> GetAllForGroup(int gruppeId) =>
            _context.historie
                .Where(entity => entity.id_gruppe == gruppeId)
                .ToListAsync();

        public Task<Dictionary<int, Verv>> GetVervByIds(HashSet<int> ids) =>
            _context.verv
                .AsNoTracking()
                .Where(v => ids.Contains(v.id))
                .ToDictionaryAsync(verv => verv.id);

        public Task<Dictionary<int, Grupper>> GetGrupperByIds(HashSet<int> ids) =>
            _context.grupper
                .AsNoTracking()
                .Where(g => ids.Contains(g.id))
                .ToDictionaryAsync(gruppe => gruppe.id);

        public Task<Dictionary<int, Personal>> GetPersonalByIds(HashSet<int> ids) =>
            _context.personal
                .AsNoTracking()
                .Where(p => ids.Contains(p.id))
                .ToDictionaryAsync(personal => personal.id);

        public async Task<Dictionary<int, List<Personal_Kort>>> GetPersonalKortByPersonalIds(HashSet<int> ids)
        {
            var kort = await _context.personal_kort
                .AsNoTracking()
                .Where(k => ids.Contains(k.id_personal))
                .ToListAsync();

            return kort
                .GroupBy(k => k.id_personal)
                .ToDictionary(group => group.Key, group => group.ToList());
        }

        public Task<bool> Exists(int personalId, int gruppeId, int semester) =>
            _context.historie.AnyAsync(x =>
                x.id_personal == personalId &&
                x.id_gruppe == gruppeId &&
                x.semester == semester);

        public Task<bool> HasHistoryInGroup(int personalId, int gruppeId) =>
            _context.historie.AnyAsync(h => h.id_personal == personalId && h.id_gruppe == gruppeId);

        public Task<int> GetPingvinPoengSum(int personalId)
        {
            return _context.historie
                .Where(entity => entity.id_personal == personalId && entity.signert_kontrakt)
                .SumAsync(e => e.verv.pingvinpoeng);
        }

        public Task<List<Historie>> GetActiveHistorieForPerson(int personalId, int semester)
        {
            return _context.historie
                .Where(h => h.id_personal == personalId && h.signert_kontrakt && h.semester == semester)
                .Include(h => h.verv)
                .Include(h => h.gruppe)
                .ToListAsync();
        }

        public Task<List<Historie>> GetHistorieForPeople(HashSet<int> ids, int? semester = null)
        {
            var query = _context.historie.Where(entity => ids.Contains(entity.id_personal));
            if (semester.HasValue)
            {
                query = query.Where(entity => entity.semester == semester.Value);
            }

            return query.ToListAsync();
        }

        public void Remove(Historie entity) => _context.historie.Remove(entity);
    }
}
