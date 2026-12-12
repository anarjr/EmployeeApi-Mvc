using Microsoft.AspNetCore.Mvc;

namespace EmployeeMvc.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Error() => View();

    public IActionResult AccessDenied() => View();
}
