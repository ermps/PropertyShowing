using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Infrastructure.Persistence.Configurations;

public sealed class ShowingSlotConfiguration : IEntityTypeConfiguration<ShowingSlot>
{
    public void Configure(EntityTypeBuilder<ShowingSlot> builder)
    {
        builder.ToTable("ShowingSlots", table =>
        {
            table.HasCheckConstraint(
                "CK_ShowingSlots_DurationMinutes",
                $"[DurationMinutes] >= {ShowingSlot.MinDurationMinutes} AND [DurationMinutes] <= {ShowingSlot.MaxDurationMinutes}");

            table.HasCheckConstraint(
                "CK_ShowingSlots_Capacity",
                $"[Capacity] >= {ShowingSlot.MinCapacity} AND [Capacity] <= {ShowingSlot.MaxCapacity}");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.PropertyId)
            .IsRequired();

        builder.Property(x => x.StartsAt)
            .IsRequired();

        builder.Property(x => x.DurationMinutes)
            .IsRequired();

        builder.Property(x => x.Capacity)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasMany(x => x.Bookings)
            .WithOne(b => b.ShowingSlot)
            .HasForeignKey(b => b.ShowingSlotId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata
            .FindNavigation(nameof(ShowingSlot.Bookings))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.PropertyId, x.StartsAt });
        builder.HasIndex(x => x.StartsAt);
    }
}
