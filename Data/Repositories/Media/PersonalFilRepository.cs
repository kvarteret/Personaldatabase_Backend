using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Media
{
    public interface IPersonalFilRepository
    {
        Task<bool> FileExistsForPerson(int personalId, string filename);
        void Add(Db.PersonalFil fil);
        Task<Db.PersonalFil?> GetById(int id);
        Task<List<Db.PersonalFil>> GetAllForPerson(int personalId);
        Task<List<Db.PersonalFil>> GetAll();
        void Remove(Db.PersonalFil fil);
        Task<int> SaveChanges();
    }

    public class PersonalFilRepository : RepositoryBase<Db.PersonalFil>, IPersonalFilRepository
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

        public new void Add(Db.PersonalFil fil) => _context.personal_fil.Add(fil);

        public new Task<Db.PersonalFil?> GetById(int id) => _context.personal_fil.FindAsync(id).AsTask();

        public Task<List<Db.PersonalFil>> GetAllForPerson(int personalId) =>
            _context.personal_fil.Where(f => f.id_personal == personalId).ToListAsync();

        public new Task<List<Db.PersonalFil>> GetAll() => _context.personal_fil.ToListAsync();

        public void Remove(Db.PersonalFil fil) => _context.personal_fil.Remove(fil);
    }
}
