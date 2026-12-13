using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dashop.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class CreateStations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "stations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "char(36)", nullable: false),
                    mac_address = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    ip_address = table.Column<string>(type: "varchar(45)", maxLength: 45, nullable: false),
                    switch_name = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    switch_port = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    operating_system = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    block_type = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stations", x => x.id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stations");
        }
    }
}
