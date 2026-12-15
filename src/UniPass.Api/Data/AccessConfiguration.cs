using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UniPass.Api.Domain;

namespace UniPass.Api.Data;

internal static class AccessConfiguration
{
    public static void ConfigureAccess(this ModelBuilder model)
    {
        // Leave composite Identity keys safely below SQL Server's clustered key width limit.
        model.Entity<IdentityUserLogin<Guid>>().Property(x => x.LoginProvider).HasMaxLength(128);
        model.Entity<IdentityUserLogin<Guid>>().Property(x => x.ProviderKey).HasMaxLength(128);
        model.Entity<IdentityUserToken<Guid>>().Property(x => x.LoginProvider).HasMaxLength(128);
        model.Entity<IdentityUserToken<Guid>>().Property(x => x.Name).HasMaxLength(128);
        var accounts = model.Entity<Account>();
        accounts.HasOne<Student>().WithOne().HasForeignKey<Account>(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        accounts.HasOne<Teacher>().WithOne().HasForeignKey<Account>(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        accounts.HasIndex(x => x.NormalizedEmail).IsUnique();
        accounts.ToTable(t => t.HasCheckConstraint("CK_Account_Person",
            "[StudentId] IS NULL OR [TeacherId] IS NULL"));

        // Exactly one current human role per provisioned account.
        model.Entity<IdentityUserRole<Guid>>().HasIndex(x => x.UserId).IsUnique();
        var roles = model.Entity<IdentityRole<Guid>>();
        roles.ToTable(t => t.HasCheckConstraint("CK_Role_Name",
            "[Name] IS NOT NULL AND [NormalizedName] IS NOT NULL AND [NormalizedName] = UPPER([Name]) " +
            "AND [Name] COLLATE Latin1_General_100_BIN2 IN ('Student','Teacher','Administrator','Security Staff','Librarian')"));
        foreach (var (id, name) in new[]
        {
            (1, CampusRoles.Student), (2, CampusRoles.Teacher), (3, CampusRoles.Administrator),
            (4, CampusRoles.SecurityStaff), (5, CampusRoles.Librarian)
        })
        {
            var key = Guid.Parse($"9b62cf5c-255a-4be6-bebe-{id:D12}");
            roles.HasData(new IdentityRole<Guid>
            {
                Id = key, Name = name, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = key.ToString()
            });
        }

        var devices = model.Entity<TrustedDevice>();
        devices.Property(d => d.Name).HasMaxLength(100);
        devices.Property(d => d.Type).HasConversion<string>().HasMaxLength(16);
        devices.Property(d => d.CredentialHash).HasColumnType("binary(32)");
        devices.Property(d => d.Version).IsRowVersion();
        devices.HasOne<Account>().WithMany().HasForeignKey(d => d.OwnerId).OnDelete(DeleteBehavior.Restrict);
        devices.HasIndex(d => new { d.OwnerId, d.Name }).IsUnique().HasFilter("[RevokedUtc] IS NULL");
        devices.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Device_Type", "[Type] IN ('Reader','Camera')");
            t.HasCheckConstraint("CK_Device_State", "LEN(TRIM([Name])) > 0 AND " +
                "([LastSeenUtc] IS NULL OR [LastSeenUtc] >= [RegisteredUtc]) AND " +
                "([RevokedUtc] IS NULL OR [RevokedUtc] >= [RegisteredUtc])");
        });
    }
}
