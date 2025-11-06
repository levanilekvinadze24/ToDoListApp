using Microsoft.EntityFrameworkCore;
using TodoListApp.Services.Database.Entities;

namespace TodoListApp.Services.Database.Data;

public class TodoListDbContext : DbContext
{
    public TodoListDbContext(DbContextOptions<TodoListDbContext> options)
        : base(options)
    {
    }

    public DbSet<TodoListEntity> TodoLists => this.Set<TodoListEntity>();

    public DbSet<TaskEntity> Tasks => this.Set<TaskEntity>();

    // Tagging
    public DbSet<TagEntity> Tags => this.Set<TagEntity>();

    public DbSet<TaskTagEntity> TaskTags => this.Set<TaskTagEntity>();

    public DbSet<CommentEntity> Comments => this.Set<CommentEntity>();

    // Shares
    public DbSet<TodoListShareEntity> TodoListShares => this.Set<TodoListShareEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ----- TodoList -----
        _ = modelBuilder.Entity<TodoListEntity>(b =>
        {
            _ = b.HasKey(x => x.Id);
            _ = b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            _ = b.Property(x => x.Description).HasMaxLength(2000);

            // CreatedUtc default at DB level
            _ = b.Property(x => x.CreatedUtc)
                 .HasDefaultValueSql("GETUTCDATE()")
                 .IsRequired();

            _ = b.Property(x => x.OwnerUserId).HasMaxLength(450);

            _ = b.HasMany(x => x.Tasks)
                .WithOne(t => t.TodoList!)
                .HasForeignKey(t => t.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);

            _ = b.HasMany(x => x.Shares)
                .WithOne(s => s.TodoList!)
                .HasForeignKey(s => s.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ----- Tasks -----
        _ = modelBuilder.Entity<TaskEntity>()
            .HasIndex(t => new { t.TodoListId, t.IsCompleted });

        _ = modelBuilder.Entity<TaskEntity>()
            .Property(t => t.Title).HasMaxLength(200).IsRequired();

        _ = modelBuilder.Entity<TaskEntity>()
            .Property(t => t.Description).HasMaxLength(2000);

        // ----- Shares -----
        _ = modelBuilder.Entity<TodoListShareEntity>(b =>
        {
            _ = b.HasKey(x => x.Id);
            _ = b.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            _ = b.Property(x => x.Role).IsRequired();
            _ = b.Property(x => x.CreatedUtc).HasDefaultValueSql("GETUTCDATE()");
            _ = b.HasIndex(x => new { x.TodoListId, x.UserId }).IsUnique();
        });

        // ----- Tags -----
        _ = modelBuilder.Entity<TagEntity>(b =>
        {
            _ = b.Property(x => x.Name).HasMaxLength(64).IsRequired();
            _ = b.HasIndex(x => x.Name).IsUnique();
        });

        // ----- TaskTag (many-to-many) -----
        _ = modelBuilder.Entity<TaskTagEntity>(b =>
        {
            _ = b.HasKey(x => new { x.TaskId, x.TagId });
            _ = b.HasOne(x => x.Task).WithMany(t => t.TaskTags).HasForeignKey(x => x.TaskId);
            _ = b.HasOne(x => x.Tag).WithMany(t => t.TaskTags).HasForeignKey(x => x.TagId);
        });

        // ----- Comments -----
        _ = modelBuilder.Entity<CommentEntity>(b =>
        {
            _ = b.Property(x => x.Text).HasMaxLength(2000).IsRequired();
            _ = b.HasIndex(x => x.TaskId);
            _ = b.HasOne(x => x.Task)
                .WithMany(t => t.Comments)
                .HasForeignKey(x => x.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
