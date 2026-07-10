using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WpAiContentStudio.Migrations
{
    /// <inheritdoc />
    public partial class InitialReset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS generation_request_context_files;");
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS generation_requests;");
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS context_files;");
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS sites;");
            migrationBuilder.Sql(@"DROP TABLE IF EXISTS data_protection_keys;");

            migrationBuilder.CreateTable(
                name: "context_files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    original_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    file_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    extracted_text = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW() AT TIME ZONE 'UTC'")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_context_files", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "data_protection_keys",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FriendlyName = table.Column<string>(type: "text", nullable: true),
                    Xml = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_data_protection_keys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sites",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    base_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    wp_username = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    wp_app_password = table.Column<byte[]>(type: "bytea", nullable: false),
                    theme_slug = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW() AT TIME ZONE 'UTC'")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sites", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "generation_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    site_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    title_hint = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    brief = table.Column<string>(type: "text", nullable: false),
                    model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    wp_post_id = table.Column<int>(type: "integer", nullable: true),
                    generated_markup = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW() AT TIME ZONE 'UTC'")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_generation_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_generation_requests_sites_site_id",
                        column: x => x.site_id,
                        principalTable: "sites",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "generation_request_context_files",
                columns: table => new
                {
                    generation_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    context_file_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_generation_request_context_files", x => new { x.generation_request_id, x.context_file_id });
                    table.ForeignKey(
                        name: "FK_generation_request_context_files_context_files_context_file_id",
                        column: x => x.context_file_id,
                        principalTable: "context_files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_generation_request_context_files_generation_requests_generation_request_id",
                        column: x => x.generation_request_id,
                        principalTable: "generation_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_generation_request_context_files_context_file_id",
                table: "generation_request_context_files",
                column: "context_file_id");

            migrationBuilder.CreateIndex(
                name: "IX_generation_requests_site_id",
                table: "generation_requests",
                column: "site_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "data_protection_keys");

            migrationBuilder.DropTable(
                name: "generation_request_context_files");

            migrationBuilder.DropTable(
                name: "context_files");

            migrationBuilder.DropTable(
                name: "generation_requests");

            migrationBuilder.DropTable(
                name: "sites");
        }
    }
}
