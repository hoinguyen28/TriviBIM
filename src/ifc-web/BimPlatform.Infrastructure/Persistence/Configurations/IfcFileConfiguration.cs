using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class IfcFileConfiguration : IEntityTypeConfiguration<IfcFile>
{
    public void Configure(EntityTypeBuilder<IfcFile> b)
    {
        b.HasKey(f => f.Id);
        b.Property(f => f.OriginalFileName).IsRequired().HasMaxLength(500);
        b.Property(f => f.Status).HasConversion<string>().HasMaxLength(50);
        b.Property(f => f.ParseErrorMessage);

        b.Property(f => f.StoragePath)
            .HasConversion(sp => sp.Value, v => new Domain.ValueObjects.FilePath(v))
            .HasColumnName("StoragePath")
            .IsRequired()
            .HasMaxLength(1000);

        b.Property(f => f.SizeInBytes)
            .HasConversion(sz => sz.Value, v => new Domain.ValueObjects.FileSize(v))
            .HasColumnName("SizeInBytes")
            .IsRequired();

        b.HasOne(f => f.Model)
            .WithOne(m => m.IfcFile)
            .HasForeignKey<IfcModel>(m => m.IfcFileId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(f => f.ProjectId);
    }
}
