using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Infrastructure.Persistence.Configurations;

public class WeddingConfiguration : IEntityTypeConfiguration<Wedding>
{
    public void Configure(EntityTypeBuilder<Wedding> builder)
    {
        builder.ToTable("Weddings");

        builder.HasKey(w => w.Id);

        // Wedding.Create sets the id, so the database never generates one.
        builder.Property(w => w.Id).ValueGeneratedNever();

        builder.Property(w => w.Name)
            .IsRequired()
            .HasMaxLength(WeddingConstraints.NameMaxLength);

        builder.Property(w => w.TotalBudget).HasPrecision(18, 2);

        // Deleting a wedding deletes its memberships; a membership cannot exist without its wedding.
        builder.HasMany(w => w.Members)
            .WithOne()
            .HasForeignKey(m => m.WeddingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Members is read-only from outside, so EF reads and writes the private _members list instead.
        builder.Navigation(w => w.Members)
            .HasField("_members")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
