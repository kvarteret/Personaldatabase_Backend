using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Data.Repositories;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Data.Repositories.Grupper
{
    public interface IGrupperRepository
    {
        void Add(Db.Grupper entity);
        void Update(Db.Grupper entity);
        ValueTask<Db.Grupper?> Get(int id);
        Task<List<Db.Grupper>> GetAll();
        void Remove(Db.Grupper entity);
        Task<bool> NameExists(string name, int? excludeId = null);
        Task<bool> GroupExists(int id);
        Task<bool> GroupAdminExists(int gruppeId, int userId);
        Task<bool> AnyGroupAdminForUser(int userId);
        Task<List<Db.Grupper_Admin_Kobling>> GetAssociatedGroupAdmins(int gruppeId);
        Task<List<Db.Verv>> GetAssociatedVerv(int gruppeId);
        Task<List<Db.GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId);
        void AddGroupAdmin(int gruppeId, int userId);
        void RemoveGroupAdmin(int gruppeId, int userId);
        Task<List<Db.Grupper_Admin_Kobling>> GetGroupAdminConnections(int userId);
        void RemoveGroupAdminConnections(List<Db.Grupper_Admin_Kobling> connections);
        Task<List<Db.Kurs>> GetAssociatedKurs(int gruppeId);
        Task<bool> GroupKursExists(int gruppeId, int kursId);
        void AddGroupKurs(int gruppeId, int kursId);
        void RemoveGroupKurs(int gruppeId, int kursId);
        Task<int> SaveChanges();
    }

    public class GrupperRepository : RepositoryBase<Db.Grupper>, IGrupperRepository
    {
        public GrupperRepository(KvarteretDbContext context, ILogger<GrupperRepository> logger)
            : base(context, logger)
        {
        }

        public new void Add(Db.Grupper entity) => _context.grupper.Add(entity);

        public new void Update(Db.Grupper entity) => _context.grupper.Update(entity);

        public ValueTask<Db.Grupper?> Get(int id) => _context.grupper.FindAsync(id);

        public new Task<List<Db.Grupper>> GetAll() =>
            _context.grupper.OrderBy(x => x.navn).ToListAsync();

        public void Remove(Db.Grupper entity) => _context.grupper.Remove(entity);

        public Task<bool> NameExists(string name, int? excludeId = null)
        {
            return _context.grupper.AsNoTracking()
                .AnyAsync(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
        }

        public Task<bool> GroupExists(int id) =>
            _context.grupper.AsNoTracking().AnyAsync(e => e.id == id);

        public Task<bool> GroupAdminExists(int gruppeId, int userId) =>
            _context.grupper_admin_kobling.AsNoTracking()
                .AnyAsync(e => e.id_gruppe == gruppeId && e.id_user == userId);

        public Task<bool> AnyGroupAdminForUser(int userId) =>
            _context.grupper_admin_kobling.AsNoTracking()
                .AnyAsync(e => e.id_user == userId);

        public Task<List<Db.Grupper_Admin_Kobling>> GetAssociatedGroupAdmins(int gruppeId) =>
            _context.grupper_admin_kobling.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        public Task<List<Db.Verv>> GetAssociatedVerv(int gruppeId) =>
            _context.verv.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        public async Task<List<Db.GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId)
        {
            var connections = await _context.grupper_admin_kobling
                .Where(x => x.id_user == userId)
                .ToListAsync();

            var groupIds = connections.Select(c => c.id_gruppe).ToHashSet();
            return await _context.grupper
                .Where(g => groupIds.Contains(g.id))
                .Select(g => new Db.GrupperListItemForAssociatedGroups(g.id, g.navn))
                .ToListAsync();
        }

        public void AddGroupAdmin(int gruppeId, int userId) =>
            _context.grupper_admin_kobling.Add(new Db.Grupper_Admin_Kobling(userId, gruppeId));

        public void RemoveGroupAdmin(int gruppeId, int userId) =>
            _context.grupper_admin_kobling.Remove(new Db.Grupper_Admin_Kobling(userId, gruppeId));

        public Task<List<Db.Grupper_Admin_Kobling>> GetGroupAdminConnections(int userId) =>
            _context.grupper_admin_kobling.Where(e => e.id_user == userId).ToListAsync();

        public void RemoveGroupAdminConnections(List<Db.Grupper_Admin_Kobling> connections) =>
            _context.grupper_admin_kobling.RemoveRange(connections);

        public Task<List<Db.Kurs>> GetAssociatedKurs(int gruppeId) =>
            _context.grupper_kurs_kobling
                .Where(x => x.id_gruppe == gruppeId)
                .Join(_context.kurs,
                    kobling => kobling.id_kurs,
                    kurs => kurs.id,
                    (kobling, kurs) => kurs)
                .ToListAsync();

        public Task<bool> GroupKursExists(int gruppeId, int kursId) =>
            _context.grupper_kurs_kobling.AsNoTracking()
                .AnyAsync(e => e.id_gruppe == gruppeId && e.id_kurs == kursId);

        public void AddGroupKurs(int gruppeId, int kursId) =>
            _context.grupper_kurs_kobling.Add(new Db.Grupper_Kurs_Kobling(kursId, gruppeId));

        public void RemoveGroupKurs(int gruppeId, int kursId) =>
            _context.grupper_kurs_kobling.Remove(new Db.Grupper_Kurs_Kobling(kursId, gruppeId));
    }
}
