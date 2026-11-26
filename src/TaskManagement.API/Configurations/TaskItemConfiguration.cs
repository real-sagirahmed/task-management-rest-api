using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.API.Models;

namespace TaskManagement.API.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("Tasks");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(t => t.Description)
            .HasMaxLength(2000);

        builder.Property(t => t.Status)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(t => t.Priority)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasIndex(t => new { t.UserId, t.CreatedAt })
            .HasDatabaseName("IX_Tasks_UserId_CreatedAt");

        builder.HasIndex(t => new { t.UserId, t.Status })
            .HasDatabaseName("IX_Tasks_UserId_Status");

        builder.HasIndex(t => new { t.UserId, t.DueDate })
            .HasDatabaseName("IX_Tasks_UserId_DueDate");

        // ARCHITECTURAL INTENT: Restrict user deletion when Tasks exist to prevent accidental task loss;
        // accounts are deactivated via IsActive = false rather than hard-deleted.
        builder.HasOne(t => t.User)
            .WithMany(u => u.Tasks)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
