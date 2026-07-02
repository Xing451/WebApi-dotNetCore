using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Todo> Todos { get; set; }
    public DbSet<User> User { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // 配置 User 实体
        modelBuilder.Entity<User>().ToTable("users");
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).UseIdentityColumn();
            entity.Property(e => e.Guid)
            .IsRequired()
            .HasDefaultValueSql("gen_random_uuid()")
            .IsUnicode();
            entity.Property(e => e.UserName)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.PasswordHash)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.LastLoginAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true);
        });






        // 配置表名
        modelBuilder.Entity<Todo>().ToTable("todos");

        modelBuilder.Entity<Todo>(entity =>
        {
            entity.ToTable("todos");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).UseIdentityColumn();
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.DueBy).HasColumnType("date");
            entity.Property(e => e.IsComplete).HasDefaultValue(false);

            entity.Property(e => e.UserId).IsRequired();

            // 配置关联关系 - 取消注释并完善
            entity.HasOne(t => t.User)
                .WithMany(u => u.Todos)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}