#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Verv;
using KvarteretBackend.Models.Database;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Verv
{
    public interface IVervService
    {
        Task<int> Add(Db.Verv entity);
        Task Update(Db.Verv entity);
        Task<Db.Verv?> Get(int id);
        Task<List<Db.Verv>> GetAll();
        Task<List<Db.Verv>> GetAllForGroup(int gruppeId);
        Task Remove(Db.Verv entity);
    }

    public class VervService : IVervService
    {
        private readonly IVervRepository _vervRepository;

        public VervService(IVervRepository vervRepository)
        {
            _vervRepository = vervRepository;
        }

        public async Task<int> Add(Db.Verv entity)
        {
            _vervRepository.Add(entity);
            var result = await _vervRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add verv");
            }
            return entity.id;
        }

        public async Task Update(Db.Verv entity)
        {
            _vervRepository.Update(entity);
            var result = await _vervRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update verv");
            }
        }

        public Task<Db.Verv?> Get(int id) => _vervRepository.Get(id);

        public Task<List<Db.Verv>> GetAll() => _vervRepository.GetAll();

        public async Task<List<Db.Verv>> GetAllForGroup(int gruppeId)
        {
            var verv = await _vervRepository.GetAllForGroup(gruppeId);
            if (!verv.Any())
            {
                return new List<Db.Verv>();
            }

            var lastUsed = new Dictionary<int, int>();
            foreach (var v in verv)
            {
                lastUsed[v.id] = await GetLastUsedSemester(v.id);
            }

            return verv
                .OrderByDescending(v => lastUsed[v.id])
                .ThenByDescending(x => x.pingvinpoeng)
                .ToList();
        }

        public async Task Remove(Db.Verv entity)
        {
            _vervRepository.Remove(entity);
            var result = await _vervRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove verv");
            }
        }

        private async Task<int> GetLastUsedSemester(int id)
        {
            var semesters = await _vervRepository.GetHistorieForVerv(id);
            if (semesters.Any())
            {
                return semesters
                    .OrderByDescending(x => x.semester)
                    .Select(x => x.semester)
                    .First();
            }
            return 0;
        }
    }
}
