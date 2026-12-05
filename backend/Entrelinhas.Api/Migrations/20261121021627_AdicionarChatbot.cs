using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Entrelinhas.Api.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarChatbot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PreferenciasCliente",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClienteId = table.Column<int>(type: "integer", nullable: false),
                    Tipo = table.Column<int>(type: "integer", nullable: false),
                    Valor = table.Column<string>(type: "text", nullable: false),
                    Origem = table.Column<int>(type: "integer", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PreferenciasCliente", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PreferenciasCliente_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VersoesModelo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nome = table.Column<string>(type: "text", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HashDataset = table.Column<string>(type: "text", nullable: false),
                    ExemplosHerdados = table.Column<int>(type: "integer", nullable: false),
                    ExemplosNovos = table.Column<int>(type: "integer", nullable: false),
                    Metricas = table.Column<string>(type: "jsonb", nullable: false),
                    Aprovada = table.Column<bool>(type: "boolean", nullable: false),
                    Ativa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VersoesModelo", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MensagensChat",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ClienteId = table.Column<int>(type: "integer", nullable: false),
                    Papel = table.Column<int>(type: "integer", nullable: false),
                    Texto = table.Column<string>(type: "text", nullable: false),
                    TipoResposta = table.Column<string>(type: "text", nullable: true),
                    LivroIds = table.Column<List<int>>(type: "integer[]", nullable: false),
                    ContextoJson = table.Column<string>(type: "jsonb", nullable: true),
                    SaidaBruta = table.Column<string>(type: "text", nullable: true),
                    VersaoModeloId = table.Column<int>(type: "integer", nullable: true),
                    ResultadoValidacao = table.Column<string>(type: "text", nullable: true),
                    Tentativas = table.Column<int>(type: "integer", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MensagensChat", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MensagensChat_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MensagensChat_VersoesModelo_VersaoModeloId",
                        column: x => x.VersaoModeloId,
                        principalTable: "VersoesModelo",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FeedbacksResposta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MensagemChatId = table.Column<int>(type: "integer", nullable: false),
                    Util = table.Column<bool>(type: "boolean", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbacksResposta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbacksResposta_MensagensChat_MensagemChatId",
                        column: x => x.MensagemChatId,
                        principalTable: "MensagensChat",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbacksResposta_MensagemChatId",
                table: "FeedbacksResposta",
                column: "MensagemChatId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MensagensChat_ClienteId_DataCriacao",
                table: "MensagensChat",
                columns: new[] { "ClienteId", "DataCriacao" });

            migrationBuilder.CreateIndex(
                name: "IX_MensagensChat_VersaoModeloId",
                table: "MensagensChat",
                column: "VersaoModeloId");

            migrationBuilder.CreateIndex(
                name: "IX_PreferenciasCliente_ClienteId_Tipo_Valor",
                table: "PreferenciasCliente",
                columns: new[] { "ClienteId", "Tipo", "Valor" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersoesModelo_Ativa",
                table: "VersoesModelo",
                column: "Ativa",
                unique: true,
                filter: "\"Ativa\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_VersoesModelo_Nome",
                table: "VersoesModelo",
                column: "Nome",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeedbacksResposta");

            migrationBuilder.DropTable(
                name: "PreferenciasCliente");

            migrationBuilder.DropTable(
                name: "MensagensChat");

            migrationBuilder.DropTable(
                name: "VersoesModelo");
        }
    }
}
