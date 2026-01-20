#nullable enable
using System.Collections.Generic;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Kurs;
using KvarteretBackend.Models.Database;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Kurs
{
    public interface IKursService
    {
        int Add(Db.Kurs entity);
        void Update(Db.Kurs entity);
        Db.Kurs? Get(int id);
        List<Db.Kurs> GetAll();
        void Remove(Db.Kurs entity);
        bool NameExists(string name, int? excludeId = null);
        List<Db.Grupper> GetAssociatedGrupper(int kursId);
    }

    public class KursService : IKursService
    {
        private readonly IKursRepository _kursRepository;

        public KursService(IKursRepository kursRepository)
        {
            _kursRepository = kursRepository;
        }

        public int Add(Db.Kurs entity)
        {
            if (NameExists(entity.navn))
            {
                throw new DuplicateException("Db.Kurs", entity.navn);
            }

            _kursRepository.Add(entity);
            var result = _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add kurs");
            }

            return entity.id;
        }

        public void Update(Db.Kurs entity)
        {
            _kursRepository.Update(entity);
            var result = _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update kurs");
            }
        }

        public Db.Kurs? Get(int id) => _kursRepository.Get(id);

        public List<Db.Kurs> GetAll() => _kursRepository.GetAll();

        public void Remove(Db.Kurs entity)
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

        public List<Db.Grupper> GetAssociatedGrupper(int kursId) =>
            _kursRepository.GetAssociatedGrupper(kursId);
    }
}
