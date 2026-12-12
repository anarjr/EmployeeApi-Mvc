using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using EmployeeMvc.Interfaces;
using EmployeeMvc.ViewModels;

namespace EmployeeMvc.Services;

public class EmployeeApiService : IEmployeeApiService
{
    private const string AccessTokenClaim = "access_token";
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public EmployeeApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<IReadOnlyList<EmployeeViewModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        GetListAsync("api/employees", cancellationToken);

    public async Task<EmployeeViewModel?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, $"api/employees/{id}");
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        EnsureAuthorizedResponse(response);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<EmployeeViewModel>(cancellationToken: cancellationToken);
    }

    public Task<IReadOnlyList<EmployeeViewModel>> SearchAsync(string term, CancellationToken cancellationToken = default) =>
        GetListAsync($"api/employees/search?term={Uri.EscapeDataString(term)}", cancellationToken);

    public Task<IReadOnlyList<EmployeeViewModel>> FilterByAgeAsync(int minAge, int maxAge, CancellationToken cancellationToken = default) =>
        GetListAsync($"api/employees/filter?minAge={minAge}&maxAge={maxAge}", cancellationToken);

    public Task<EmployeeApiOperationResult> CreateAsync(EmployeeFormViewModel employee, CancellationToken cancellationToken = default) =>
        SendOperationAsync(HttpMethod.Post, "api/employees/", employee, cancellationToken);

    public Task<EmployeeApiOperationResult> UpdateAsync(int id, EmployeeFormViewModel employee, CancellationToken cancellationToken = default) =>
        SendOperationAsync(HttpMethod.Put, $"api/employees/{id}", employee, cancellationToken);

    public Task<EmployeeApiOperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default) =>
        SendOperationAsync(HttpMethod.Delete, $"api/employees/{id}", null, cancellationToken);

    private async Task<EmployeeApiOperationResult> SendOperationAsync(
        HttpMethod method,
        string requestUri,
        EmployeeFormViewModel? employee,
        CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, requestUri);
        if (employee is not null)
        {
            request.Content = JsonContent.Create(new
            {
                employee.FullName,
                employee.Age,
                employee.Email
            });
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        EnsureAuthorizedResponse(response);

        if (response.IsSuccessStatusCode)
        {
            return new EmployeeApiOperationResult(true, false, null);
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return new EmployeeApiOperationResult(false, true, "The employee could not be found. It may have already been removed.");
        }

        return new EmployeeApiOperationResult(false, false, await ReadErrorMessageAsync(response, cancellationToken));
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(content))
        {
            using var document = System.Text.Json.JsonDocument.Parse(content);
            var root = document.RootElement;
            if (root.TryGetProperty("title", out var title) && title.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                return title.GetString()!;
            }

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                var messages = errors.EnumerateArray()
                    .Select(error => error.TryGetProperty("description", out var description)
                        ? description.GetString()
                        : null)
                    .Where(message => !string.IsNullOrWhiteSpace(message));
                var joined = string.Join(" ", messages);
                if (!string.IsNullOrWhiteSpace(joined))
                {
                    return joined;
                }
            }
        }

        return $"The Employee API could not complete the request (HTTP {(int)response.StatusCode}).";
    }

    private async Task<IReadOnlyList<EmployeeViewModel>> GetListAsync(string requestUri, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(HttpMethod.Get, requestUri);
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        EnsureAuthorizedResponse(response);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<EmployeeViewModel>>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The Employee API returned an empty response body instead of an employee list.");
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string requestUri)
    {
        var token = _httpContextAccessor.HttpContext?.User.FindFirstValue(AccessTokenClaim);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("The authenticated user has no API access token.");
        }

        var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    private static void EnsureAuthorizedResponse(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new EmployeeApiUnauthorizedException();
        }

        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new EmployeeApiForbiddenException();
        }
    }
}

public sealed class EmployeeApiUnauthorizedException : Exception;

public sealed class EmployeeApiForbiddenException : Exception;
