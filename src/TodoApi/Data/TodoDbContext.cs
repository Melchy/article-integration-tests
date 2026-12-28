using Microsoft.EntityFrameworkCore;

namespace TodoApi.Data;

public sealed class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<TodoList> Lists => Set<TodoList>();
    public DbSet<TodoItem> Items => Set<TodoItem>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoList>(list =>
        {
            list.Property(l => l.Name).HasMaxLength(100);
            list.Property(l => l.Description).HasMaxLength(500);
            list.HasIndex(l => l.Name).IsUnique();
            list.HasMany(l => l.Items).WithOne().HasForeignKey(i => i.ListId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TodoItem>(item =>
        {
            item.Property(i => i.Title).HasMaxLength(200);
            item.Property(i => i.Priority).HasDefaultValue(Priority.Normal).HasSentinel(Priority.Normal);
            item.HasIndex(i => i.DueDate);
            item.HasMany(i => i.Tags).WithMany(t => t.Items).UsingEntity("ItemTags");
            item.HasMany(i => i.Comments).WithOne().HasForeignKey(c => c.ItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(tag =>
        {
            tag.Property(t => t.Name).HasMaxLength(50);
            tag.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<Comment>(comment =>
        {
            comment.Property(c => c.Author).HasMaxLength(100);
            comment.Property(c => c.Text).HasMaxLength(2000);
        });
    }
}
