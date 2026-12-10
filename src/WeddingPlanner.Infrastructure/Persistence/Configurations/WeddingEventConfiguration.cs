using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WeddingPlanner.Domain.Events;
using WeddingPlanner.Domain.Weddings;

namespace WeddingPlanner.Infrastructure.Persistence.Configurations;

public class WeddingEventConfiguration : IEntityTypeConfiguration<WeddingEvent>
{
    public void Configure(EntityTypeBuilder<WeddingEvent> builder)
    {
        builder.ToTable("Events");

        builder.HasKey(e => e.Id);

        // WeddingEvent.Create sets the id, so the database never generates one.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Name)
            .IsRequired()
            .HasMaxLength(EventConstraints.NameMaxLength);

        builder.Property(e => e.VenueName).HasMaxLength(EventConstraints.VenueNameMaxLength);

        builder.Property(e => e.VenueAddress).HasMaxLength(EventConstraints.VenueAddressMaxLength);

        // A separate aggregate: WeddingEvent has only the WeddingId, and Wedding has no Events collection.
        // The relationship is still a real foreign key in the database, configured here without navigations.
        // Cascade: deleting a wedding deletes its events. EF also creates an index on WeddingId for this key,
        // which serves "list a wedding's events".
        builder.HasOne<Wedding>()
            .WithMany()
            .HasForeignKey(e => e.WeddingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
