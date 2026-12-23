using System.Text.Json;
using Kage95.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Kage95.Api.Data;

public class Kage95DbContext(DbContextOptions<Kage95DbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Manga> Mangas => Set<Manga>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<CommentLike> CommentLikes => Set<CommentLike>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<ReadingListEntry> ReadingLists => Set<ReadingListEntry>();
    public DbSet<Chapter> Chapters => Set<Chapter>();
    public DbSet<ChapterPage> ChapterPages => Set<ChapterPage>();
    public DbSet<PointRecord> PointRecords => Set<PointRecord>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ForumTopic> ForumTopics => Set<ForumTopic>();
    public DbSet<ForumReply> ForumReplies => Set<ForumReply>();
    public DbSet<ForumTopicLike> ForumTopicLikes => Set<ForumTopicLike>();
    public DbSet<ForumReplyLike> ForumReplyLikes => Set<ForumReplyLike>();
    public DbSet<SiteAnnouncement> SiteAnnouncements => Set<SiteAnnouncement>();
    public DbSet<UserCollection> UserCollections => Set<UserCollection>();
    public DbSet<UserCollectionItem> UserCollectionItems => Set<UserCollectionItem>();
    public DbSet<RoleApplication> RoleApplications => Set<RoleApplication>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var genresConverter = new ValueConverter<List<string>, string>(
            v => JsonSerializer.Serialize(v, jsonOptions),
            v => string.IsNullOrWhiteSpace(v) ? new List<string>() : (JsonSerializer.Deserialize<List<string>>(v, jsonOptions) ?? new List<string>())
        );
        var genresComparer = new ValueComparer<List<string>>(
            (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
            c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
            c => c.ToList()
        );

        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.FirstName).HasColumnName("first_name").HasMaxLength(60).IsRequired();
            e.Property(x => x.LastName).HasColumnName("last_name").HasMaxLength(60).IsRequired();
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(24).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(160).IsRequired();
            e.Property(x => x.Role).HasColumnName("role").HasMaxLength(20).HasDefaultValue(UserRoles.User).IsRequired();
            e.Property(x => x.Bio).HasColumnName("bio").HasMaxLength(300);
            e.Property(x => x.AvatarUrl).HasColumnName("avatar_url").HasMaxLength(500);
            e.Property(x => x.BannedUntil).HasColumnName("banned_until").HasColumnType("datetime");
            e.Property(x => x.BanReason).HasColumnName("ban_reason").HasMaxLength(200);
            e.Property(x => x.MutedUntil).HasColumnName("muted_until").HasColumnType("datetime");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Session>(e =>
        {
            e.ToTable("sessions");
            e.HasKey(x => x.TokenHash);
            e.Property(x => x.TokenHash).HasColumnName("token_hash").HasColumnType("binary(32)");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at").HasColumnType("datetime");
            e.HasIndex(x => x.ExpiresAt);
            e.HasOne(x => x.User).WithMany(u => u.Sessions).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Manga>(e =>
        {
            e.ToTable("mangas");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
            e.Property(x => x.JapaneseTitle).HasColumnName("japanese_title").HasMaxLength(150).IsRequired();
            e.Property(x => x.Author).HasColumnName("author").HasMaxLength(150).IsRequired();
            e.Property(x => x.Genres).HasColumnName("genres").HasColumnType("json")
                .HasConversion(genresConverter, genresComparer).IsRequired();
            e.Property(x => x.Summary).HasColumnName("summary").HasColumnType("text").IsRequired();
            e.Property(x => x.Cover).HasColumnName("cover").HasMaxLength(255).IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
            e.Property(x => x.CatalogRating).HasColumnName("catalog_rating").HasColumnType("decimal(3,1)");
            e.Property(x => x.Chapters).HasColumnName("chapters").HasColumnType("int unsigned");
            e.Property(x => x.Year).HasColumnName("year").HasColumnType("smallint unsigned");
            e.Property(x => x.Views).HasColumnName("views").HasMaxLength(24).IsRequired();
            e.Property(x => x.Accent).HasColumnName("accent").HasColumnType("char(7)").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<Favorite>(e =>
        {
            e.ToTable("favorites");
            e.HasKey(x => new { x.UserId, x.MangaId });
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.User).WithMany(u => u.Favorites).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany(m => m.Favorites).HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Rating>(e =>
        {
            e.ToTable("ratings");
            e.HasKey(x => new { x.MangaId, x.UserId });
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.Score).HasColumnName("score").HasColumnType("tinyint unsigned");
            e.HasOne(x => x.User).WithMany(u => u.Ratings).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany(m => m.Ratings).HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(e =>
        {
            e.ToTable("comments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.ChapterId).HasColumnName("chapter_id").HasColumnType("int unsigned");
            e.Property(x => x.ParentId).HasColumnName("parent_id").HasColumnType("int unsigned");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(1000).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.MangaId, x.Id });
            e.HasIndex(x => new { x.ChapterId, x.Id });
            e.HasIndex(x => x.ParentId);
            e.HasOne(x => x.User).WithMany(u => u.Comments).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany(m => m.Comments).HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Chapter).WithMany().HasForeignKey(x => x.ChapterId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Parent).WithMany(p => p.Replies).HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CommentLike>(e =>
        {
            e.ToTable("comment_likes");
            e.HasKey(x => new { x.CommentId, x.UserId });
            e.Property(x => x.CommentId).HasColumnName("comment_id").HasColumnType("int unsigned");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.Comment).WithMany(c => c.Likes).HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Friendship>(e =>
        {
            e.ToTable("friendships");
            e.HasKey(x => new { x.UserLow, x.UserHigh });
            e.Property(x => x.UserLow).HasColumnName("user_low").HasColumnType("int unsigned");
            e.Property(x => x.UserHigh).HasColumnName("user_high").HasColumnType("int unsigned");
            e.Property(x => x.RequestedBy).HasColumnName("requested_by").HasColumnType("int unsigned");
            e.Property(x => x.Status).HasColumnName("status")
                .HasColumnType("enum('pending','accepted','blocked')")
                .HasDefaultValue(FriendshipStatuses.Pending)
                .IsRequired();
            e.Property(x => x.BlockedBy).HasColumnName("blocked_by").HasColumnType("int unsigned");
            e.HasIndex(x => new { x.UserHigh, x.UserLow });
            e.HasOne(x => x.LowUser).WithMany().HasForeignKey(x => x.UserLow).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.HighUser).WithMany().HasForeignKey(x => x.UserHigh).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.ToTable("messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.UserLow).HasColumnName("user_low").HasColumnType("int unsigned");
            e.Property(x => x.UserHigh).HasColumnName("user_high").HasColumnType("int unsigned");
            e.Property(x => x.SenderId).HasColumnName("sender_id").HasColumnType("int unsigned");
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(2000);
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.UserLow, x.UserHigh, x.Id });
            e.HasOne(x => x.Friendship).WithMany(f => f.Messages)
                .HasForeignKey(x => new { x.UserLow, x.UserHigh })
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany().HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ReadingListEntry>(e =>
        {
            e.ToTable("reading_lists");
            e.HasKey(x => new { x.UserId, x.MangaId });
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue(ReadingStatuses.Reading).IsRequired();
            e.Property(x => x.CurrentChapter).HasColumnName("current_chapter").HasColumnType("int unsigned").HasDefaultValue(0u);
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.User).WithMany(u => u.ReadingList).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany(m => m.ReadingListEntries).HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Chapter>(e =>
        {
            e.ToTable("chapters");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.ChapterNumber).HasColumnName("chapter_number").HasColumnType("decimal(6,1)");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(150).IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.MangaId, x.ChapterNumber }).IsUnique();
            e.HasOne(x => x.Manga).WithMany(m => m.ChapterItems).HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChapterPage>(e =>
        {
            e.ToTable("chapter_pages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.ChapterId).HasColumnName("chapter_id").HasColumnType("int unsigned");
            e.Property(x => x.PageNumber).HasColumnName("page_number").HasColumnType("int unsigned");
            e.Property(x => x.ImageUrl).HasColumnName("image_url").HasMaxLength(500).IsRequired();
            e.HasIndex(x => new { x.ChapterId, x.PageNumber }).IsUnique();
            e.HasOne(x => x.Chapter).WithMany(c => c.Pages).HasForeignKey(x => x.ChapterId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PointRecord>(e =>
        {
            e.ToTable("point_records");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(32).IsRequired();
            e.Property(x => x.Points).HasColumnName("points");
            e.Property(x => x.Reference).HasColumnName("reference").HasMaxLength(80);
            e.Property(x => x.Note).HasColumnName("note").HasMaxLength(200);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.UserId, x.Action, x.Reference });
            e.HasIndex(x => x.CreatedAt);
            e.HasOne(x => x.User).WithMany(u => u.PointRecords).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.Type).HasColumnName("type").HasMaxLength(32).IsRequired();
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(120).IsRequired();
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(300).IsRequired();
            e.Property(x => x.LinkMangaId).HasColumnName("link_manga_id").HasColumnType("int unsigned");
            e.Property(x => x.IsRead).HasColumnName("is_read").HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.UserId, x.IsRead, x.Id });
            e.HasOne(x => x.User).WithMany(u => u.Notifications).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserBadge>(e =>
        {
            e.ToTable("user_badges");
            e.HasKey(x => new { x.UserId, x.BadgeCode });
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.BadgeCode).HasColumnName("badge_code").HasMaxLength(40).IsRequired();
            e.Property(x => x.UnlockedAt).HasColumnName("unlocked_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.User).WithMany(u => u.Badges).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.ToTable("audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.ActorId).HasColumnName("actor_id").HasColumnType("int unsigned");
            e.Property(x => x.ActorUsername).HasColumnName("actor_username").HasMaxLength(24).IsRequired();
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(50).IsRequired();
            e.Property(x => x.Target).HasColumnName("target").HasMaxLength(120).IsRequired();
            e.Property(x => x.Details).HasColumnName("details").HasMaxLength(300);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => x.CreatedAt);
            e.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ForumTopic>(e =>
        {
            e.ToTable("forum_topics");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(24).IsRequired();
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(120).IsRequired();
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(3000).IsRequired();
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.ChapterNumber).HasColumnName("chapter_number").HasColumnType("decimal(6,1)");
            e.Property(x => x.IsSpoiler).HasColumnName("is_spoiler").HasDefaultValue(false);
            e.Property(x => x.IsPinned).HasColumnName("is_pinned").HasDefaultValue(false);
            e.Property(x => x.IsLocked).HasColumnName("is_locked").HasDefaultValue(false);
            e.Property(x => x.ViewCount).HasColumnName("view_count").HasDefaultValue(0);
            e.Property(x => x.AcceptedReplyId).HasColumnName("accepted_reply_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.Property(x => x.LastActivityAt).HasColumnName("last_activity_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp");
            e.HasIndex(x => new { x.Category, x.IsPinned, x.LastActivityAt });
            e.HasIndex(x => x.LastActivityAt);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany().HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ForumReply>(e =>
        {
            e.ToTable("forum_replies");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.TopicId).HasColumnName("topic_id").HasColumnType("int unsigned");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(2000).IsRequired();
            e.Property(x => x.IsSpoiler).HasColumnName("is_spoiler").HasDefaultValue(false);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp");
            e.HasIndex(x => new { x.TopicId, x.Id });
            e.HasOne(x => x.Topic).WithMany(t => t.Replies).HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ForumTopicLike>(e =>
        {
            e.ToTable("forum_topic_likes");
            e.HasKey(x => new { x.TopicId, x.UserId });
            e.Property(x => x.TopicId).HasColumnName("topic_id").HasColumnType("int unsigned");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.Topic).WithMany(t => t.Likes).HasForeignKey(x => x.TopicId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ForumReplyLike>(e =>
        {
            e.ToTable("forum_reply_likes");
            e.HasKey(x => new { x.ReplyId, x.UserId });
            e.Property(x => x.ReplyId).HasColumnName("reply_id").HasColumnType("int unsigned");
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.Reply).WithMany(r => r.Likes).HasForeignKey(x => x.ReplyId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SiteAnnouncement>(e =>
        {
            e.ToTable("site_announcements");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(120).IsRequired();
            e.Property(x => x.Body).HasColumnName("body").HasMaxLength(400).IsRequired();
            e.Property(x => x.Variant).HasColumnName("variant").HasMaxLength(16).HasDefaultValue("info");
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id").HasColumnType("int unsigned");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.IsActive, x.CreatedAt });
            e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserCollection>(e =>
        {
            e.ToTable("user_collections");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasMaxLength(320).HasDefaultValue(string.Empty);
            e.Property(x => x.IsPublic).HasColumnName("is_public").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasIndex(x => new { x.UserId, x.UpdatedAt });
            e.HasIndex(x => new { x.IsPublic, x.UpdatedAt });
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserCollectionItem>(e =>
        {
            e.ToTable("user_collection_items");
            e.HasKey(x => new { x.CollectionId, x.MangaId });
            e.Property(x => x.CollectionId).HasColumnName("collection_id").HasColumnType("int unsigned");
            e.Property(x => x.MangaId).HasColumnName("manga_id").HasColumnType("int unsigned");
            e.Property(x => x.Note).HasColumnName("note").HasMaxLength(160).HasDefaultValue(string.Empty);
            e.Property(x => x.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
            e.Property(x => x.AddedAt).HasColumnName("added_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.Collection).WithMany(c => c.Items).HasForeignKey(x => x.CollectionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Manga).WithMany().HasForeignKey(x => x.MangaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoleApplication>(e =>
        {
            e.ToTable("role_applications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").HasColumnType("int unsigned").ValueGeneratedOnAdd();
            e.Property(x => x.UserId).HasColumnName("user_id").HasColumnType("int unsigned");
            e.Property(x => x.RequestedRole).HasColumnName("requested_role").HasMaxLength(20).IsRequired();
            e.Property(x => x.Message).HasColumnName("message").HasMaxLength(600).IsRequired();
            e.Property(x => x.PortfolioUrl).HasColumnName("portfolio_url").HasMaxLength(300);
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue(ApplicationStatuses.Pending).IsRequired();
            e.Property(x => x.ReviewedByUserId).HasColumnName("reviewed_by_user_id").HasColumnType("int unsigned");
            e.Property(x => x.ReviewNote).HasColumnName("review_note").HasMaxLength(300);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at").HasColumnType("timestamp");
            e.HasIndex(x => new { x.UserId, x.RequestedRole, x.Status });
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ReviewedByUser).WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
