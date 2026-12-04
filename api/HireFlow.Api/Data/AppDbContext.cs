using HireFlow.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HireFlow.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<CandidateProfile> CandidateProfiles => Set<CandidateProfile>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Resume> Resumes => Set<Resume>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<SavedJob> SavedJobs => Set<SavedJob>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<CandidateProfile>().HasIndex(x => x.UserId).IsUnique();
        b.Entity<Company>().HasIndex(x => x.OwnerUserId);
        b.Entity<Resume>().HasIndex(x => x.OwnerId);
        b.Entity<Job>().HasIndex(x => new { x.Status, x.Location, x.CreatedAt });
        b.Entity<JobApplication>().HasIndex(x => new { x.JobId, x.CandidateId }).IsUnique();
        b.Entity<JobApplication>().HasIndex(x => new { x.JobId, x.Status });
        b.Entity<JobApplication>().HasMany(x => x.History).WithOne().HasForeignKey(x => x.ApplicationId);
        b.Entity<JobApplication>().HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<JobApplication>().HasOne(x => x.Job).WithMany().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<SavedJob>().HasIndex(x => new { x.CandidateId, x.JobId }).IsUnique();
        b.Entity<SavedJob>().HasOne(x => x.Job).WithMany().HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Resume>().HasMany(x => x.Educations).WithOne().HasForeignKey(x => x.ResumeId);
        b.Entity<Resume>().HasMany(x => x.Experiences).WithOne().HasForeignKey(x => x.ResumeId);
        b.Entity<Resume>().HasMany(x => x.Skills).WithOne().HasForeignKey(x => x.ResumeId);
    }
}
