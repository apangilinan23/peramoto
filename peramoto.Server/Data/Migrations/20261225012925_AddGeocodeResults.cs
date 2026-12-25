using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace peramoto.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGeocodeResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GeocodeResult",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BudgetFactId = table.Column<long>(type: "bigint", nullable: false),
                    Query = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    QueryHash = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ProviderUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    ResponseBody = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    FetchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProcessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OsmType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    OsmId = table.Column<long>(type: "bigint", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PlaceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeocodeResult", x => x.Id);
                    table.CheckConstraint("CK_GeocodeResult_Coordinates", "([Status] = 'Matched' AND [Latitude] IS NOT NULL AND [Longitude] IS NOT NULL AND [Latitude] BETWEEN -90 AND 90 AND [Longitude] BETWEEN -180 AND 180) OR ([Status] IN ('NoMatch', 'Unsupported') AND [Latitude] IS NULL AND [Longitude] IS NULL)");
                    table.CheckConstraint("CK_GeocodeResult_Evidence", "([Status] = 'Unsupported' AND [Query] IS NULL AND [QueryHash] IS NULL AND [ProviderUrl] IS NULL AND [ResponseBody] IS NULL AND [FetchedAtUtc] IS NULL) OR ([Status] IN ('Matched', 'NoMatch') AND [Query] IS NOT NULL AND [QueryHash] IS NOT NULL AND [ProviderUrl] IS NOT NULL AND [ResponseBody] IS NOT NULL AND [FetchedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_GeocodeResult_Status", "[Status] IN ('Matched', 'NoMatch', 'Unsupported')");
                    table.ForeignKey(
                        name: "FK_GeocodeResult_BudgetFact_BudgetFactId",
                        column: x => x.BudgetFactId,
                        principalTable: "BudgetFact",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GeocodeResult_BudgetFactId",
                table: "GeocodeResult",
                column: "BudgetFactId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GeocodeResult_QueryHash_FetchedAtUtc",
                table: "GeocodeResult",
                columns: new[] { "QueryHash", "FetchedAtUtc" },
                filter: "[QueryHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GeocodeResult_Status_Latitude_Longitude",
                table: "GeocodeResult",
                columns: new[] { "Status", "Latitude", "Longitude" },
                filter: "[Latitude] IS NOT NULL AND [Longitude] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GeocodeResult");
        }
    }
}
