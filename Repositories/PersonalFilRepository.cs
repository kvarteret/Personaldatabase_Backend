using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Repositories
{
    public class PersonalFilRepository : IPersonalFilRepository
    {
        private readonly KvarteretDbContext _context;

        public PersonalFilRepository(KvarteretDbContext context)
        {
            _context = context;
        }

        public Task<PersonalFil?> FindAsync(int id) => _context.personal_fil.FindAsync(id).AsTask();

        public Task<List<PersonalFil>> GetAllByPersonalAsync(int personalId) =>
            _context.personal_fil.Where(entity => entity.id_personal == personalId).ToListAsync();

        public Task<List<PersonalFil>> GetAllAsync() => _context.personal_fil.ToListAsync();

        public Task<bool> AnyAsync(int personalId, string filename) =>
            _context.personal_fil.AnyAsync(x => x.id_personal == personalId && x.filename == filename);

        public Task AddAsync(PersonalFil entity) => _context.personal_fil.AddAsync(entity).AsTask();

        public void Update(PersonalFil entity) => _context.personal_fil.Update(entity);

        public void Remove(PersonalFil entity) => _context.personal_fil.Remove(entity);

        public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

        public int SaveChanges() => _context.SaveChanges();
    }
}
