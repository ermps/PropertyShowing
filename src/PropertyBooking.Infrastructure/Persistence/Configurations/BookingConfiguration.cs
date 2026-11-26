using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropertyBooking.Domain.Entities;
using PropertyBooking.Domain.Enums;

namespace PropertyBooking.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", table =>
        {
            table.HasCheckConstraint(
                "CK_Bookings_PartySize",
                $"[PartySize] >= {Booking.MinPartySize} AND [PartySize] <= {Booking.MaxPartySize}");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.ShowingSlotId)
            .IsRequired();

        builder.Property(x => x.RenterEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(x => x.PartySize)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasMany(x => x.History)
            .WithOne(h => h.Booking)
            .HasForeignKey(h => h.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata
            .FindNavigation(nameof(Booking.History))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.ShowingSlotId);

        // Enforce at the database level that a renter can have at most one active (Confirmed) booking per slot.
        builder.HasIndex(x => new { x.ShowingSlotId, x.RenterEmail })
            .IsUnique()
            .HasFilter($"[Status] = {(int)BookingStatus.Confirmed}");
    }
}
