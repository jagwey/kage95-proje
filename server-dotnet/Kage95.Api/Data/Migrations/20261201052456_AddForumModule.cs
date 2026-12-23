using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace Kage95.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddForumModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "forum_topics",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    category = table.Column<string>(type: "varchar(24)", maxLength: 24, nullable: false),
                    title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    body = table.Column<string>(type: "varchar(3000)", maxLength: 3000, nullable: false),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    manga_id = table.Column<uint>(type: "int unsigned", nullable: true),
                    chapter_number = table.Column<decimal>(type: "decimal(6,1)", nullable: true),
                    is_spoiler = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    is_pinned = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    is_locked = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    last_activity_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_forum_topics", x => x.id);
                    table.ForeignKey(
                        name: "FK_forum_topics_mangas_manga_id",
                        column: x => x.manga_id,
                        principalTable: "mangas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_forum_topics_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "forum_replies",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    topic_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    body = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false),
                    is_spoiler = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_forum_replies", x => x.id);
                    table.ForeignKey(
                        name: "FK_forum_replies_forum_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "forum_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_forum_replies_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "forum_topic_likes",
                columns: table => new
                {
                    topic_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    user_id = table.Column<uint>(type: "int unsigned", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_forum_topic_likes", x => new { x.topic_id, x.user_id });
                    table.ForeignKey(
                        name: "FK_forum_topic_likes_forum_topics_topic_id",
                        column: x => x.topic_id,
                        principalTable: "forum_topics",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_forum_topic_likes_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_forum_replies_topic_id_id",
                table: "forum_replies",
                columns: new[] { "topic_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_forum_replies_user_id",
                table: "forum_replies",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_forum_topic_likes_user_id",
                table: "forum_topic_likes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_forum_topics_category_is_pinned_last_activity_at",
                table: "forum_topics",
                columns: new[] { "category", "is_pinned", "last_activity_at" });

            migrationBuilder.CreateIndex(
                name: "IX_forum_topics_last_activity_at",
                table: "forum_topics",
                column: "last_activity_at");

            migrationBuilder.CreateIndex(
                name: "IX_forum_topics_manga_id",
                table: "forum_topics",
                column: "manga_id");

            migrationBuilder.CreateIndex(
                name: "IX_forum_topics_user_id",
                table: "forum_topics",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "forum_replies");

            migrationBuilder.DropTable(
                name: "forum_topic_likes");

            migrationBuilder.DropTable(
                name: "forum_topics");
        }
    }
}
