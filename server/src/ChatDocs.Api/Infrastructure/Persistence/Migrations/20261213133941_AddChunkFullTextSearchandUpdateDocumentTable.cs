using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace ChatDocs.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddChunkFullTextSearchandUpdateDocumentTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentHash",
                table: "Documents",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessingStartedAt",
                table: "Documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<NpgsqlTsVector>(
                name: "SearchVector",
                table: "Chunks",
                type: "tsvector",
                nullable: true,
                computedColumnSql: "to_tsvector(\r\n    'english',\r\n    coalesce(\"Content\", '')\r\n)",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_Documents_ContentHash",
                table: "Documents",
                column: "ContentHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chunks_SearchVector",
                table: "Chunks",
                column: "SearchVector")
                .Annotation("Npgsql:IndexMethod", "gin");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Documents_ContentHash",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Chunks_SearchVector",
                table: "Chunks");

            migrationBuilder.DropColumn(
                name: "SearchVector",
                table: "Chunks");

            migrationBuilder.DropColumn(
                name: "ContentHash",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ProcessingStartedAt",
                table: "Documents");
        }
    }
}
