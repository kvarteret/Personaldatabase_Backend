#nullable enable
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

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
        private readonly KvarteretDbContext _context;

        public KursService(KvarteretDbContext context)
        {
            _context = context;
        }

        public int Add(Kurs entity)
        {
            if (NameExists(entity.navn))
            {
                throw new DuplicateException("Kurs", entity.navn);
            }

            _context.kurs.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add kurs");
            }

            return entity.id;
        }

        public void Update(Kurs entity)
        {
            _context.kurs.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update kurs");
            }
        }

        public Kurs? Get(int id) => _context.kurs.Find(id);

        public List<Kurs> GetAll() => _context.kurs.ToList();

        public void Remove(Kurs entity)
        {
            _context.kurs.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove kurs");
            }
        }

        public bool NameExists(string name, int? excludeId = null)
        {
            return _context.kurs.AsNoTracking()
                .Any(e => e.navn == name && (!excludeId.HasValue || e.id != excludeId.Value));
        }

        public List<Grupper> GetAssociatedGrupper(int kursId)
        {
            return _context.grupper_kurs_kobling
                .Where(x => x.id_kurs == kursId)
                .Join(_context.grupper,
                    kobling => kobling.id_gruppe,
                    gruppe => gruppe.id,
                    (kobling, gruppe) => gruppe)
                .ToList();
        }
    }
}
