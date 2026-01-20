#nullable enable
using System.Collections.Generic;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Kurs;
using KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services
{
    public interface IKursService
    {
        int Add(Kurs entity);
        void Update(Kurs entity);
        Kurs? Get(int id);
        List<Kurs> GetAll();
        void Remove(Kurs entity);
        bool NameExists(string name, int? excludeId = null);
        List<Grupper> GetAssociatedGrupper(int kursId);
    }

    public class KursService : IKursService
    {
        private readonly IKursRepository _kursRepository;

        public KursService(IKursRepository kursRepository)
        {
            _kursRepository = kursRepository;
        }

        public int Add(Kurs entity)
        {
            if (NameExists(entity.navn))
            {
                throw new DuplicateException("Kurs", entity.navn);
            }

            _kursRepository.Add(entity);
            var result = _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add kurs");
            }

            return entity.id;
        }

        public void Update(Kurs entity)
        {
            _kursRepository.Update(entity);
            var result = _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update kurs");
            }
        }

        public Kurs? Get(int id) => _kursRepository.Get(id);

        public List<Kurs> GetAll() => _kursRepository.GetAll();

        public void Remove(Kurs entity)
        {
            _kursRepository.Remove(entity);
            var result = _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove kurs");
            }
        }

        public bool NameExists(string name, int? excludeId = null) =>
            _kursRepository.NameExists(name, excludeId);

        public List<Grupper> GetAssociatedGrupper(int kursId) =>
            _kursRepository.GetAssociatedGrupper(kursId);
    }
}
