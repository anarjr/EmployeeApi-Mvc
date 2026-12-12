namespace EmployeeApi.DTOs;

public class GetEmployeeDto
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public int Age { get; set; }

    public string Email { get; set; } = string.Empty;
}
