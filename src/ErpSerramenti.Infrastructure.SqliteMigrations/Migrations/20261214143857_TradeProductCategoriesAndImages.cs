using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ErpSerramenti.Infrastructure.SqliteMigrations.Migrations
{
    /// <inheritdoc />
    public partial class TradeProductCategoriesAndImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "trade_products",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Finish",
                table: "trade_products",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Model",
                table: "trade_products",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OpeningType",
                table: "trade_products",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Supplier",
                table: "trade_products",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TradeProductId",
                table: "sales_document_lines",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "trade_product_categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    ShowsDoorFields = table.Column<bool>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_product_categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "trade_product_images",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TradeProductId = table.Column<int>(type: "INTEGER", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Content = table.Column<byte[]>(type: "BLOB", nullable: false),
                    Thumbnail = table.Column<byte[]>(type: "BLOB", nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    Version = table.Column<uint>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_product_images", x => x.Id);
                    table.ForeignKey(
                        name: "FK_trade_product_images_trade_products_TradeProductId",
                        column: x => x.TradeProductId,
                        principalTable: "trade_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_trade_products_CategoryId",
                table: "trade_products",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_sales_document_lines_TradeProductId",
                table: "sales_document_lines",
                column: "TradeProductId");

            migrationBuilder.CreateIndex(
                name: "IX_trade_product_categories_Name",
                table: "trade_product_categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trade_product_images_TradeProductId_SortOrder",
                table: "trade_product_images",
                columns: new[] { "TradeProductId", "SortOrder" });

            migrationBuilder.AddForeignKey(
                name: "FK_sales_document_lines_trade_products_TradeProductId",
                table: "sales_document_lines",
                column: "TradeProductId",
                principalTable: "trade_products",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_trade_products_trade_product_categories_CategoryId",
                table: "trade_products",
                column: "CategoryId",
                principalTable: "trade_product_categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Categorie iniziali: senza Id, così la sequenza degli Id resta corretta anche su PostgreSQL.
            migrationBuilder.InsertData(
                table: "trade_product_categories",
                columns: new[] { "Name", "SortOrder", "ShowsDoorFields", "Version" },
                values: new object[,]
                {
                    { "Porte interne", 1, true, 1u },
                    { "Zanzariere", 2, false, 1u },
                    { "Tapparelle", 3, false, 1u },
                    { "Posa", 4, false, 1u },
                    { "Altro", 5, false, 1u }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sales_document_lines_trade_products_TradeProductId",
                table: "sales_document_lines");

            migrationBuilder.DropForeignKey(
                name: "FK_trade_products_trade_product_categories_CategoryId",
                table: "trade_products");

            migrationBuilder.DropTable(
                name: "trade_product_categories");

            migrationBuilder.DropTable(
                name: "trade_product_images");

            migrationBuilder.DropIndex(
                name: "IX_trade_products_CategoryId",
                table: "trade_products");

            migrationBuilder.DropIndex(
                name: "IX_sales_document_lines_TradeProductId",
                table: "sales_document_lines");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "trade_products");

            migrationBuilder.DropColumn(
                name: "Finish",
                table: "trade_products");

            migrationBuilder.DropColumn(
                name: "Model",
                table: "trade_products");

            migrationBuilder.DropColumn(
                name: "OpeningType",
                table: "trade_products");

            migrationBuilder.DropColumn(
                name: "Supplier",
                table: "trade_products");

            migrationBuilder.DropColumn(
                name: "TradeProductId",
                table: "sales_document_lines");
        }
    }
}
