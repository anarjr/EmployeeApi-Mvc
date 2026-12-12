using EmployeeApi.DTOs;

namespace EmployeeApi.Interfaces;

public interface IEmployeeService
{
    Task<GetEmployeeDto> CreateAsync(CreateEmployeeDto employeeDto);

    Task<GetEmployeeDto?> UpdateAsync(int id, UpdateEmployeeDto employeeDto);

    Task<bool> DeleteAsync(int id);

    Task<List<GetEmployeeDto>> GetAllAsync();

    Task<GetEmployeeDto?> GetByIdAsync(int id);

    Task<IReadOnlyList<GetEmployeeDto>> SearchAsync(string term);

    Task<IReadOnlyList<GetEmployeeDto>> FilterByAgeAsync(int minAge, int maxAge);
}
