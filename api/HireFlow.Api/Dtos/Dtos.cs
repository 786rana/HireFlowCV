using System.ComponentModel.DataAnnotations;
using HireFlow.Api.Domain;

namespace HireFlow.Api.Dtos;

public record RegisterRequest(
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required] string Role,
    string? CompanyName);
public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public record AuthResponse(string Token, string Role, string FullName, Guid UserId);
public record ForgotPasswordRequest([Required, EmailAddress] string Email);
public record ResetPasswordRequest([Required, EmailAddress] string Email, [Required] string Token, [Required, MinLength(8)] string NewPassword);

public record CandidateProfileDto(string Headline, string Phone, string City, string Summary);

public record EducationDto(string Institution, string Degree, string StartYear, string EndYear);
public record ExperienceDto(string Company, string Role, string StartDate, string EndDate, string Description);
public record ResumeRequest(
    [Required, StringLength(100)] string Title,
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress] string Email,
    string Phone, string City, string Summary,
    List<EducationDto> Educations, List<ExperienceDto> Experiences, List<string> Skills);
public record ResumeDto(
    Guid Id, string Title, string FullName, string Email, string Phone, string City, string Summary,
    List<EducationDto> Educations, List<ExperienceDto> Experiences, List<string> Skills, DateTime UpdatedAt);

public record JobRequest(
    [Required, StringLength(150)] string Title,
    [Required] string Description,
    [Required] string Location,
    bool IsRemote, EmploymentType EmploymentType, int MinExperienceYears, int? SalaryMin, int? SalaryMax);
public record JobDto(
    Guid Id, string Title, string Description, string Location, bool IsRemote, EmploymentType EmploymentType,
    int MinExperienceYears, int? SalaryMin, int? SalaryMax, JobStatus Status, string CompanyName, DateTime CreatedAt);
public record ApplyRequest(Guid ResumeId);
public record StatusRequest(ApplicationStatus Status);
public record ApplicationDto(Guid Id, Guid JobId, string JobTitle, string CompanyName, string CandidateName, ApplicationStatus Status, DateTime CreatedAt);
public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);

public record CompanyDto(Guid Id, string Name, string Description, string Website, string City, VerificationStatus Verification);
public record CompanyRequest([Required] string Name, string Description, string Website, string City);

public record CvCheckRequest([Required] string CvText, [Required] string JobDescription);
public record CvTextResult(string Text);
public record CvCheckResult(int KeywordMatchPercent, List<string> Matched, List<string> Missing, string Disclaimer);

public enum AssistSection { Summary, Experience }
public record AssistRequest(
    AssistSection Section,
    [Required, StringLength(4000)] string Text,
    [StringLength(150)] string? JobTitle);
public record AssistResult(string Suggestion);

public record AdminStats(int Users, int Candidates, int Employers, int Jobs, int Applications);
