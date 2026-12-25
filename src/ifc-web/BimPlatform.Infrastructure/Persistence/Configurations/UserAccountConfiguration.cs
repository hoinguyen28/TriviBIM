using BimPlatform.Application.Accounts.Rules;
using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BimPlatform.Infrastructure.Persistence.Configurations;

public class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> b)
    {
        b.ToTable("UserAccounts");
        b.HasKey(u => u.Id);
        b.Property(u => u.Username).IsRequired().HasMaxLength(AccountRules.MaxUsernameLength);
        // Byte order: the list must not depend on the language settings of the database server.
        b.Property(u => u.NormalizedUsername).IsRequired().HasMaxLength(AccountRules.MaxUsernameLength).UseCollation("C");
        b.Property(u => u.DisplayName).IsRequired().HasMaxLength(AccountRules.MaxNameLength);
        b.Property(u => u.PasswordHash).IsRequired().HasMaxLength(256);

        b.HasIndex(u => u.NormalizedUsername).IsUnique();
    }
}
