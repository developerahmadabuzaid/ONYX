using Microsoft.AspNetCore.Mvc.Filters;

namespace Onyx.Web.Security;

/// <summary>
/// Allows <c>style</c> attributes and inline <c>&lt;style&gt;</c> blocks on this page. Style cannot read or send data, so this
/// stays acceptable on a page whose markup is entirely authored in code — which is the only case it is used for. Script policy is
/// unchanged: the page runs a self-hosted script with the normal nonce.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowsInlineStylesAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.HttpContext.Items[SecurityHeadersMiddleware.InlineStylesItemKey] = true;
    }
}
