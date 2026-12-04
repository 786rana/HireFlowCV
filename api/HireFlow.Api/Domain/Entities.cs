using Microsoft.AspNetCore.Identity;

namespace HireFlow.Api.Domain;

public static class Roles
{
    public const string Candidate = "Candidate";
    public const string Employer = "Employer";
    public const string Admin = "Admin";
}

public enum VerificationStatus { Pending, Verified, Blocked }
public enum JobStatus { Draft, PendingReview, Live, Closed, Removed }
public enum EmploymentType { FullTime, PartTime, Contract, Internship }
public enum ApplicationStatus { Applied, UnderReview, Shortlisted, Interview, Rejected, Hired }

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";
    public bool IsBlocked { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CandidateProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Headline { get; set; } = "";
    public string Phone { get; set; } = "";
    public string City { get; set; } = "";
    public string Summary { get; set; } = "";
}

public class Company
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Website { get; set; } = "";
    public string City { get; set; } = "";
    public VerificationStatus Verification { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class Resume
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string Title { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public string City { get; set; } = "";
    public string Summary { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ResumeEducation> Educations { get; set; } = [];
    public List<ResumeExperience> Experiences { get; set; } = [];
    public List<ResumeSkill> Skills { get; set; } = [];
}

public class ResumeEducation
{
    public Guid Id { get; set; }
    public Guid ResumeId { get; set; }
    public string Institution { get; set; } = "";
    public string Degree { get; set; } = "";
    public string StartYear { get; set; } = "";
    public string EndYear { get; set; } = "";
}

public class ResumeExperience
{
    public Guid Id { get; set; }
    public Guid ResumeId { get; set; }
    public string Company { get; set; } = "";
    public string Role { get; set; } = "";
    public string StartDate { get; set; } = "";
    public string EndDate { get; set; } = "";
    public string Description { get; set; } = "";
}

public class ResumeSkill
{
    public Guid Id { get; set; }
    public Guid ResumeId { get; set; }
    public string Name { get; set; } = "";
}

public class Job
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
    public bool IsRemote { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public int MinExperienceYears { get; set; }
    public int? SalaryMin { get; set; }
    public int? SalaryMax { get; set; }
    public JobStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class JobApplication
{
    public Guid Id { get; set; }
    public Guid JobId { get; set; }
    public Job Job { get; set; } = null!;
    public Guid CandidateId { get; set; }
    public AppUser Candidate { get; set; } = null!;
    public string ResumeSnapshotJson { get; set; } = "";
    public ApplicationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ApplicationStatusHistory> History { get; set; } = [];
}

public class SavedJob
{
    public Guid Id { get; set; }
    public Guid CandidateId { get; set; }
    public Guid JobId { get; set; }
    public Job Job { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class ApplicationStatusHistory
{
    public Guid Id { get; set; }
    public Guid ApplicationId { get; set; }
    public ApplicationStatus Status { get; set; }
    public Guid ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }
}

public class AuditLog
{
    public Guid Id { get; set; }
    public Guid ActorId { get; set; }
    public string Action { get; set; } = "";
    public string Target { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
