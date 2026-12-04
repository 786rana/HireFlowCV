using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace HireFlow.Api.Controllers;

public static class ControllerBaseExtensions
{
    public static Guid UserId(this ControllerBase controller) =>
        Guid.Parse(controller.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
