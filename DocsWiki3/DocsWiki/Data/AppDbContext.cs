using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocsWiki.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Attachment> Attachments => Set<Attachment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // pg_trgm: индексы для быстрого поиска ILIKE '%...%'
        b.HasPostgresExtension("pg_trgm");
        // «Натуральная» сортировка: «Статья 2» идёт перед «Статья 10», регистр не важен
        b.HasCollation("natural_ru", locale: "ru-u-kn-true-ks-level2", provider: "icu", deterministic: false);

        b.Entity<Project>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.NameNormalized).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.HasIndex(x => x.NameNormalized).IsUnique();
        });

        b.Entity<Article>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.TitleNormalized).HasMaxLength(200).IsRequired();
            e.Property(x => x.Content).IsRequired();
            e.HasIndex(x => new { x.ProjectId, x.TitleNormalized }).IsUnique();
            e.HasIndex(x => new { x.ProjectId, x.UpdatedAt });
            e.HasIndex(x => x.Title).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("IX_Articles_Title_trgm");
            e.HasIndex(x => x.Content).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("IX_Articles_Content_trgm");
            e.HasOne(x => x.Project).WithMany(p => p.Articles)
                .HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Author).WithMany()
                .HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LastEditor).WithMany()
                .HasForeignKey(x => x.LastEditorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Attachment>(e =>
        {
            e.Property(x => x.FileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.StoredName).HasMaxLength(64).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.StoredName).IsUnique();
            e.HasIndex(x => new { x.ProjectId, x.UploadedAt });
            e.HasOne(x => x.Project).WithMany(p => p.Attachments)
                .HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Uploader).WithMany()
                .HasForeignKey(x => x.UploaderId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
