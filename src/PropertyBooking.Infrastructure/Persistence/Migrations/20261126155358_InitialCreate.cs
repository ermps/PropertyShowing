using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PropertyBooking.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShowingSlots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PropertyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    Capacity = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShowingSlots", x => x.Id);
                    table.CheckConstraint("CK_ShowingSlots_Capacity", "[Capacity] >= 1 AND [Capacity] <= 20");
                    table.CheckConstraint("CK_ShowingSlots_DurationMinutes", "[DurationMinutes] >= 15 AND [DurationMinutes] <= 120");
                });

            migrationBuilder.CreateTable(
                name: "Bookings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShowingSlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RenterEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PartySize = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bookings", x => x.Id);
                    table.CheckConstraint("CK_Bookings_PartySize", "[PartySize] >= 1 AND [PartySize] <= 6");
                    table.ForeignKey(
                        name: "FK_Bookings_ShowingSlots_ShowingSlotId",
                        column: x => x.ShowingSlotId,
                        principalTable: "ShowingSlots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BookingHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    Actor = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookingHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookingHistories_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookingHistories_BookingId_ChangedAt",
                table: "BookingHistories",
                columns: new[] { "BookingId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ShowingSlotId",
                table: "Bookings",
                column: "ShowingSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ShowingSlotId_RenterEmail",
                table: "Bookings",
                columns: new[] { "ShowingSlotId", "RenterEmail" },
                unique: true,
                filter: "[Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ShowingSlots_PropertyId_StartsAt",
                table: "ShowingSlots",
                columns: new[] { "PropertyId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ShowingSlots_StartsAt",
                table: "ShowingSlots",
                column: "StartsAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BookingHistories");

            migrationBuilder.DropTable(
                name: "Bookings");

            migrationBuilder.DropTable(
                name: "ShowingSlots");
        }
    }
}
