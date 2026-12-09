using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WeddingPlanner.Domain.Weddings;
using WeddingPlanner.Infrastructure.Identity;

namespace WeddingPlanner.Infrastructure.Persistence.Configurations;

public class WeddingMemberConfiguration : IEntityTypeConfiguration<WeddingMember>
{
    // Longest role name is "Partner"/"Planner" (7); leave room for roles added later.
    private const int RoleMaxLength = 20;

    public void Configure(EntityTypeBuilder<WeddingMember> builder)
    {
        builder.ToTable("WeddingMembers");

        // A user can be a member of a wedding only once.
        builder.HasKey(m => new { m.WeddingId, m.UserId });

        // Stored as text ("Owner") rather than a number, so rows are readable when inspecting the database.
        builder.Property(m => m.Role)
            .HasConversion<string>()
            .HasMaxLength(RoleMaxLength);

        // The Domain only knows the user's id; the relationship to the Identity user is set up here.
        // Restrict: deleting a user must not silently delete weddings' memberships (and leave a wedding with no Owner).
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // "List my weddings" searches by user; the primary key starts with WeddingId, so it cannot serve that query.
        builder.HasIndex(m => m.UserId);
    }
}
