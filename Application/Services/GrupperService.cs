#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Application.Services
{
    public interface IGrupperService
    {
        Task<int> Add(Grupper entity);
        Task Update(Grupper entity);
        ValueTask<Grupper?> Get(int id);
        Task<List<Grupper>> GetAll();
        Task Remove(Grupper entity);
        Task<bool> NameExists(string name, int? excludeId = null);
        Task<bool> GroupExists(int id);
        Task<bool> UserExists(int id);
        Task<bool> GroupAdminExists(int gruppeId, int userId);
        Task<bool> AnyGroupAdminForUser(int userId);
        Task<List<Grupper_Admin_Kobling>> GetAssociatedGroupAdmins(int gruppeId);
        Task<List<Verv>> GetAssociatedVerv(int gruppeId);
        Task<List<GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId);
        Task AddGroupAdmin(int gruppeId, int userId);
        Task RemoveGroupAdmin(int gruppeId, int userId);
        Task RemoveGroupsFromAdmin(int userId);
        Task<List<Kurs>> GetAssociatedKurs(int gruppeId);
        Task<bool> GroupKursExists(int gruppeId, int kursId);
        Task AddGroupKurs(int gruppeId, int kursId);
        Task RemoveGroupKurs(int gruppeId, int kursId);
    }

    public class GrupperService : IGrupperService
    {
        private readonly KvarteretDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public GrupperService(KvarteretDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<int> Add(Grupper entity)
        {
            if (await NameExists(entity.navn))
            {
                throw new DuplicateException("Gruppe", entity.navn);
            }

            _context.grupper.Add(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add gruppe");
            }

            return entity.id;
        }

        public async Task Update(Grupper entity)
        {
            _context.grupper.Update(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update gruppe");
            }
        }

        public ValueTask<Grupper?> Get(int id) => _context.grupper.FindAsync(id);

        public Task<List<Grupper>> GetAll() =>
            _context.grupper.OrderBy(x => x.navn).ToListAsync();

        public async Task Remove(Grupper entity)
        {
            _context.grupper.Remove(entity);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppe");
            }
        }

        public Task<bool> NameExists(string name, int? excludeId = null)
        {
            return _context.grupper.AsNoTracking()
                .AnyAsync(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
        }

        public Task<bool> GroupExists(int id) =>
            _context.grupper.AsNoTracking().AnyAsync(e => e.id == id);

        public async Task<bool> UserExists(int id) =>
            await _userManager.FindByIdAsync(id.ToString()) != null;

        public Task<bool> GroupAdminExists(int gruppeId, int userId) =>
            _context.grupper_admin_kobling.AsNoTracking()
                .AnyAsync(e => e.id_gruppe == gruppeId && e.id_user == userId);

        public Task<bool> AnyGroupAdminForUser(int userId) =>
            _context.grupper_admin_kobling.AsNoTracking()
                .AnyAsync(e => e.id_user == userId);

        public Task<List<Grupper_Admin_Kobling>> GetAssociatedGroupAdmins(int gruppeId) =>
            _context.grupper_admin_kobling.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        public Task<List<Verv>> GetAssociatedVerv(int gruppeId) =>
            _context.verv.Where(x => x.id_gruppe == gruppeId).ToListAsync();

        public async Task<List<GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId)
        {
            var connections = await _context.grupper_admin_kobling
                .Where(x => x.id_user == userId)
                .ToListAsync();

            var groupIds = connections.Select(c => c.id_gruppe).ToHashSet();
            var groups = await _context.grupper
                .Where(g => groupIds.Contains(g.id))
                .Select(g => new GrupperListItemForAssociatedGroups(g.id, g.navn))
                .ToListAsync();

            return groups;
        }

        public async Task AddGroupAdmin(int gruppeId, int userId)
        {
            _context.grupper_admin_kobling.Add(new Grupper_Admin_Kobling(userId, gruppeId));
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add gruppeadmin");
            }
        }

        public async Task RemoveGroupAdmin(int gruppeId, int userId)
        {
            _context.grupper_admin_kobling.Remove(new Grupper_Admin_Kobling(userId, gruppeId));
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppeadmin");
            }
        }

        public async Task RemoveGroupsFromAdmin(int userId)
        {
            var connections = await _context.grupper_admin_kobling
                .Where(e => e.id_user == userId)
                .ToListAsync();

            _context.grupper_admin_kobling.RemoveRange(connections);
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppeadmin groups");
            }
        }

        public Task<List<Kurs>> GetAssociatedKurs(int gruppeId) =>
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

        public async Task AddGroupKurs(int gruppeId, int kursId)
        {
            _context.grupper_kurs_kobling.Add(new Grupper_Kurs_Kobling(kursId, gruppeId));
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add gruppe kurs");
            }
        }

        public async Task RemoveGroupKurs(int gruppeId, int kursId)
        {
            _context.grupper_kurs_kobling.Remove(new Grupper_Kurs_Kobling(kursId, gruppeId));
            var result = await _context.SaveChangesAsync();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppe kurs");
            }
        }
    }
}
