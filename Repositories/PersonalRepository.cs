using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Repositories
{
    public class PersonalRepository : IPersonalRepository
    {
        private readonly KvarteretDbContext _context;
        private readonly DbSet<Personal> _dbSet;

        public PersonalRepository(KvarteretDbContext context)
        {
            _context = context;
            _dbSet = _context.personal;
        }

        public Task<bool> EmailExistsAsync(string email) =>
            _dbSet.AnyAsync(x => x.epost == email);

        public Task AddAsync(Personal entity) => _dbSet.AddAsync(entity).AsTask();

        public Task<Personal?> FindAsync(int id) => _dbSet.FindAsync(id).AsTask();

        public Task<Personal?> FindNoTrackingAsync(int id) =>
            _dbSet.AsNoTracking().FirstOrDefaultAsync(e => e.id == id);

        public Task<List<PersonalListItemModel>> GetAllListItemsAsync() =>
            _dbSet
                .OrderByDescending(x => x.opprettet)
                .Select(entity =>
                    new PersonalListItemModel(entity.id, entity.fornavn, entity.etternavn, entity.fodselsdato,
                        entity.telefon))
                .ToListAsync();

        public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

        public void Update(Personal entity) => _dbSet.Update(entity);

        public void Remove(Personal entity) => _dbSet.Remove(entity);

        public void RemoveRange<T>(IEnumerable<T> entities) where T : class => _context.RemoveRange(entities);

        public Task<List<Historie>> GetHistorieByPersonalAsync(int personalId) =>
            _context.historie
                .Where(entity => entity.id_personal == personalId)
                .OrderByDescending(x => x.semester)
                .ToListAsync();

        public Task<List<Historie_Kurs>> GetHistorieKursByPersonalAsync(int personalId) =>
            _context.historie_kurs
                .Where(entity => entity.id_personal == personalId)
                .ToListAsync();

        public Task<List<Personal_Kort>> GetPersonalKortByPersonalAsync(int personalId) =>
            _context.personal_kort
                .Where(entity => entity.id_personal == personalId)
                .ToListAsync();

        public Task<List<PersonalFil>> GetPersonalFilByPersonalAsync(int personalId) =>
            _context.personal_fil
                .Where(entity => entity.id_personal == personalId)
                .ToListAsync();

        public Task<List<Personal_Bilde>> GetPersonalBildeByPersonalAsync(int personalId) =>
            _context.personal_bilde
                .Where(entity => entity.id_personal == personalId)
                .ToListAsync();

        public Task<List<Paarorende>> GetPaarorendeByPersonalAsync(int personalId) =>
            _context.paarorende
                .Where(entity => entity.id_personal == personalId)
                .ToListAsync();

        public Task<int> GetPingvinSumAsync(int personalId) =>
            _context.historie
                .Where(entity => entity.id_personal == personalId && entity.signert_kontrakt)
                .SumAsync(e => e.verv.pingvinpoeng);

        public Grupper? FindGruppe(int id) => _context.grupper.Find(id);

        public Verv? FindVerv(int id) => _context.verv.Find(id);

        public Task<Personal?> GetPersonalWithHistorieByEmailAsync(string email) =>
            _context.personal
                .Where(p => p.epost == email)
                .Include(p => p.historie)
                    .ThenInclude(h => h.gruppe)
                .Include(p => p.historie)
                    .ThenInclude(h => h.verv)
                .FirstOrDefaultAsync();

        public Task<Personal_Kort?> FindPersonalKortAsync(int id) => _context.personal_kort.FindAsync(id).AsTask();

        public Task AddPersonalKortAsync(Personal_Kort entity) => _context.personal_kort.AddAsync(entity).AsTask();

        public void RemovePersonalKort(Personal_Kort entity) => _context.personal_kort.Remove(entity);

        public Task<bool> PersonalHasHistorieInGroupAsync(int personalId, int gruppeId) =>
            _context.historie.AnyAsync(x => x.id_personal == personalId && x.id_gruppe == gruppeId);
    }
}
