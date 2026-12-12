using EmployeeMvc.ViewModels;

namespace EmployeeMvc.Interfaces;

public interface IAuthApiService
{
    Task<AuthApiResult> RegisterAsync(RegisterViewModel model);

    Task<AuthApiResult> LoginAsync(LoginViewModel model);
}

public sealed record AuthApiResult(
    bool Succeeded,
    string? Token,
    DateTimeOffset? ExpiresAt,
    IReadOnlyList<string> Errors);
