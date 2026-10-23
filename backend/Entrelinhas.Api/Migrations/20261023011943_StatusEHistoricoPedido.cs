using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Entrelinhas.Api.Migrations
{
    /// <inheritdoc />
    public partial class StatusEHistoricoPedido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CupomTrocaGeradoId",
                table: "Pedidos",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "HistoricosStatusPedido",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PedidoId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DataHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Observacao = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoricosStatusPedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistoricosStatusPedido_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_CupomTrocaGeradoId",
                table: "Pedidos",
                column: "CupomTrocaGeradoId");

            migrationBuilder.CreateIndex(
                name: "IX_HistoricosStatusPedido_PedidoId",
                table: "HistoricosStatusPedido",
                column: "PedidoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pedidos_Cupons_CupomTrocaGeradoId",
                table: "Pedidos",
                column: "CupomTrocaGeradoId",
                principalTable: "Cupons",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pedidos_Cupons_CupomTrocaGeradoId",
                table: "Pedidos");

            migrationBuilder.DropTable(
                name: "HistoricosStatusPedido");

            migrationBuilder.DropIndex(
                name: "IX_Pedidos_CupomTrocaGeradoId",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "CupomTrocaGeradoId",
                table: "Pedidos");
        }
    }
}
