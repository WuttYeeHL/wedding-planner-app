using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WeddingPlanner.Application.Auth;
using WeddingPlanner.Infrastructure.Identity;

namespace WeddingPlanner.Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.DisplayName)
            .IsRequired()
            .HasMaxLength(UserConstraints.DisplayNameMaxLength);

        // Identity creates "EmailIndex" as non-unique and only checks uniqueness in code (check, then insert),
        // which two simultaneous sign-ups can race past. Making the index unique lets the database enforce it.
        builder.HasIndex(u => u.NormalizedEmail)
            .HasDatabaseName("EmailIndex")
            .IsUnique();
    }
}
