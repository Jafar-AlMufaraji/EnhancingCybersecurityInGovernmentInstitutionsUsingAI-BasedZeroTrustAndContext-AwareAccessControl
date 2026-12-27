using System.Threading;
using System.Threading.Tasks;
using AI_ZT_G.UI.ViewModels;
using AIZTG.Core.Models;
using AIZTG.Data;
using AIZTG.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.Infrastructure;

public sealed class PostAuthRouter : IPostAuthRouter
{
    private readonly IServiceScopeFactory _scopes;
    private readonly INavigationService _nav;

    public PostAuthRouter(IServiceScopeFactory scopes, INavigationService nav)
    {
        _scopes = scopes;
        _nav = nav;
    }

    public async Task NavigateHomeAsync(
        SessionToken session,
        string username,
        PolicyDecision decision,
        CancellationToken ct = default)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var db  = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var emp = await db.Employees.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == session.EmployeeId, ct);

        var isAdmin = emp?.Role is EmployeeRole.Admin or EmployeeRole.SecurityOfficer;
        if (isAdmin)
        {
            var shell = App.Services.GetRequiredService<AdminShellViewModel>();
            shell.Initialize(session, username, emp!.Role);
            _nav.NavigateTo(shell);
            return;
        }

        var home = App.Services.GetRequiredService<EmployeeHomeViewModel>();
        home.Initialize(session, username, decision);
        _nav.NavigateTo(home);
    }
}
