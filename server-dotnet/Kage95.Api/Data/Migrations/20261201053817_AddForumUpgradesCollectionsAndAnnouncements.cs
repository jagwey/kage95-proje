using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace Kage95.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddForumUpgradesCollectionsAndAnnouncements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "accepted_reply_id",
                table: "forum_topics",
                type: "int unsigned",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "forum_topics",
                type: "timestamp",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "view_count",
                table: "forum_topics",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "forum_replies",
                type: "timestamp",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "forum_reply_likes",
                columns: table => new
                {
                    reply_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_forum_reply_likes", x => new { x.reply_id, x.user_id });
                    table.ForeignKey(
                        name: "FK_forum_reply_likes_forum_replies_reply_id",
                        column: x => x.reply_id,
                        principalTable: "forum_replies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_forum_reply_likes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "site_announcements",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    body = table.Column<string>(type: "varchar(400)", maxLength: 400, nullable: false),
                    variant = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false, defaultValue: "info"),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    created_by_user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_site_announcements", x => x.id);
                    table.ForeignKey(
                        name: "FK_site_announcements_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_collections",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    title = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "varchar(320)", maxLength: 320, nullable: false, defaultValue: ""),
                    is_public = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_collections", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_collections_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_collection_items",
                columns: table => new
                {
                    collection_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    manga_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    note = table.Column<string>(type: "varchar(160)", maxLength: 160, nullable: false, defaultValue: ""),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    added_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_collection_items", x => new { x.collection_id, x.manga_id });
                    table.ForeignKey(
                        name: "FK_user_collection_items_mangas_manga_id",
                        column: x => x.manga_id,
                        principalTable: "mangas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_collection_items_user_collections_collection_id",
                        column: x => x.collection_id,
                        principalTable: "user_collections",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_forum_reply_likes_user_id",
                table: "forum_reply_likes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_site_announcements_created_by_user_id",
                table: "site_announcements",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_site_announcements_is_active_created_at",
                table: "site_announcements",
                columns: new[] { "is_active", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_user_collection_items_manga_id",
                table: "user_collection_items",
                column: "manga_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_collections_is_public_updated_at",
                table: "user_collections",
                columns: new[] { "is_public", "updated_at" });

            migrationBuilder.CreateIndex(
                name: "IX_user_collections_user_id_updated_at",
                table: "user_collections",
                columns: new[] { "user_id", "updated_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "forum_reply_likes");

            migrationBuilder.DropTable(
                name: "site_announcements");

            migrationBuilder.DropTable(
                name: "user_collection_items");

            migrationBuilder.DropTable(
                name: "user_collections");

            migrationBuilder.DropColumn(
                name: "accepted_reply_id",
                table: "forum_topics");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "forum_topics");

            migrationBuilder.DropColumn(
                name: "view_count",
                table: "forum_topics");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "forum_replies");
        }
    }
}
