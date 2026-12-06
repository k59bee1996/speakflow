using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Speakflow.Data.Entities;

namespace Speakflow.Data;

public sealed class SpeakflowDbContext(
    DbContextOptions<SpeakflowDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<AiRequestLog> AiRequests => Set<AiRequestLog>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<UserFact> UserFacts => Set<UserFact>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.HasIndex(session => session.UserId);
            entity.HasOne<ApplicationUser>().WithMany()
                .HasForeignKey(session => session.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Profile>(entity =>
        {
            entity.ToTable("Profiles", table =>
                table.HasCheckConstraint("CK_Profiles_Mode", "[Mode] IN ('30', '60')"));
            entity.HasKey(profile => profile.UserId);
            entity.HasIndex(profile => profile.UserId).HasDatabaseName("IX_Profiles_UserId");
            entity.Property(profile => profile.Mode).HasMaxLength(2).HasDefaultValue("30");
            entity.Property(profile => profile.StartDate).HasDefaultValueSql("CONVERT(date, GETUTCDATE())");
            entity.Property(profile => profile.SeededWeeks).HasColumnType("nvarchar(max)");
            entity.Property(profile => profile.Checks).HasColumnType("nvarchar(max)");
            entity.Property(profile => profile.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<Profile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Card>(entity =>
        {
            entity.HasQueryFilter(card => !card.IsDeleted);
            entity.ToTable("Cards", table =>
            {
                table.HasCheckConstraint("CK_Cards_Front_Length", "LEN([Front]) <= 500");
                table.HasCheckConstraint("CK_Cards_Back_Length", "LEN([Back]) <= 500");
                table.HasCheckConstraint("CK_Cards_SourceType", "[SourceType] IS NULL OR ([SourceType] COLLATE Latin1_General_100_BIN2 IN ('lesson', 'note', 'manual') AND DATALENGTH([SourceType]) = 2 * LEN([SourceType]))");
            });
            entity.HasKey(card => card.Id);
            entity.Property(card => card.Id).HasDefaultValueSql("NEWID()");
            entity.Property(card => card.Front).HasMaxLength(500).IsRequired();
            entity.Property(card => card.Back).HasMaxLength(500).IsRequired();
            entity.Property(card => card.Note).HasDefaultValue(string.Empty).IsRequired();
            entity.Property(card => card.Week).HasDefaultValue(0);
            entity.Property(card => card.Due).HasDefaultValueSql("CONVERT(date, GETUTCDATE())");
            entity.Property(card => card.IntervalDays).HasDefaultValue(0);
            entity.Property(card => card.Ease).HasDefaultValue(2.5d);
            entity.Property(card => card.Reps).HasDefaultValue(0);
            entity.Property(card => card.Lapses).HasDefaultValue(0);
            entity.Property(card => card.IsNew).HasDefaultValue(true);
            entity.Property(card => card.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(card => card.FrontEn).HasColumnType("nvarchar(max)");
            entity.Property(card => card.FrontVi).HasColumnType("nvarchar(max)");
            entity.Property(card => card.SourceType).HasMaxLength(6);
            entity.Property(card => card.SourceKey).HasMaxLength(450).UseCollation("Latin1_General_100_BIN2");
            entity.HasIndex(card => new { card.UserId, card.SourceKey }).IsUnique()
                .HasFilter("[SourceKey] IS NOT NULL").HasDatabaseName("UX_Cards_UserId_SourceKey");
            entity.HasOne<Lesson>().WithMany().HasForeignKey(card => card.LessonId).OnDelete(DeleteBehavior.NoAction);
            entity.HasIndex(card => new { card.UserId, card.SeedKey })
                .IsUnique()
                .HasFilter("[SeedKey] IS NOT NULL")
                .HasDatabaseName("UX_Cards_UserId_SeedKey");
            entity.HasIndex(card => new { card.UserId, card.IsNew, card.Due })
                .HasDatabaseName("IX_Cards_UserId_IsNew_Due");
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(card => card.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Stage>(entity =>
        {
            entity.ToTable("Stages", table =>
            {
                table.HasCheckConstraint("CK_Stages_Number", "[Number] BETWEEN 1 AND 12");


            });
            entity.HasKey(stage => stage.Number);
            entity.Property(stage => stage.Number).ValueGeneratedNever();
            entity.Property(stage => stage.Title).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(stage => stage.Goal).HasColumnType("nvarchar(max)").IsRequired();
        });

        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.ToTable("Lessons", table =>
            {
                table.HasCheckConstraint("CK_Lessons_Number", "[Number] BETWEEN 1 AND 84");
                table.HasCheckConstraint("CK_Lessons_Kind", "[Kind] COLLATE Latin1_General_100_BIN2 IN ('normal', 'review')");
                table.HasCheckConstraint("CK_Lessons_TalkType", "[TalkType] COLLATE Latin1_General_100_BIN2 IN ('fluency', 'accuracy') AND DATALENGTH([TalkType]) = 2 * LEN([TalkType])");
                table.HasCheckConstraint("CK_Lessons_ContentJson", "ISJSON([ContentJson]) = 1");
                table.HasCheckConstraint("CK_Lessons_ContentVersion", "[ContentVersion] > 0");
            });
            entity.HasKey(lesson => lesson.Id);
            entity.Property(lesson => lesson.Id).ValueGeneratedNever();
            entity.Property(lesson => lesson.Title).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(lesson => lesson.Kind).HasMaxLength(6).IsRequired();
            entity.Property(lesson => lesson.TalkType).HasMaxLength(8).IsRequired();
            entity.Property(lesson => lesson.ContentJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(lesson => lesson.ContentHash).HasColumnType("char(64)").IsRequired();
            entity.HasIndex(lesson => lesson.Number).IsUnique().HasDatabaseName("UX_Lessons_Number");
            entity.HasOne<Stage>().WithMany().HasForeignKey(lesson => lesson.StageNumber).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<UserFact>(entity =>
        {
            entity.ToTable("UserFacts", table =>
                table.HasCheckConstraint("CK_UserFacts_Key", "LEN([Key]) > 0"));
            entity.HasKey(fact => new { fact.UserId, fact.Key });
            // SQL Server's default EF key comparer ignores case even on a BIN2 column.
            entity.Property(fact => fact.Key).HasMaxLength(32).UseCollation("Latin1_General_100_BIN2").IsRequired()
                .Metadata.SetValueComparer(new ValueComparer<string>(
                    (left, right) => string.Equals(left, right, StringComparison.Ordinal),
                    key => StringComparer.Ordinal.GetHashCode(key),
                    key => key));
            entity.Property(fact => fact.Value).HasColumnType("nvarchar(max)").IsRequired();
            entity.HasOne<ApplicationUser>().WithMany().HasForeignKey(fact => fact.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews", table =>
                table.HasCheckConstraint("CK_Reviews_Grade", "[Grade] BETWEEN 0 AND 3"));
            entity.HasKey(review => review.Id);
            entity.Property(review => review.Id).UseIdentityColumn();
            entity.Property(review => review.Grade).IsRequired();
            entity.Property(review => review.WasNew).HasDefaultValue(false);
            entity.Property(review => review.ReviewedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(review => new { review.UserId, review.ReviewedAt })
                .HasDatabaseName("IX_Reviews_UserId_ReviewedAt");
            entity.HasIndex(review => new { review.UserId, review.ReviewedOn });
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(review => review.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Card>()
                .WithMany()
                .HasForeignKey(review => review.CardId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Note>(entity =>
        {
            entity.ToTable("Notes", table =>
                table.HasCheckConstraint("CK_Notes_Vi_Length", "LEN([Vi]) <= 500"));
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Id).HasDefaultValueSql("NEWID()");
            entity.Property(note => note.Vi).HasMaxLength(500).IsRequired();
            entity.Property(note => note.OptionsJson).HasColumnName("Options").HasColumnType("nvarchar(max)").HasDefaultValue("[]");
            entity.Property(note => note.Carded).HasColumnType("nvarchar(max)");
            entity.Property(note => note.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(note => new { note.UserId, note.CreatedAt })
                .HasDatabaseName("IX_Notes_UserId_CreatedAt");
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(note => note.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AiRequestLog>(entity =>
        {
            entity.ToTable("AiRequests");
            entity.HasKey(request => request.Id);
            entity.Property(request => request.Id).UseIdentityColumn();
            entity.Property(request => request.Kind).HasMaxLength(100).HasDefaultValue("suggest");
            entity.Property(request => request.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(request => new { request.UserId, request.CreatedAt })
                .HasDatabaseName("IX_AiRequests_UserId_CreatedAt");
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(request => request.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
