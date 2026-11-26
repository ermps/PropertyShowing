using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Infrastructure.Persistence.Configurations;

public sealed class BookingHistoryConfiguration : IEntityTypeConfiguration<BookingHistory>
{
    public void Configure(EntityTypeBuilder<BookingHistory> builder)
    {
        builder.ToTable("BookingHistories");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.BookingId)
            .IsRequired();

        builder.Property(x => x.PreviousStatus)
            .HasConversion<int?>();

        builder.Property(x => x.NewStatus)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.Actor)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(x => x.Reason)
            .HasMaxLength(500);

        builder.Property(x => x.ChangedAt)
            .IsRequired();

        builder.HasIndex(x => new { x.BookingId, x.ChangedAt });
    }
}
