using Claims.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Data;

public class ClaimsDbContext(DbContextOptions<ClaimsDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Policy> Policies => Set<Policy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<InfoRequest> InfoRequests => Set<InfoRequest>();
    public DbSet<ClaimStatusChange> ClaimStatusChanges => Set<ClaimStatusChange>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<UserRole>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<InsuranceType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ClaimStatus>().HaveConversion<string>().HaveMaxLength(20);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(user =>
        {
            user.Property(u => u.FullName).HasMaxLength(100);
            user.Property(u => u.Email).HasMaxLength(200);
            user.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Policy>(policy =>
        {
            policy.Property(p => p.PolicyNumber).HasMaxLength(30);
            policy.HasIndex(p => p.PolicyNumber).IsUnique();
            policy.Property(p => p.Market).HasMaxLength(2);
            policy.Property(p => p.Currency).HasMaxLength(3);
            policy.HasOne(p => p.Holder).WithMany().HasForeignKey(p => p.HolderId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Claim>(claim =>
        {
            claim.Property(c => c.ClaimNumber).HasMaxLength(30);
            claim.HasIndex(c => c.ClaimNumber).IsUnique();
            claim.Property(c => c.Version).IsRowVersion();
            claim.Property(c => c.Location).HasMaxLength(200);
            claim.Property(c => c.Description).HasMaxLength(2000);
            claim.Property(c => c.RejectionReason).HasMaxLength(1000);
            claim.HasOne(c => c.Policy).WithMany().HasForeignKey(c => c.PolicyId).OnDelete(DeleteBehavior.Restrict);
            claim.HasOne(c => c.Claimant).WithMany().HasForeignKey(c => c.ClaimantId).OnDelete(DeleteBehavior.Restrict);
            claim.HasOne(c => c.AssignedOfficer).WithMany().HasForeignKey(c => c.AssignedOfficerId).OnDelete(DeleteBehavior.Restrict);
            claim.HasMany(c => c.InfoRequests).WithOne(r => r.Claim).HasForeignKey(r => r.ClaimId).OnDelete(DeleteBehavior.Cascade);
            claim.HasMany(c => c.StatusChanges).WithOne(s => s.Claim).HasForeignKey(s => s.ClaimId).OnDelete(DeleteBehavior.Cascade);
            claim.HasIndex(c => new { c.Status, c.SubmittedAt });
            claim.HasIndex(c => new { c.AssignedOfficerId, c.Status });
            claim.HasIndex(c => c.ClaimantId);
        });

        modelBuilder.Entity<InfoRequest>(request =>
        {
            request.Property(r => r.Question).HasMaxLength(1000);
            request.Property(r => r.Response).HasMaxLength(2000);
            request.HasOne(r => r.RequestedBy).WithMany().HasForeignKey(r => r.RequestedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClaimStatusChange>(change =>
        {
            change.Property(s => s.Note).HasMaxLength(1000);
            change.HasOne(s => s.Actor).WithMany().HasForeignKey(s => s.ActorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(notification =>
        {
            notification.Property(n => n.Message).HasMaxLength(300);
            notification.HasOne(n => n.User).WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
            notification.HasOne(n => n.Claim).WithMany().HasForeignKey(n => n.ClaimId).OnDelete(DeleteBehavior.Cascade);
            notification.HasIndex(n => new { n.UserId, n.CreatedAt });
        });

        modelBuilder.Entity<ProcessedEvent>(processed => processed.HasKey(p => p.EventId));
    }
}
