using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EventsWebApplication.Migrations
{
    /// <inheritdoc />
    public partial class TablesNamesEdited : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Booking_Event_EventId",
                table: "Booking");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Event",
                table: "Event");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Booking",
                table: "Booking");

            migrationBuilder.RenameTable(
                name: "Event",
                newName: "event");

            migrationBuilder.RenameTable(
                name: "Booking",
                newName: "booking");

            migrationBuilder.RenameIndex(
                name: "IX_Booking_EventId",
                table: "booking",
                newName: "IX_booking_EventId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_event",
                table: "event",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_booking",
                table: "booking",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_booking_event_EventId",
                table: "booking",
                column: "EventId",
                principalTable: "event",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_booking_event_EventId",
                table: "booking");

            migrationBuilder.DropPrimaryKey(
                name: "PK_event",
                table: "event");

            migrationBuilder.DropPrimaryKey(
                name: "PK_booking",
                table: "booking");

            migrationBuilder.RenameTable(
                name: "event",
                newName: "Event");

            migrationBuilder.RenameTable(
                name: "booking",
                newName: "Booking");

            migrationBuilder.RenameIndex(
                name: "IX_booking_EventId",
                table: "Booking",
                newName: "IX_Booking_EventId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Event",
                table: "Event",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Booking",
                table: "Booking",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Booking_Event_EventId",
                table: "Booking",
                column: "EventId",
                principalTable: "Event",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
