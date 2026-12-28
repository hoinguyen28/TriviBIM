using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class IfcModelConfiguration : IEntityTypeConfiguration<IfcModel>
{
    public void Configure(EntityTypeBuilder<IfcModel> b)
    {
        b.HasKey(m => m.Id);
        b.Property(m => m.SchemaVersion).IsRequired().HasMaxLength(20);
        b.Property(m => m.ProjectName).HasMaxLength(IfcTextLimits.Name);
        b.Property(m => m.SiteName).HasMaxLength(IfcTextLimits.Name);
        b.Property(m => m.BuildingName).HasMaxLength(IfcTextLimits.Name);
        b.Property(m => m.ElementCount).IsRequired();

        b.HasMany(m => m.Elements)
            .WithOne(e => e.Model)
            .HasForeignKey(e => e.ModelId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(m => m.VersionId).IsUnique();
    }
}
