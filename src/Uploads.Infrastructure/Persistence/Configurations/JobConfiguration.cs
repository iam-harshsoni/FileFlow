using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Uploads.Core.Entities;

namespace Uploads.Infrastructure.Persistence.Configurations
{
    public class JobConfiguration : IEntityTypeConfiguration<Job>
    {
        public void Configure(EntityTypeBuilder<Job> b)
        {
            b.ToTable("jobs");
            b.HasKey(x => x.Id);

            b.Property(x => x.JobNo).IsRequired().HasMaxLength(50);
            b.Property(x => x.PartyName).IsRequired().HasMaxLength(200);
            b.Property(x => x.CreatedByUserId).IsRequired().HasMaxLength(100);

            b.HasIndex(x => x.JobNo).IsUnique();
        }
    }
}
