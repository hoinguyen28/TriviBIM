using BimPlatform.Application.Accounts.Rules;
using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class SignInConfiguration : IEntityTypeConfiguration<SignIn>
{
    public void Configure(EntityTypeBuilder<SignIn> b)
    {
        b.ToTable("SignIns");
        b.HasKey(s => s.Id);
        b.Property(s => s.SecretHash).IsRequired();
        b.Property(s => s.DeviceName).HasMaxLength(AccountRules.MaxNameLength);

        b.HasOne(s => s.User)
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(s => s.SecretHash).IsUnique();
        b.HasIndex(s => s.UserId);
    }
}
