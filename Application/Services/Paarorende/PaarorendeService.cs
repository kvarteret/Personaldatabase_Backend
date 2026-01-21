#nullable enable
using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Paarorende;
using KvarteretBackend.Models.Database;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Paarorende
{
    public interface IPaarorendeService
    {
        Task<int> Add(Db.Paarorende entity);
        Task Update(Db.Paarorende entity);
        Task<Db.Paarorende?> Get(int id);
        Task<List<Db.Paarorende>> GetAllForPerson(int personalId);
        Task Remove(Db.Paarorende entity);
    }

    public class PaarorendeService : IPaarorendeService
    {
        private readonly IPaarorendeRepository _paarorendeRepository;

        public PaarorendeService(IPaarorendeRepository paarorendeRepository)
        {
            _paarorendeRepository = paarorendeRepository;
        }

        public async Task<int> Add(Db.Paarorende entity)
        {
            _paarorendeRepository.Add(entity);
            var result = await _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add paarorende");
            }
            return entity.id;
        }

        public async Task Update(Db.Paarorende entity)
        {
            _paarorendeRepository.Update(entity);
            var result = await _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update paarorende");
            }
        }

        public Task<Db.Paarorende?> Get(int id) => _paarorendeRepository.Get(id);

        public Task<List<Db.Paarorende>> GetAllForPerson(int personalId) =>
            _paarorendeRepository.GetAllForPerson(personalId);

        public async Task Remove(Db.Paarorende entity)
        {
            _paarorendeRepository.Remove(entity);
            var result = await _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove paarorende");
            }
        }
    }
}
