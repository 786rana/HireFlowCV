using HireFlow.Api.Data;
using HireFlow.Api.Domain;
using HireFlow.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HireFlow.Api.Controllers;

public record AdminUserDto(Guid Id, string FullName, string Email, bool IsBlocked, DateTime CreatedAt);

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/v1/admin")]
public class AdminController(AppDbContext db, UserManager<AppUser> users, TimeProvider clock) : ControllerBase
{
    [HttpGet("stats")]
    public async Task<AdminStats> Stats() => new(
        await db.Users.CountAsync(),
        (await users.GetUsersInRoleAsync(Roles.Candidate)).Count,
        (await users.GetUsersInRoleAsync(Roles.Employer)).Count,
        await db.Jobs.CountAsync(),
        await db.JobApplications.CountAsync());

    [HttpGet("users")]
    public async Task<List<AdminUserDto>> Users() =>
        await db.Users.OrderByDescending(u => u.CreatedAt)
            .Select(u => new AdminUserDto(u.Id, u.FullName, u.Email!, u.IsBlocked, u.CreatedAt)).ToListAsync();

    [HttpPost("users/{id:guid}/block")]
    public async Task<IActionResult> SetBlocked(Guid id, [FromQuery] bool blocked = true)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        user.IsBlocked = blocked;
        Audit(blocked ? "BlockUser" : "UnblockUser", id.ToString());
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("employers")]
    public async Task<List<CompanyDto>> Employers() =>
        await db.Companies.OrderBy(c => c.Verification).ThenByDescending(c => c.CreatedAt)
            .Select(c => new CompanyDto(c.Id, c.Name, c.Description, c.Website, c.City, c.Verification)).ToListAsync();

    [HttpPost("employers/{id:guid}/verification")]
    public async Task<IActionResult> SetVerification(Guid id, [FromQuery] VerificationStatus status)
    {
        var company = await db.Companies.SingleOrDefaultAsync(c => c.Id == id);
        if (company is null) return NotFound();
        company.Verification = status;
        var jobs = await db.Jobs.Where(j => j.CompanyId == id).ToListAsync();
        foreach (var job in jobs)
        {
            if (status == VerificationStatus.Verified && job.Status == JobStatus.PendingReview) job.Status = JobStatus.Live;
            if (status == VerificationStatus.Blocked && job.Status is JobStatus.Live or JobStatus.PendingReview) job.Status = JobStatus.Removed;
        }
        Audit($"Company{status}", id.ToString());
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("jobs")]
    public async Task<List<JobDto>> Jobs() =>
        (await db.Jobs.Include(j => j.Company).OrderByDescending(j => j.CreatedAt).ToListAsync()).Select(JobsController.ToDto).ToList();

    [HttpPost("jobs/{id:guid}/remove")]
    public async Task<IActionResult> RemoveJob(Guid id)
    {
        var job = await db.Jobs.SingleOrDefaultAsync(j => j.Id == id);
        if (job is null) return NotFound();
        job.Status = JobStatus.Removed;
        Audit("RemoveJob", id.ToString());
        await db.SaveChangesAsync();
        return NoContent();
    }

    private void Audit(string action, string target) => db.AuditLogs.Add(new AuditLog
    {
        ActorId = this.UserId(), Action = action, Target = target, CreatedAt = clock.GetUtcNow().UtcDateTime,
    });
}
