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
public class EmployeesController : Controller
{
    private readonly IEmployeeApiService _employeeApiService;

    public EmployeesController(IEmployeeApiService employeeApiService)
    {
        _employeeApiService = employeeApiService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        try
        {
            var employees = await _employeeApiService.GetAllAsync(cancellationToken);
            return View(new EmployeeIndexViewModel { Employees = employees.OrderBy(employee => employee.Id).ToList() });
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await HandleUnauthorizedAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAccessDenied();
        }
    }

    [HttpGet]
    public IActionResult Create() => View(new EmployeeFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _employeeApiService.CreateAsync(model, cancellationToken);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Employee created successfully.";
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "The employee could not be created.";
            return View(model);
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await HandleUnauthorizedAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAccessDenied();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        try
        {
            var employee = await _employeeApiService.GetByIdAsync(id, cancellationToken);
            if (employee is null)
            {
                return NotFound();
            }

            return View(new EmployeeFormViewModel
            {
                FullName = employee.FullName,
                Age = employee.Age,
                Email = employee.Email
            });
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await HandleUnauthorizedAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAccessDenied();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _employeeApiService.UpdateAsync(id, model, cancellationToken);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Employee updated successfully.";
                return RedirectToAction(nameof(Index));
            }

            if (result.NotFound)
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            TempData["ErrorMessage"] = result.ErrorMessage ?? "The employee could not be updated.";
            return View(model);
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await HandleUnauthorizedAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAccessDenied();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _employeeApiService.DeleteAsync(id, cancellationToken);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
                ? "Employee deleted successfully."
                : result.ErrorMessage ?? "The employee could not be deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (EmployeeApiUnauthorizedException)
        {
            return await HandleUnauthorizedAsync();
        }
        catch (EmployeeApiForbiddenException)
        {
            return RedirectToAccessDenied();
        }
    }

    private async Task<IActionResult> HandleUnauthorizedAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account", new { area = "" });
    }

    private IActionResult RedirectToAccessDenied() =>
        RedirectToAction("AccessDenied", "Home", new { area = "" });
}
