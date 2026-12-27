using System.Threading;
using System.Threading.Tasks;
using AIZTG.Core.Models;

namespace AI_ZT_G.UI.Infrastructure;

public interface IPostAuthRouter
{
    Task NavigateHomeAsync(
        SessionToken session,
        string username,
        PolicyDecision decision,
        CancellationToken ct = default);
}
