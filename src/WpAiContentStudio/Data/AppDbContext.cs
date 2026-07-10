using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WpAiContentStudio.Data.Entities;

namespace WpAiContentStudio.Data;

public class AppDbContext : DbContext, IDataProtectionKeyContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Site> Sites => Set<Site>();
    public DbSet<ContextFile> ContextFiles => Set<ContextFile>();
    public DbSet<GenerationRequest> GenerationRequests => Set<GenerationRequest>();
    public DbSet<GenerationRequestContextFile> GenerationRequestContextFiles => Set<GenerationRequestContextFile>();
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Site>(entity =>
        {
            entity.ToTable("sites");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
            entity.Property(e => e.BaseUrl).HasColumnName("base_url").HasMaxLength(500).IsRequired();
            entity.Property(e => e.WpUsername).HasColumnName("wp_username").HasMaxLength(200).IsRequired();
            entity.Property(e => e.WpAppPasswordEncrypted).HasColumnName("wp_app_password").IsRequired();
            entity.Property(e => e.ThemeSlug).HasColumnName("theme_slug").HasMaxLength(200).IsRequired();
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
        });

        modelBuilder.Entity<DataProtectionKey>(entity =>
        {
            entity.ToTable("data_protection_keys");
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<ContextFile>(entity =>
        {
            entity.ToTable("context_files");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.OriginalName).HasColumnName("original_name").HasMaxLength(500).IsRequired();
            entity.Property(e => e.FileType).HasColumnName("file_type").HasMaxLength(10).IsRequired();
            entity.Property(e => e.ExtractedText).HasColumnName("extracted_text").IsRequired();
            entity.Property(e => e.SizeBytes).HasColumnName("size_bytes");
            entity.Property(e => e.UploadedAt)
                .HasColumnName("uploaded_at")
                .HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
        });

        modelBuilder.Entity<GenerationRequest>(entity =>
        {
            entity.ToTable("generation_requests");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.SiteId).HasColumnName("site_id").IsRequired();
            entity.Property(e => e.ContentType).HasColumnName("content_type").HasMaxLength(50).IsRequired();
            entity.Property(e => e.TitleHint).HasColumnName("title_hint").HasMaxLength(500);
            entity.Property(e => e.Brief).HasColumnName("brief").IsRequired();
            entity.Property(e => e.Model).HasColumnName("model").HasMaxLength(100).IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
            entity.Property(e => e.WpPostId).HasColumnName("wp_post_id");
            entity.Property(e => e.GeneratedMarkup).HasColumnName("generated_markup");
            entity.Property(e => e.CreatedAt)
                .HasColumnName("created_at")
                .HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");

            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GenerationRequestContextFile>(entity =>
        {
            entity.ToTable("generation_request_context_files");
            entity.HasKey(e => new { e.GenerationRequestId, e.ContextFileId });

            entity.Property(e => e.GenerationRequestId).HasColumnName("generation_request_id");
            entity.Property(e => e.ContextFileId).HasColumnName("context_file_id");

            entity.HasOne(e => e.GenerationRequest)
                .WithMany(g => g.ContextFiles)
                .HasForeignKey(e => e.GenerationRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.ContextFile)
                .WithMany()
                .HasForeignKey(e => e.ContextFileId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
