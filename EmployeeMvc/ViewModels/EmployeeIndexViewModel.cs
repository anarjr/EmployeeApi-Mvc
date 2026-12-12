namespace EmployeeMvc.ViewModels;

public class EmployeeIndexViewModel
{
    public string? Term { get; set; }

    public int? MinAge { get; set; }

    public int? MaxAge { get; set; }

    public IReadOnlyList<EmployeeViewModel> Employees { get; set; } = Array.Empty<EmployeeViewModel>();
}
