namespace EmployeeApi.DTOs;

public class CreateEmployeeDto
{
    public string FullName { get; set; } = string.Empty;

    public int Age { get; set; }

    public string Email { get; set; } = string.Empty;
}
