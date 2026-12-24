using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Zapateria.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddCountries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Countries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                    table.UniqueConstraint("AK_Countries_Code", x => x.Code);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Products_Origin",
                table: "Products",
                column: "Origin");

            migrationBuilder.CreateIndex(
                name: "IX_Brands_Origin",
                table: "Brands",
                column: "Origin");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Name",
                table: "Countries",
                column: "Name",
                unique: true);

            // Əvvəllər kodda sabit olan 6 ölkə cədvələ yazılır. Bazada başqa kod varsa (əl ilə yazılıbsa),
            // o da itirilməsin deyə ad = kod kimi əlavə olunur — xarici açarlar yalnız bundan sonra yaradılır.
            migrationBuilder.Sql(@"
INSERT INTO ""Countries"" (""Code"", ""Name"", ""IsActive"", ""CreatedAt"") VALUES
    ('IT', 'İtaliya', TRUE, NOW()), ('ES', 'İspaniya', TRUE, NOW()), ('PT', 'Portuqaliya', TRUE, NOW()),
    ('DE', 'Almaniya', TRUE, NOW()), ('FR', 'Fransa', TRUE, NOW()), ('DK', 'Danimarka', TRUE, NOW());
INSERT INTO ""Countries"" (""Code"", ""Name"", ""IsActive"", ""CreatedAt"")
    SELECT DISTINCT o, o, TRUE, NOW() FROM (SELECT ""Origin"" AS o FROM ""Brands"" UNION SELECT ""Origin"" FROM ""Products"") u
    WHERE o IS NOT NULL AND o <> '' ON CONFLICT DO NOTHING;");

            migrationBuilder.AddForeignKey(
                name: "FK_Brands_Countries_Origin",
                table: "Brands",
                column: "Origin",
                principalTable: "Countries",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Products_Countries_Origin",
                table: "Products",
                column: "Origin",
                principalTable: "Countries",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Brands_Countries_Origin",
                table: "Brands");

            migrationBuilder.DropForeignKey(
                name: "FK_Products_Countries_Origin",
                table: "Products");

            migrationBuilder.DropTable(
                name: "Countries");

            migrationBuilder.DropIndex(
                name: "IX_Products_Origin",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Brands_Origin",
                table: "Brands");
        }
    }
}
