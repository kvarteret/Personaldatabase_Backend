#nullable enable
using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Kurs;
using KvarteretBackend.Models.Database;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Kurs
{
    public interface IKursService
    {
        Task<int> Add(Db.Kurs entity);
        Task Update(Db.Kurs entity);
        Task<Db.Kurs?> Get(int id);
        Task<List<Db.Kurs>> GetAll();
        Task Remove(Db.Kurs entity);
        Task<bool> NameExists(string name, int? excludeId = null);
        Task<List<Db.Grupper>> GetAssociatedGrupper(int kursId);
    }

    public class KursService : IKursService
    {
        private readonly IKursRepository _kursRepository;

        public KursService(IKursRepository kursRepository)
        {
            _kursRepository = kursRepository;
        }

        public async Task<int> Add(Db.Kurs entity)
        {
            if (await NameExists(entity.navn))
            {
                throw new DuplicateException("Db.Kurs", entity.navn);
            }

            _kursRepository.Add(entity);
            var result = await _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add kurs");
            }

            return entity.id;
        }

        public async Task Update(Db.Kurs entity)
        {
            _kursRepository.Update(entity);
            var result = await _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update kurs");
            }
        }

        public Task<Db.Kurs?> Get(int id) => _kursRepository.Get(id);

        public Task<List<Db.Kurs>> GetAll() => _kursRepository.GetAll();

        public async Task Remove(Db.Kurs entity)
        {
            _kursRepository.Remove(entity);
            var result = await _kursRepository.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove kurs");
            }
        }

        public Task<bool> NameExists(string name, int? excludeId = null) =>
            _kursRepository.NameExists(name, excludeId);

        public Task<List<Db.Grupper>> GetAssociatedGrupper(int kursId) =>
            _kursRepository.GetAssociatedGrupper(kursId);
    }
}
