using KvarteretBackend.Data;

namespace KvarteretBackend.Controllers.Database
{
    public class DatabaseController : KvarteretController
    {
        protected KvarteretDbContext _context;

        public DatabaseController(KvarteretDbContext context)
        {
            this._context = context;
        }
    }
}