using EmployeeMvc.Interfaces;
using EmployeeMvc.Services;
using EmployeeMvc.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeMvc.Controllers;

[Authorize]
public class EmployeeController : Controller
{
    private readonly IEmployeeApiService _employeeApiService;

    public EmployeeController(IEmployeeApiService employeeApiService)
    {
        _employeeApiService = employeeApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? term, int? minAge, int? maxAge, CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<EmployeeViewModel> employees;
            var hasSearch = !string.IsNullOrWhiteSpace(term);
            var hasAgeFilter = minAge.HasValue || maxAge.HasValue;

            if (hasSearch && hasAgeFilter)
            {
                var searchResults = await _employeeApiService.SearchAsync(term!, cancellationToken);
                var ageResults = await _employeeApiService.FilterByAgeAsync(minAge ?? 0, maxAge ?? int.MaxValue, cancellationToken);
                var ageResultIds = ageResults.Select(employee => employee.Id).ToHashSet();
                employees = searchResults.Where(employee => ageResultIds.Contains(employee.Id)).ToList();
            }
            else if (hasSearch)
            {
                employees = await _employeeApiService.SearchAsync(term!, cancellationToken);
            }
            else if (hasAgeFilter)
            {
                employees = await _employeeApiService.FilterByAgeAsync(minAge ?? 0, maxAge ?? int.MaxValue, cancellationToken);
            }
            else
            {
                employees = await _employeeApiService.GetAllAsync(cancellationToken);
            }

            var model = new EmployeeIndexViewModel
            {
                Term = term,
                MinAge = minAge,
                MaxAge = maxAge,
                Employees = employees.OrderBy(employee => employee.Id).ToList()
            };
            return View(model);
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await SignOutAndRedirectToLoginAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAction("AccessDenied", "Home");
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        try
        {
            var employee = await _employeeApiService.GetByIdAsync(id, cancellationToken);
            return employee is null ? NotFound() : View(employee);
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await SignOutAndRedirectToLoginAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAction("AccessDenied", "Home");
        }
    }

    private async Task<IActionResult> SignOutAndRedirectToLoginAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }
}
