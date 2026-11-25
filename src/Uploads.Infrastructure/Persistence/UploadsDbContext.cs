using Microsoft.EntityFrameworkCore;
using Uploads.Core.Entities;

namespace Uploads.Infrastructure.Persistence
{
    public class UploadsDbContext(DbContextOptions options) : DbContext(options)
    {
        public DbSet<Job> Jobs                 => Set<Job>();
        public DbSet<JobDocument> JobDocuments => Set<JobDocument>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(UploadsDbContext).Assembly);
        }
    }
}
