#nullable enable
using System.Collections.Generic;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Paarorende;
using KvarteretBackend.Models.Database;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Paarorende
{
    public interface IPaarorendeService
    {
        int Add(Db.Paarorende entity);
        void Update(Db.Paarorende entity);
        Db.Paarorende? Get(int id);
        List<Db.Paarorende> GetAllForPerson(int personalId);
        void Remove(Db.Paarorende entity);
    }

    public class PaarorendeService : IPaarorendeService
    {
        private readonly IPaarorendeRepository _paarorendeRepository;

        public PaarorendeService(IPaarorendeRepository paarorendeRepository)
        {
            _paarorendeRepository = paarorendeRepository;
        }

        public int Add(Db.Paarorende entity)
        {
            _paarorendeRepository.Add(entity);
            var result = _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add paarorende");
            }
            return entity.id;
        }

        public void Update(Db.Paarorende entity)
        {
            _paarorendeRepository.Update(entity);
            var result = _paarorendeRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update paarorende");
            }
        }

        public Db.Paarorende? Get(int id) => _paarorendeRepository.Get(id);

        public List<Db.Paarorende> GetAllForPerson(int personalId) =>
            _paarorendeRepository.GetAllForPerson(personalId);

        public void Remove(Db.Paarorende entity)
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
