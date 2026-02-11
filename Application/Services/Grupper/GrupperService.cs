#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Grupper;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Grupper
{
    public interface IGrupperService
    {
        Task<int> Add(Db.Grupper entity);
        Task Update(Db.Grupper entity);
        ValueTask<Db.Grupper?> Get(int id);
        Task<List<Db.Grupper>> GetAll();
        Task Remove(Db.Grupper entity);
        Task<bool> NameExists(string name, int? excludeId = null);
        Task<bool> GroupExists(int id);
        Task<bool> UserExists(int id);
        Task<bool> GroupAdminExists(int gruppeId, int userId);
        Task<bool> AnyGroupAdminForUser(int userId);
        Task<List<Db.Grupper_Admin_Kobling>> GetAssociatedGroupAdmins(int gruppeId);
        Task<List<Db.Verv>> GetAssociatedVerv(int gruppeId);
        Task<List<Db.GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId);
        Task AddGroupAdmin(int gruppeId, int userId);
        Task RemoveGroupAdmin(int gruppeId, int userId);
        Task RemoveGroupsFromAdmin(int userId);
        Task<List<Db.Kurs>> GetAssociatedKurs(int gruppeId);
        Task<bool> GroupKursExists(int gruppeId, int kursId);
        Task AddGroupKurs(int gruppeId, int kursId);
        Task RemoveGroupKurs(int gruppeId, int kursId);
    }

    public class GrupperService : IGrupperService
    {
        private readonly IGrupperRepository _grupperRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public GrupperService(IGrupperRepository grupperRepository, UserManager<ApplicationUser> userManager)
        {
            _grupperRepository = grupperRepository;
            _userManager = userManager;
        }

        public async Task<int> Add(Db.Grupper entity)
        {
            if (await NameExists(entity.navn))
            {
                throw new DuplicateException("Gruppe", entity.navn);
            }

            _grupperRepository.Add(entity);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add gruppe");
            }

            return entity.id;
        }

        public async Task Update(Db.Grupper entity)
        {
            _grupperRepository.Update(entity);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update gruppe");
            }
        }

        public ValueTask<Db.Grupper?> Get(int id) => _grupperRepository.Get(id);

        public Task<List<Db.Grupper>> GetAll() => _grupperRepository.GetAll();

        public async Task Remove(Db.Grupper entity)
        {
            _grupperRepository.Remove(entity);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppe");
            }
        }

        public Task<bool> NameExists(string name, int? excludeId = null) =>
            _grupperRepository.NameExists(name, excludeId);

        public Task<bool> GroupExists(int id) => _grupperRepository.GroupExists(id);

        public async Task<bool> UserExists(int id) =>
            await _userManager.FindByIdAsync(id.ToString()) != null;

        public Task<bool> GroupAdminExists(int gruppeId, int userId) =>
            _grupperRepository.GroupAdminExists(gruppeId, userId);

        public Task<bool> AnyGroupAdminForUser(int userId) =>
            _grupperRepository.AnyGroupAdminForUser(userId);

        public Task<List<Db.Grupper_Admin_Kobling>> GetAssociatedGroupAdmins(int gruppeId) =>
            _grupperRepository.GetAssociatedGroupAdmins(gruppeId);

        public Task<List<Db.Verv>> GetAssociatedVerv(int gruppeId) =>
            _grupperRepository.GetAssociatedVerv(gruppeId);

        public Task<List<Db.GrupperListItemForAssociatedGroups>> GetAssociatedGrupper(int userId) =>
            _grupperRepository.GetAssociatedGrupper(userId);

        public async Task AddGroupAdmin(int gruppeId, int userId)
        {
            _grupperRepository.AddGroupAdmin(gruppeId, userId);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add gruppeadmin");
            }
        }

        public async Task RemoveGroupAdmin(int gruppeId, int userId)
        {
            _grupperRepository.RemoveGroupAdmin(gruppeId, userId);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppeadmin");
            }
        }

        public async Task RemoveGroupsFromAdmin(int userId)
        {
            var connections = await _grupperRepository.GetGroupAdminConnections(userId);
            _grupperRepository.RemoveGroupAdminConnections(connections);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppeadmin groups");
            }
        }

        public Task<List<Db.Kurs>> GetAssociatedKurs(int gruppeId) =>
            _grupperRepository.GetAssociatedKurs(gruppeId);

        public Task<bool> GroupKursExists(int gruppeId, int kursId) =>
            _grupperRepository.GroupKursExists(gruppeId, kursId);

        public async Task AddGroupKurs(int gruppeId, int kursId)
        {
            _grupperRepository.AddGroupKurs(gruppeId, kursId);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add gruppe kurs");
            }
        }

        public async Task RemoveGroupKurs(int gruppeId, int kursId)
        {
            _grupperRepository.RemoveGroupKurs(gruppeId, kursId);
            var result = await _grupperRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove gruppe kurs");
            }
        }
    }
}
