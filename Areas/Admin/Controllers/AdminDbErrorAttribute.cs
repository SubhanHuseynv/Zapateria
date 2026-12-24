using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;

namespace Zapateria.Areas.Admin.Controllers
{
    // İki admin eyni anda eyni şeyi dəyişəndə və ya silinmiş məlumat yadda saxlananda
    // xəta səhifəsi əvəzinə siyahıya qayıdıb aydın mesaj göstərilir.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class AdminDbErrorAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is not DbUpdateException ex) return;
            var services = context.HttpContext.RequestServices;
            services.GetRequiredService<ILoggerFactory>().CreateLogger("Zapateria.Admin").LogWarning(ex, "Məlumat yadda saxlanılmadı");
            services.GetRequiredService<ITempDataDictionaryFactory>().GetTempData(context.HttpContext)["Error"] =
                "Yadda saxlanılmadı: məlumat başqa yerdə dəyişdirilib və ya silinib. Yenidən yoxlayıb təkrar edin.";
            context.Result = new RedirectToActionResult("Index", null, null);
            context.ExceptionHandled = true;
        }
    }
}
