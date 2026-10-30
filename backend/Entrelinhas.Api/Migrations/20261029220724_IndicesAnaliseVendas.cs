using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Entrelinhas.Api.Migrations
{
    /// <inheritdoc />
    public partial class IndicesAnaliseVendas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Status_DataCriacao",
                table: "Pedidos",
                columns: new[] { "Status", "DataCriacao" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Pedidos_Status_DataCriacao",
                table: "Pedidos");
        }
    }
}
