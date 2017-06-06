using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Models
{
    public class KvarteretDBContext : DbContext
    {
        public DbSet<Personal> Personal { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder.UseMySql("server=dev.duodomain.no;port=3306;uid=root;pwd=Duo1duo2;database=persdb_clone;Allow User Variables=True;");
    }
}