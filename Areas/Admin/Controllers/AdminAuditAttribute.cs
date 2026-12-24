using Microsoft.AspNetCore.Mvc.Filters;
using Zapateria.Utilities.Helpers;

namespace Zapateria.Areas.Admin.Controllers
{
    // Admin paneldəki hər dəyişikliyi (POST) log-a yazır: kim, nə vaxt, haradan, hansı əməliyyat.
    // Formadakı mətnlər və müştəri məlumatı log-a düşmür.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AdminAuditAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuted(ActionExecutedContext context)
        {
            var http = context.HttpContext;
            if (HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method)) return;

            string? raw = context.RouteData.Values["id"]?.ToString();
            if (raw is null && http.Request.HasFormContentType) raw = http.Request.Form["id"].ToString();
            int.TryParse(raw, out int id);

            http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Zapateria.Audit").LogInformation(
                "AUDIT {Controller}/{Action} id={Id} istifadəçi {User}, IP {Ip}, nəticə {Result}",
                context.RouteData.Values["controller"], context.RouteData.Values["action"], id,
                http.User.Identity?.Name, ClientIp.Key(http),
                context.Exception != null ? "xəta" : context.ModelState.IsValid ? "ok" : "rədd edildi");
        }
    }
}
