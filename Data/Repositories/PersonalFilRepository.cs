using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Data.Repositories
{
    public interface IPersonalFilRepository
    {
        Task<bool> FileExistsForPerson(int personalId, string filename);
        void Add(PersonalFil fil);
        Task<PersonalFil?> GetById(int id);
        Task<List<PersonalFil>> GetAllForPerson(int personalId);
        Task<List<PersonalFil>> GetAll();
        void Remove(PersonalFil fil);
        Task<int> SaveChanges();
    }

    public class PersonalFilRepository : RepositoryBase<PersonalFil>, IPersonalFilRepository
    {
        public PersonalFilRepository(KvarteretDbContext context, ILogger<PersonalFilRepository> logger)
            : base(context, logger)
        {
        }

        public Task<bool> FileExistsForPerson(int personalId, string filename)
        {
            return _context.personal_fil
                .AnyAsync(f => f.id_personal == personalId && f.filename == filename);
        }

        public new void Add(PersonalFil fil) => _context.personal_fil.Add(fil);

        public new Task<PersonalFil?> GetById(int id) => _context.personal_fil.FindAsync(id).AsTask();

        public Task<List<PersonalFil>> GetAllForPerson(int personalId) =>
            _context.personal_fil.Where(f => f.id_personal == personalId).ToListAsync();

        public new Task<List<PersonalFil>> GetAll() => _context.personal_fil.ToListAsync();

        public void Remove(PersonalFil fil) => _context.personal_fil.Remove(fil);
    }
}
