#nullable enable
using System.Collections.Generic;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Paarorende;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services
{
    public interface IPaarorendeService
    {
        int Add(Paarorende entity);
        void Update(Paarorende entity);
        Paarorende? Get(int id);
        List<Paarorende> GetAllForPerson(int personalId);
        void Remove(Paarorende entity);
    }

    public class PaarorendeService : IPaarorendeService
    {
        private readonly IPaarorendeRepository _paarorendeRepository;

        public PaarorendeService(IPaarorendeRepository paarorendeRepository)
        {
            _paarorendeRepository = paarorendeRepository;
        }

        public int Add(Paarorende entity)
        {
            _paarorendeRepository.Add(entity);
            var result = _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add paarorende");
            }
            return entity.id;
        }

        public void Update(Paarorende entity)
        {
            _paarorendeRepository.Update(entity);
            var result = _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update paarorende");
            }
        }

        public Paarorende? Get(int id) => _paarorendeRepository.Get(id);

        public List<Paarorende> GetAllForPerson(int personalId) =>
            _paarorendeRepository.GetAllForPerson(personalId);

        public void Remove(Paarorende entity)
        {
            _paarorendeRepository.Remove(entity);
            var result = _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove paarorende");
            }
        }
    }
}
