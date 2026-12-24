using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zapateria.DAL;

namespace Zapateria.Areas.Admin.Controllers
{
    // Bütün admin controller-ləri yalnız "Admin" roluna açıqdır
    [Area("Admin")]
    [Authorize(Roles = DbSeeder.AdminRole)]
    [AdminAudit]
    [AdminDbError]
    public abstract class AdminBaseController : Controller
    {
        protected void Success(string message) => TempData["Success"] = message;
        protected void Error(string message) => TempData["Error"] = message;
    }
}
