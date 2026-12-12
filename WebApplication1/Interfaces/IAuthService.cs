using EmployeeApi.DTOs;
using Microsoft.AspNetCore.Identity;

namespace EmployeeApi.Interfaces;

public interface IAuthService
{
    Task<IdentityResult> RegisterAsync(RegisterDto registerDto);

    Task<string?> LoginAsync(LoginDto loginDto);
}
