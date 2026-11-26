using Microsoft.EntityFrameworkCore;
using PropertyBooking.Domain.Entities;

namespace PropertyBooking.Infrastructure.Persistence;

public sealed class PropertyBookingDbContext : DbContext
{
    public PropertyBookingDbContext(DbContextOptions<PropertyBookingDbContext> options)
        : base(options)
    {
    }

    public DbSet<ShowingSlot> ShowingSlots => Set<ShowingSlot>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingHistory> BookingHistories => Set<BookingHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PropertyBookingDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
