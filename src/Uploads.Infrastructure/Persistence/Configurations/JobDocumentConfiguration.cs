using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;
using Uploads.Core.Entities;

namespace Uploads.Infrastructure.Persistence.Configurations
{
    public class JobDocumentConfiguration : IEntityTypeConfiguration<JobDocument>
    {
        public void Configure(EntityTypeBuilder<JobDocument> b)
        {
            b.ToTable("job_document");
            b.HasKey(x => x.Id);

            b.Property(x => x.FileName).IsRequired().HasMaxLength(260);
            b.Property(x => x.ContentType).IsRequired().HasMaxLength(150);
            b.Property(x => x.BlobName).IsRequired().HasMaxLength(200);
            b.Property(x => x.FailureReason).IsRequired().HasMaxLength(1000);

            // Store enums as text. Easy to read in the DB.
            b.Property(x => x.DocumentType).HasConversion<string>().HasMaxLength(30);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);

            b.HasOne(x => x.Job)
               .WithMany(x => x.Documents)
               .HasForeignKey(x => x.JobId)
               .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.BlobName).IsUnique();
            b.HasIndex(x => x.BatchId);

            // Used by cleanup job 1 and by auto-resume query.
            b.HasIndex(x => new { x.Status, x.CreatedAtUtc });

        }
    }
}
