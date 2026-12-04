using HireFlow.Api.Data;
using HireFlow.Api.Domain;
using HireFlow.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HireFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Employer)]
[Route("api/v1/employer")]
public class EmployerController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    private Task<Company> MyCompany() => db.Companies.SingleAsync(c => c.OwnerUserId == this.UserId());

    [HttpGet("company")]
    public async Task<CompanyDto> GetCompany()
    {
        var c = await MyCompany();
        return new CompanyDto(c.Id, c.Name, c.Description, c.Website, c.City, c.Verification);
    }

    [HttpPut("company")]
    public async Task<IActionResult> PutCompany(CompanyRequest request)
    {
        var c = await MyCompany();
        (c.Name, c.Description, c.Website, c.City) = (request.Name, request.Description ?? "", request.Website ?? "", request.City ?? "");
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("jobs")]
    public async Task<List<JobDto>> Jobs()
    {
        var company = await MyCompany();
        var jobs = await db.Jobs.Include(j => j.Company)
            .Where(j => j.CompanyId == company.Id && j.Status != JobStatus.Removed)
            .OrderByDescending(j => j.CreatedAt).ToListAsync();
        return jobs.Select(JobsController.ToDto).ToList();
    }

    [HttpPost("jobs")]
    public async Task<ActionResult<JobDto>> CreateJob(JobRequest request)
    {
        var company = await MyCompany();
        var now = clock.GetUtcNow().UtcDateTime;
        var job = new Job { CompanyId = company.Id, Company = company, Status = JobStatus.Draft, CreatedAt = now, ExpiresAt = now.AddDays(30) };
        ApplyRequest(job, request);
        db.Jobs.Add(job);
        await db.SaveChangesAsync();
        return JobsController.ToDto(job);
    }

    [HttpPut("jobs/{id:guid}")]
    public async Task<IActionResult> UpdateJob(Guid id, JobRequest request)
    {
        var job = await OwnedJob(id);
        if (job is null) return NotFound();
        ApplyRequest(job, request);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Publish a draft: it goes live only once the company is verified, otherwise it waits for review.</summary>
    [HttpPost("jobs/{id:guid}/publish")]
    public async Task<ActionResult<JobDto>> Publish(Guid id)
    {
        var job = await OwnedJob(id);
        if (job is null) return NotFound();
        if (job.Company.Verification == VerificationStatus.Blocked) return Forbid();
        job.Status = job.Company.Verification == VerificationStatus.Verified ? JobStatus.Live : JobStatus.PendingReview;
        await db.SaveChangesAsync();
        return JobsController.ToDto(job);
    }

    [HttpPost("jobs/{id:guid}/close")]
    public async Task<IActionResult> Close(Guid id)
    {
        var job = await OwnedJob(id);
        if (job is null) return NotFound();
        job.Status = JobStatus.Closed;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("applications")]
    public async Task<List<ApplicationDto>> Applications(Guid? jobId)
    {
        var company = await MyCompany();
        var query = db.JobApplications.Where(a => a.Job.CompanyId == company.Id);
        if (jobId is not null) query = query.Where(a => a.JobId == jobId);
        return await query.OrderByDescending(a => a.CreatedAt)
            .Select(a => new ApplicationDto(a.Id, a.JobId, a.Job.Title, a.Job.Company.Name, a.Candidate.FullName, a.Status, a.CreatedAt))
            .ToListAsync();
    }

    [HttpGet("applications/{id:guid}/resume")]
    public async Task<IActionResult> ApplicationResume(Guid id)
    {
        var company = await MyCompany();
        var application = await db.JobApplications.SingleOrDefaultAsync(a => a.Id == id && a.Job.CompanyId == company.Id);
        if (application is null) return NotFound();
        db.AuditLogs.Add(new AuditLog
        {
            ActorId = this.UserId(), Action = "ViewResume", Target = application.Id.ToString(), CreatedAt = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync();
        return Content(application.ResumeSnapshotJson, "application/json");
    }

    [HttpPut("applications/{id:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid id, StatusRequest request)
    {
        var company = await MyCompany();
        var application = await db.JobApplications.SingleOrDefaultAsync(a => a.Id == id && a.Job.CompanyId == company.Id);
        if (application is null) return NotFound();
        application.Status = request.Status;
        application.History.Add(new ApplicationStatusHistory
        {
            Status = request.Status, ChangedBy = this.UserId(), ChangedAt = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync();
        return NoContent();
    }

    private Task<Job?> OwnedJob(Guid id) =>
        db.Jobs.Include(j => j.Company).SingleOrDefaultAsync(j => j.Id == id && j.Company.OwnerUserId == this.UserId());

    private static void ApplyRequest(Job job, JobRequest r) =>
        (job.Title, job.Description, job.Location, job.IsRemote, job.EmploymentType, job.MinExperienceYears, job.SalaryMin, job.SalaryMax) =
        (r.Title, r.Description, r.Location, r.IsRemote, r.EmploymentType, r.MinExperienceYears, r.SalaryMin, r.SalaryMax);
}
