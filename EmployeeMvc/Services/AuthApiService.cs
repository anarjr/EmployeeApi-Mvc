using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EmployeeMvc.Interfaces;
using EmployeeMvc.ViewModels;

namespace EmployeeMvc.Services;

public class AuthApiService : IAuthApiService
{
    private readonly HttpClient _httpClient;

    public AuthApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AuthApiResult> RegisterAsync(RegisterViewModel model)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/register", new
        {
            model.UserName,
            model.Email,
            model.Password
        });

        if (response.IsSuccessStatusCode)
        {
            return new AuthApiResult(true, null, null, Array.Empty<string>());
        }

        var errors = await ReadErrorsAsync(response);
        return new AuthApiResult(false, null, null, errors);
    }

    public async Task<AuthApiResult> LoginAsync(LoginViewModel model)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/login", new
        {
            model.UserName,
            model.Password
        });

        if (!response.IsSuccessStatusCode)
        {
            var errors = response.StatusCode == HttpStatusCode.Unauthorized
                ? new[] { "The username or password is incorrect." }
                : await ReadErrorsAsync(response);
            return new AuthApiResult(false, null, null, errors);
        }

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        if (!document.RootElement.TryGetProperty("token", out var tokenElement) ||
            tokenElement.ValueKind != JsonValueKind.String)
        {
            return new AuthApiResult(false, null, null, new[] { "The API response did not contain an authentication token." });
        }

        var token = tokenElement.GetString();
        if (string.IsNullOrWhiteSpace(token))
        {
            return new AuthApiResult(false, null, null, new[] { "The API returned an empty authentication token." });
        }

        var expiresAt = ReadTokenExpiration(token);
        if (expiresAt is null || expiresAt <= DateTimeOffset.UtcNow)
        {
            return new AuthApiResult(false, null, null, new[] { "The API returned a token without a valid expiration." });
        }

        return new AuthApiResult(true, token, expiresAt, Array.Empty<string>());
    }

    private static async Task<IReadOnlyList<string>> ReadErrorsAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(content))
        {
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("errors", out var errorsElement) &&
                errorsElement.ValueKind == JsonValueKind.Array)
            {
                var errors = errorsElement.EnumerateArray()
                    .Select(error =>
                    {
                        var code = error.TryGetProperty("code", out var codeElement)
                            ? codeElement.GetString()
                            : null;
                        var description = error.TryGetProperty("description", out var descriptionElement)
                            ? descriptionElement.GetString()
                            : null;

                        return string.IsNullOrWhiteSpace(code)
                            ? description ?? "The API rejected the request."
                            : $"{code}: {description}";
                    })
                    .ToArray();

                if (errors.Length > 0)
                {
                    return errors;
                }
            }
        }

        return new[] { $"The API request failed (HTTP {(int)response.StatusCode})." };
    }

    private static DateTimeOffset? ReadTokenExpiration(string token)
    {
        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        var payload = parts[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        using var document = JsonDocument.Parse(Convert.FromBase64String(payload));

        return document.RootElement.TryGetProperty("exp", out var expiration) &&
               expiration.TryGetInt64(out var unixTime)
            ? DateTimeOffset.FromUnixTimeSeconds(unixTime)
            : null;
    }
}
