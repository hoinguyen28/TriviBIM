using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class IfcElementConfiguration : IEntityTypeConfiguration<IfcElement>
{
    public void Configure(EntityTypeBuilder<IfcElement> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.Name).IsRequired().HasMaxLength(IfcTextLimits.Name);
        b.Property(e => e.Description).HasMaxLength(IfcTextLimits.Description);
        b.Property(e => e.ElementType).HasConversion<string>().IsRequired().HasMaxLength(100);
        b.Property(e => e.IfcType).IsRequired().HasMaxLength(100);
        b.Property(e => e.StoreyName).HasMaxLength(IfcTextLimits.Name);
        b.Property(e => e.Tag).HasMaxLength(IfcTextLimits.Name);
        b.Property(e => e.LongName).HasMaxLength(IfcTextLimits.Name);

        b.Property(e => e.GlobalId)
            .HasConversion(g => g.Value, v => new Domain.ValueObjects.GlobalId(v))
            .HasColumnName("GlobalId")
            .IsRequired()
            .HasMaxLength(22);

        b.OwnsOne(e => e.BoundingBox, bb =>
        {
            bb.Property(x => x.MinX).HasColumnName("BBoxMinX").HasColumnType("double precision");
            bb.Property(x => x.MinY).HasColumnName("BBoxMinY").HasColumnType("double precision");
            bb.Property(x => x.MinZ).HasColumnName("BBoxMinZ").HasColumnType("double precision");
            bb.Property(x => x.MaxX).HasColumnName("BBoxMaxX").HasColumnType("double precision");
            bb.Property(x => x.MaxY).HasColumnName("BBoxMaxY").HasColumnType("double precision");
            bb.Property(x => x.MaxZ).HasColumnName("BBoxMaxZ").HasColumnType("double precision");
        });

        b.HasMany(e => e.PropertySets)
            .WithOne(ps => ps.Element)
            .HasForeignKey(ps => ps.ElementId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(e => e.ModelId);
        b.HasIndex(e => new { e.ModelId, e.Tag });
        b.HasIndex(e => new { e.ModelId, e.GlobalId })
            .IsUnique()
            .HasDatabaseName("IX_IfcElements_ModelId_GlobalId");
    }
}
