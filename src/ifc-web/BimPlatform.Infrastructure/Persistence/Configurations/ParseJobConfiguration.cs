using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class ParseJobConfiguration : IEntityTypeConfiguration<ParseJob>
{
    public void Configure(EntityTypeBuilder<ParseJob> b)
    {
        b.ToTable("ParseJobs");
        b.HasKey(j => j.VersionId);
        b.Property(j => j.VersionId).ValueGeneratedNever();
        b.Property(j => j.Position).UseIdentityAlwaysColumn();
        b.HasIndex(j => j.Position).IsUnique();

        b.HasOne<ModelVersion>()
            .WithOne()
            .HasForeignKey<ParseJob>(j => j.VersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
