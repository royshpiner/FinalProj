using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace Dashop.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CreateStationReleases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "station_releases",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    station_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    released_at_utc_ticks = table.Column<long>(type: "bigint", nullable: false),
                    expires_at_utc_ticks = table.Column<long>(type: "bigint", nullable: false),
                    request_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    released_by_user_id = table.Column<Guid>(type: "char(36)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_station_releases", x => x.id);
                    table.ForeignKey(
                        name: "FK_station_releases_stations_station_id",
                        column: x => x.station_id,
                        principalTable: "stations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_station_releases_request_id",
                table: "station_releases",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "IX_station_releases_station_id_expires_at_utc_ticks",
                table: "station_releases",
                columns: new[] { "station_id", "expires_at_utc_ticks" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "station_releases");
        }
    }
}
