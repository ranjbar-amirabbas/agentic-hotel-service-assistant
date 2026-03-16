using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.EntityFrameworkCore;

namespace HotelGuestAgenticSupportPlatform.Persistence;

public sealed class HotelDbContext(DbContextOptions<HotelDbContext> options) : DbContext(options)
{
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<HotelService> HotelServices => Set<HotelService>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<WorkflowExecution> WorkflowExecutions => Set<WorkflowExecution>();
    public DbSet<ExecutionLogEntry> ExecutionLogEntries => Set<ExecutionLogEntry>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
    public DbSet<EventLogRecord> EventLogRecords => Set<EventLogRecord>();
    public DbSet<KnowledgeDocument> KnowledgeDocuments => Set<KnowledgeDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Guest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ExternalReference).HasMaxLength(64);
            entity.Property(x => x.FullName).HasMaxLength(200);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Number).IsUnique();
            entity.Property(x => x.Number).HasMaxLength(16);
        });

        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Channel).HasMaxLength(32);
            entity.HasOne(x => x.Guest)
                .WithMany(x => x.ChatSessions)
                .HasForeignKey(x => x.GuestId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.AuthorRole).HasConversion<string>();
            entity.Property(x => x.MessageType).HasMaxLength(32);
            entity.Property(x => x.CorrelationId).HasMaxLength(64);
            entity.HasOne(x => x.ChatSession)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.ChatSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ServiceCategory>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(120);
        });

        modelBuilder.Entity<HotelService>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.HasOne(x => x.ServiceCategory)
                .WithMany(x => x.Services)
                .HasForeignKey(x => x.ServiceCategoryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MenuItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Section).HasMaxLength(64);
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<ServiceRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Kind).HasConversion<string>();
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.Urgency).HasConversion<string>();
            entity.Property(x => x.CorrelationId).HasMaxLength(64);
        });

        modelBuilder.Entity<WorkflowExecution>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.DetectedIntent).HasConversion<string>();
            entity.Property(x => x.FinalAction).HasConversion<string>();
            entity.Property(x => x.Urgency).HasConversion<string>();
            entity.Property(x => x.CorrelationId).HasMaxLength(64);
            entity.HasMany(x => x.Logs)
                .WithOne(x => x.WorkflowExecution)
                .HasForeignKey(x => x.WorkflowExecutionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ExecutionLogEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.StepName).HasMaxLength(120);
            entity.Property(x => x.StepType).HasMaxLength(64);
        });

        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EventId, x.ConsumerGroup }).IsUnique();
            entity.Property(x => x.EventId).HasMaxLength(64);
            entity.Property(x => x.Topic).HasMaxLength(128);
            entity.Property(x => x.ConsumerGroup).HasMaxLength(128);
        });

        modelBuilder.Entity<EventLogRecord>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.CorrelationId);
            entity.Property(x => x.EventId).HasMaxLength(64);
            entity.Property(x => x.EventType).HasMaxLength(128);
            entity.Property(x => x.Topic).HasMaxLength(128);
            entity.Property(x => x.CorrelationId).HasMaxLength(64);
        });

        modelBuilder.Entity<KnowledgeDocument>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.SourcePath).IsUnique();
            entity.Property(x => x.SourcePath).HasMaxLength(512);
            entity.Property(x => x.Title).HasMaxLength(256);
            entity.Property(x => x.TagsCsv).HasMaxLength(512);
            entity.Property(x => x.ContentHash).HasMaxLength(128);
        });
    }
}
