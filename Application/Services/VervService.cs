#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Verv;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services
{
    public interface IVervService
    {
        Task<int> Add(Verv entity);
        Task Update(Verv entity);
        Task<Verv?> Get(int id);
        Task<List<Verv>> GetAll();
        Task<List<Verv>> GetAllForGroup(int gruppeId);
        Task Remove(Verv entity);
    }

    public class VervService : IVervService
    {
        private readonly IVervRepository _vervRepository;

        public VervService(IVervRepository vervRepository)
        {
            _vervRepository = vervRepository;
        }

        public async Task<int> Add(Verv entity)
        {
            _vervRepository.Add(entity);
            var result = await _vervRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add verv");
            }
            return entity.id;
        }

        public async Task Update(Verv entity)
        {
            _vervRepository.Update(entity);
            var result = await _vervRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update verv");
            }
        }

        public Task<Verv?> Get(int id) => _vervRepository.Get(id);

        public Task<List<Verv>> GetAll() => _vervRepository.GetAll();

        public async Task<List<Verv>> GetAllForGroup(int gruppeId)
        {
            var verv = await _vervRepository.GetAllForGroup(gruppeId);
            if (!verv.Any())
            {
                return new List<Verv>();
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

        public async Task Remove(Verv entity)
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
