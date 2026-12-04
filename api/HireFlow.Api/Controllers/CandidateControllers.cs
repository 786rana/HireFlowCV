using System.Text.Json;
using HireFlow.Api.Data;
using HireFlow.Api.Domain;
using HireFlow.Api.Dtos;
using HireFlow.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HireFlow.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Candidate)]
[Route("api/v1/candidates/profile")]
public class CandidateProfileController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CandidateProfileDto>> Get()
    {
        var p = await db.CandidateProfiles.SingleAsync(x => x.UserId == this.UserId());
        return new CandidateProfileDto(p.Headline, p.Phone, p.City, p.Summary);
    }

    [HttpPut]
    public async Task<IActionResult> Put(CandidateProfileDto dto)
    {
        var p = await db.CandidateProfiles.SingleAsync(x => x.UserId == this.UserId());
        (p.Headline, p.Phone, p.City, p.Summary) = (dto.Headline, dto.Phone, dto.City, dto.Summary);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Authorize(Roles = Roles.Candidate)]
[Route("api/v1/resumes")]
public class ResumesController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    private IQueryable<Resume> Owned() => db.Resumes
        .Include(r => r.Educations).Include(r => r.Experiences).Include(r => r.Skills)
        .Where(r => r.OwnerId == this.UserId());

    [HttpGet]
    public async Task<List<ResumeDto>> List() =>
        (await Owned().OrderByDescending(r => r.UpdatedAt).ToListAsync()).Select(ToDto).ToList();

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ResumeDto>> Get(Guid id)
    {
        var resume = await Owned().SingleOrDefaultAsync(r => r.Id == id);
        return resume is null ? NotFound() : ToDto(resume);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var resume = await Owned().SingleOrDefaultAsync(r => r.Id == id);
        if (resume is null) return NotFound();
        return File(ResumePdfGenerator.Generate(ToDto(resume)), "application/pdf", $"{FileNameSafe(resume.Title)}.pdf");
    }

    private static string FileNameSafe(string name) =>
        string.Concat(name.Where(c => !Path.GetInvalidFileNameChars().Contains(c))).Trim() is { Length: > 0 } safe ? safe : "cv";

    [HttpPost]
    public async Task<ActionResult<ResumeDto>> Create(ResumeRequest request)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var resume = new Resume { OwnerId = this.UserId(), CreatedAt = now };
        Apply(resume, request, now);
        db.Resumes.Add(resume);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = resume.Id }, ToDto(resume));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ResumeDto>> Update(Guid id, ResumeRequest request)
    {
        var resume = await Owned().SingleOrDefaultAsync(r => r.Id == id);
        if (resume is null) return NotFound();
        db.RemoveRange(resume.Educations);
        db.RemoveRange(resume.Experiences);
        db.RemoveRange(resume.Skills);
        Apply(resume, request, clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync();
        return ToDto(resume);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var resume = await Owned().SingleOrDefaultAsync(r => r.Id == id);
        if (resume is null) return NotFound();
        db.Resumes.Remove(resume);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(Resume r, ResumeRequest q, DateTime now)
    {
        (r.Title, r.FullName, r.Email, r.Phone, r.City, r.Summary, r.UpdatedAt) =
            (q.Title, q.FullName, q.Email, q.Phone ?? "", q.City ?? "", q.Summary ?? "", now);
        r.Educations = (q.Educations ?? []).Select(e => new ResumeEducation
            { Institution = e.Institution, Degree = e.Degree, StartYear = e.StartYear, EndYear = e.EndYear }).ToList();
        r.Experiences = (q.Experiences ?? []).Select(e => new ResumeExperience
            { Company = e.Company, Role = e.Role, StartDate = e.StartDate, EndDate = e.EndDate, Description = e.Description }).ToList();
        r.Skills = (q.Skills ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => new ResumeSkill { Name = s.Trim() }).ToList();
    }

    public static ResumeDto ToDto(Resume r) => new(
        r.Id, r.Title, r.FullName, r.Email, r.Phone, r.City, r.Summary,
        r.Educations.Select(e => new EducationDto(e.Institution, e.Degree, e.StartYear, e.EndYear)).ToList(),
        r.Experiences.Select(e => new ExperienceDto(e.Company, e.Role, e.StartDate, e.EndDate, e.Description)).ToList(),
        r.Skills.Select(s => s.Name).ToList(), r.UpdatedAt);
}

[ApiController]
[Authorize(Roles = Roles.Candidate)]
[Route("api/v1/cv-analysis")]
public class CvAnalysisController : ControllerBase
{
    [HttpPost]
    public CvCheckResult Check(CvCheckRequest request) =>
        CvKeywordAnalyzer.Analyze(request.CvText, request.JobDescription);

    /// <summary>Reads text from an uploaded PDF or DOCX. The file is processed in memory and never stored.</summary>
    [HttpPost("extract-text")]
    [RequestSizeLimit(CvTextExtractor.MaxBytes + 4096)]
    public async Task<ActionResult<CvTextResult>> ExtractText(IFormFile file)
    {
        if (file.Length > CvTextExtractor.MaxBytes) return BadRequest("The file is larger than 5 MB.");
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        try
        {
            return new CvTextResult(CvTextExtractor.Extract(buffer.ToArray()));
        }
        catch (UnsupportedCvFileException e)
        {
            return BadRequest(e.Message);
        }
    }
}

[ApiController]
[Route("api/v1/jobs")]
public class JobsController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<JobDto>> Search(
        string? q, string? location, EmploymentType? type, int? maxExperience, bool? remote, int? minSalary,
        int page = 1, int pageSize = 20)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);
        var now = clock.GetUtcNow().UtcDateTime;
        var query = db.Jobs.Include(j => j.Company).Where(j => j.Status == JobStatus.Live && j.ExpiresAt > now);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(j => j.Title.Contains(q));
        if (!string.IsNullOrWhiteSpace(location)) query = query.Where(j => j.Location.Contains(location));
        if (type is not null) query = query.Where(j => j.EmploymentType == type);
        if (maxExperience is not null) query = query.Where(j => j.MinExperienceYears <= maxExperience);
        if (remote == true) query = query.Where(j => j.IsRemote);
        if (minSalary is not null) query = query.Where(j => j.SalaryMax >= minSalary);

        var total = await query.CountAsync();
        var items = await query.OrderByDescending(j => j.CreatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<JobDto>(items.Select(ToDto).ToList(), total, page, pageSize);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobDto>> Get(Guid id)
    {
        var job = await db.Jobs.Include(j => j.Company).SingleOrDefaultAsync(j => j.Id == id && j.Status == JobStatus.Live);
        return job is null ? NotFound() : ToDto(job);
    }

    [HttpPost("{id:guid}/apply")]
    [Authorize(Roles = Roles.Candidate)]
    public async Task<IActionResult> Apply(Guid id, ApplyRequest request)
    {
        var userId = this.UserId();
        var now = clock.GetUtcNow().UtcDateTime;
        var job = await db.Jobs.SingleOrDefaultAsync(j => j.Id == id && j.Status == JobStatus.Live && j.ExpiresAt > now);
        if (job is null) return NotFound();
        var resume = await db.Resumes
            .Include(r => r.Educations).Include(r => r.Experiences).Include(r => r.Skills)
            .SingleOrDefaultAsync(r => r.Id == request.ResumeId && r.OwnerId == userId);
        if (resume is null) return BadRequest("Resume not found.");
        if (await db.JobApplications.AnyAsync(a => a.JobId == id && a.CandidateId == userId))
            return Conflict("You have already applied to this job.");

        db.JobApplications.Add(new JobApplication
        {
            JobId = id,
            CandidateId = userId,
            ResumeSnapshotJson = JsonSerializer.Serialize(ResumesController.ToDto(resume)),
            Status = ApplicationStatus.Applied,
            CreatedAt = now,
            History = [new ApplicationStatusHistory { Status = ApplicationStatus.Applied, ChangedBy = userId, ChangedAt = now }],
        });
        await db.SaveChangesAsync();
        return Created();
    }

    [HttpPost("{id:guid}/save")]
    [Authorize(Roles = Roles.Candidate)]
    public async Task<IActionResult> Save(Guid id)
    {
        var userId = this.UserId();
        var now = clock.GetUtcNow().UtcDateTime;
        if (!await db.Jobs.AnyAsync(j => j.Id == id && j.Status == JobStatus.Live && j.ExpiresAt > now)) return NotFound();
        if (!await db.SavedJobs.AnyAsync(s => s.CandidateId == userId && s.JobId == id))
        {
            db.SavedJobs.Add(new SavedJob { CandidateId = userId, JobId = id, CreatedAt = now });
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    [HttpDelete("{id:guid}/save")]
    [Authorize(Roles = Roles.Candidate)]
    public async Task<IActionResult> Unsave(Guid id)
    {
        var userId = this.UserId();
        await db.SavedJobs.Where(s => s.CandidateId == userId && s.JobId == id).ExecuteDeleteAsync();
        return NoContent();
    }

    public static JobDto ToDto(Job j) => new(
        j.Id, j.Title, j.Description, j.Location, j.IsRemote, j.EmploymentType, j.MinExperienceYears,
        j.SalaryMin, j.SalaryMax, j.Status, j.Company.Name, j.CreatedAt);
}

[ApiController]
[Authorize(Roles = Roles.Candidate)]
[Route("api/v1/saved-jobs")]
public class SavedJobsController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>Saved jobs that are still open; closed, removed or expired ones are hidden.</summary>
    [HttpGet]
    public async Task<List<JobDto>> List()
    {
        var userId = this.UserId();
        var now = clock.GetUtcNow().UtcDateTime;
        var saved = await db.SavedJobs
            .Include(s => s.Job).ThenInclude(j => j.Company)
            .Where(s => s.CandidateId == userId && s.Job.Status == JobStatus.Live && s.Job.ExpiresAt > now)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync();
        return saved.Select(s => JobsController.ToDto(s.Job)).ToList();
    }
}

[ApiController]
[Authorize(Roles = Roles.Candidate)]
[Route("api/v1/applications")]
public class MyApplicationsController(AppDbContext db) : ControllerBase
{
    [HttpGet("my-applications")]
    public async Task<List<ApplicationDto>> Mine()
    {
        var userId = this.UserId();
        return await db.JobApplications
            .Where(a => a.CandidateId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new ApplicationDto(
                a.Id, a.JobId, a.Job.Title, a.Job.Company.Name, a.Candidate.FullName, a.Status, a.CreatedAt))
            .ToListAsync();
    }
}
