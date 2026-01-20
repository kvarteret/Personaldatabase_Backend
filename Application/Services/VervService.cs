#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using Microsoft.EntityFrameworkCore;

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
        private readonly KvarteretDbContext _context;

        public VervService(KvarteretDbContext context)
        {
            _context = context;
        }

        public async Task<int> Add(Verv entity)
        {
            _context.verv.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to add verv");
            }
            return entity.id;
        }

        public Task Update(Verv entity)
        {
            _context.verv.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to update verv");
            }
            return Task.CompletedTask;
        }

        public Task<Verv?> Get(int id) =>
            _context.verv.FirstOrDefaultAsync(v => v.id == id);

        public Task<List<Verv>> GetAll() =>
            _context.verv.ToListAsync();

        public async Task<List<Verv>> GetAllForGroup(int gruppeId)
        {
            var verv = await _context.verv
                .Where(x => x.id_gruppe == gruppeId)
                .ToListAsync();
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

        public Task Remove(Verv entity)
        {
            _context.verv.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0)
            {
                throw new BusinessRuleException("Failed to remove verv");
            }
            return Task.CompletedTask;
        }

        private async Task<int> GetLastUsedSemester(int id)
        {
            var semesters = await _context.historie
                .Where(x => x.id_verv == id)
                .ToListAsync();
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
