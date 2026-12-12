using EmployeeMvc.ViewModels;

namespace EmployeeMvc.Interfaces;

public interface IEmployeeApiService
{
    Task<IReadOnlyList<EmployeeViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<EmployeeViewModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeViewModel>> SearchAsync(string term, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmployeeViewModel>> FilterByAgeAsync(int minAge, int maxAge, CancellationToken cancellationToken = default);

    Task<EmployeeApiOperationResult> CreateAsync(EmployeeFormViewModel employee, CancellationToken cancellationToken = default);

    Task<EmployeeApiOperationResult> UpdateAsync(int id, EmployeeFormViewModel employee, CancellationToken cancellationToken = default);

    Task<EmployeeApiOperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed record EmployeeApiOperationResult(bool Succeeded, bool NotFound, string? ErrorMessage);
