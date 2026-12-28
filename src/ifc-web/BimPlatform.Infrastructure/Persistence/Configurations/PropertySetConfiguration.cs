using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class PropertySetConfiguration : IEntityTypeConfiguration<PropertySet>
{
    public void Configure(EntityTypeBuilder<PropertySet> b)
    {
        b.HasKey(p => p.Id);
        b.Property(p => p.SetName).IsRequired().HasMaxLength(IfcTextLimits.PropertyName);
        b.Property(p => p.PropertyName).IsRequired().HasMaxLength(IfcTextLimits.PropertyName);
        b.Property(p => p.Value).HasMaxLength(IfcTextLimits.PropertyValue);
        b.Property(p => p.Unit).HasMaxLength(100);
        b.Property(p => p.DataType).IsRequired().HasMaxLength(50);

        b.HasIndex(p => p.ElementId);
        b.HasIndex(p => new { p.ElementId, p.SetName });
    }
}
