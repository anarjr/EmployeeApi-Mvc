using EmployeeMvc.Interfaces;
using EmployeeMvc.Services;
using EmployeeMvc.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeMvc.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly IEmployeeApiService _employeeApiService;

    public DashboardController(IEmployeeApiService employeeApiService)
    {
        _employeeApiService = employeeApiService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var employees = await _employeeApiService.GetAllAsync(cancellationToken);
            return View(new AdminDashboardViewModel
            {
                TotalEmployees = employees.Count,
                AverageAge = employees.Count == 0 ? 0 : employees.Average(employee => employee.Age)
            });
        }
        catch (EmployeeApiUnauthorizedException)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account", new { area = "" });
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAction("AccessDenied", "Home", new { area = "" });
        }
    }
}
