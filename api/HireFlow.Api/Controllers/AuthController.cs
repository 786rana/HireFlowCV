using HireFlow.Api.Data;
using HireFlow.Api.Domain;
using HireFlow.Api.Dtos;
using HireFlow.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HireFlow.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(
    UserManager<AppUser> users, AppDbContext db, TokenService tokens, TimeProvider clock, ILogger<AuthController> logger)
    : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        if (request.Role is not (Roles.Candidate or Roles.Employer))
            return BadRequest("Role must be Candidate or Employer.");
        if (request.Role == Roles.Employer && string.IsNullOrWhiteSpace(request.CompanyName))
            return BadRequest("Company name is required for employers.");

        var now = clock.GetUtcNow().UtcDateTime;
        var user = new AppUser { UserName = request.Email, Email = request.Email, FullName = request.FullName, CreatedAt = now };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(created.Errors.Select(e => e.Description));

        await users.AddToRoleAsync(user, request.Role);
        if (request.Role == Roles.Candidate)
            db.CandidateProfiles.Add(new CandidateProfile { UserId = user.Id });
        else
            db.Companies.Add(new Company { OwnerUserId = user.Id, Name = request.CompanyName!, CreatedAt = now });
        await db.SaveChangesAsync();

        return new AuthResponse(tokens.Create(user, request.Role), request.Role, user.FullName, user.Id);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || user.IsBlocked || !await users.CheckPasswordAsync(user, request.Password))
            return Unauthorized("Invalid email or password.");

        var role = (await users.GetRolesAsync(user)).Single();
        return new AuthResponse(tokens.Create(user, role), role, user.FullName, user.Id);
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is not null)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            // No email sender yet: the token is logged so it can be used in development.
            logger.LogInformation("Password reset token for {Email}: {Token}", request.Email, token);
        }
        return Accepted();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null) return BadRequest("Invalid request.");
        var result = await users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        return result.Succeeded ? NoContent() : BadRequest(result.Errors.Select(e => e.Description));
    }
}
