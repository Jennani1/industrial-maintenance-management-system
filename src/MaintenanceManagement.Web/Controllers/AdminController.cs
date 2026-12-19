using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceManagement.Web.Models;

namespace MaintenanceManagement.Web.Controllers;

[Authorize(Roles = AppRoles.Administrator)]
public class AdminController : Controller
{
    public IActionResult Index()
    {
        return Content("Administrator access granted.");
    }
}