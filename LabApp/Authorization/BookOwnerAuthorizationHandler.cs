using LabApp.Models;
using Microsoft.AspNetCore.Authorization;

namespace LabApp.Authorization;

public class BookOwnerRequirement : IAuthorizationRequirement { }

public class BookOwnerAuthorizationHandler
    : AuthorizationHandler<BookOwnerRequirement, Book>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        BookOwnerRequirement requirement,
        Book resource)
    {
        // Admin może edytować wszystkie książki; zwykły użytkownik tylko te z własnym CreatedBy
        var userName = context.User.Identity?.Name;
        if (context.User.IsInRole("Admin") ||
            (!string.IsNullOrEmpty(userName) &&
             string.Equals(resource.CreatedBy, userName, StringComparison.OrdinalIgnoreCase)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}