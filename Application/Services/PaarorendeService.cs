#nullable enable
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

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
        private readonly KvarteretDbContext _context;

        public PaarorendeService(KvarteretDbContext context)
        {
            _context = context;
        }

        public int Add(Paarorende entity)
        {
            _context.paarorende.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add paarorende");
            }
            return entity.id;
        }

        public void Update(Paarorende entity)
        {
            _context.paarorende.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update paarorende");
            }
        }

        public Paarorende? Get(int id) => _context.paarorende.Find(id);

        public List<Paarorende> GetAllForPerson(int personalId) =>
            _context.paarorende.Where(entity => entity.id_personal == personalId).ToList();

        public void Remove(Paarorende entity)
        {
            _context.paarorende.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove paarorende");
            }
        }
    }
}
