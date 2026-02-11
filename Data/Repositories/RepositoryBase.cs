using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Data.Repositories
{
    /// <summary>
    /// Base repository providing common data access operations.
    /// </summary>
    public abstract class RepositoryBase<TEntity> where TEntity : class
    {
        protected readonly KvarteretDbContext _context;
        protected readonly DbSet<TEntity> _dbSet;
        protected readonly ILogger _logger;

        protected RepositoryBase(KvarteretDbContext context, ILogger logger)
        {
            _context = context;
            _dbSet = context.Set<TEntity>();
            _logger = logger;
        }

        /// <summary>
        /// Gets an entity by its ID.
        /// </summary>
        public virtual async Task<TEntity?> GetById(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        /// <summary>
        /// Gets all entities of this type.
        /// </summary>
        public virtual async Task<List<TEntity>> GetAll()
        {
            return await _dbSet.ToListAsync();
        }

        /// <summary>
        /// Adds a new entity to the database.
        /// </summary>
        public virtual async Task<TEntity> Add(TEntity entity)
        {
            await _dbSet.AddAsync(entity);
            return entity;
        }

        /// <summary>
        /// Updates an existing entity.
        /// </summary>
        public virtual void Update(TEntity entity)
        {
            _dbSet.Update(entity);
        }

        /// <summary>
        /// Deletes an entity from the database.
        /// </summary>
        public virtual void Delete(TEntity entity)
        {
            _dbSet.Remove(entity);
        }

        /// <summary>
        /// Checks if an entity with the given ID exists.
        /// </summary>
        public virtual async Task<bool> Exists(int id)
        {
            var entity = await _dbSet.FindAsync(id);
            return entity != null;
        }

        /// <summary>
        /// Exposes IQueryable for complex queries.
        /// </summary>
        protected IQueryable<TEntity> Query()
        {
            return _dbSet.AsQueryable();
        }

        /// <summary>
        /// Saves all pending changes to the database.
        /// </summary>
        public virtual async Task<int> SaveChanges()
        {
            return await _context.SaveChangesAsync();
        }
    }
}
