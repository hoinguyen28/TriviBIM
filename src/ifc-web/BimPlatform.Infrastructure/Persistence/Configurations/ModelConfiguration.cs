using BimPlatform.Application.Models.Rules;
using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class ModelConfiguration : IEntityTypeConfiguration<Model>
{
    public void Configure(EntityTypeBuilder<Model> b)
    {
        b.ToTable("Models");
        b.HasKey(m => m.Id);
        b.Property(m => m.Name).IsRequired().HasMaxLength(ModelRuleExtensions.MaxNameLength);
        // The same order on every database server, with accented letters next to their plain ones.
        b.Property(m => m.NormalizedName).IsRequired().UseCollation("und-x-icu");

        b.HasMany(m => m.Versions)
            .WithOne(v => v.Model)
            .HasForeignKey(v => v.ModelId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(m => new { m.ProjectId, m.NormalizedName }).IsUnique();
    }
}
