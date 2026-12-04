using Microsoft.AspNetCore.Mvc.Filters;

namespace Onyx.Web.Security;

/// <summary>
/// Lets this page embed frames from a small, fixed set of origins (<see cref="SecurityHeadersMiddleware.FrameOriginsItemKey"/>).
/// Only pages with no untrusted input in their markup should use it: the portfolio page embeds Google Drive video previews, and
/// every other page keeps the self-only policy.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowsFramesAttribute(params string[] origins) : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.HttpContext.Items[SecurityHeadersMiddleware.FrameOriginsItemKey] = origins;
    }
}
