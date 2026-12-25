using System.Net.Http.Json;
using System.Text.Json;
using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using Microsoft.Extensions.Configuration;

namespace GameStore.Engine.Engine;

public class AuthMicroserviceClient(
    HttpClient http,
    IConfiguration config)
    : IAuthMicroserviceClient
{
    private readonly HttpClient _http = http;
    private readonly string _authEndpoint = config["AuthService:AuthEndpoint"]!;
    private readonly string _usersEndpoint = config["AuthService:UsersEndpoint"]!;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<AuthServiceLoginResponseDto> LoginAsync(AuthServiceLoginRequestDto request)
    {
        var response = await _http.PostAsJsonAsync(_authEndpoint, request);
        var raw = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new ValidationDomainException(raw);
        }

        var result = JsonSerializer.Deserialize<AuthServiceLoginResponseDto>(raw, JsonOptions);

        return result is null || string.IsNullOrWhiteSpace(result.Email)
            ? throw new ValidationDomainException($"AuthService login response is invalid. Raw response: {raw}")
            : result;
    }

    public async Task<List<AuthServiceUserDto>> GetUsersAsync()
    {
        var response = await _http.GetAsync(_usersEndpoint);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new ValidationDomainException(error);
        }

        var json = await response.Content.ReadAsStringAsync();

        return JsonSerializer.Deserialize<List<AuthServiceUserDto>>(json, JsonOptions) ?? [];
    }

    public async Task<AuthServiceUserDto?> GetUserByIdAsync(Guid id)
    {
        var response = await _http.GetAsync($"{_usersEndpoint}/{id}");

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new ValidationDomainException(error);
        }

        return await response.Content.ReadFromJsonAsync<AuthServiceUserDto>();
    }

    public async Task CreateUserAsync(CreateUserDto request)
    {
        var response = await _http.PostAsJsonAsync(_usersEndpoint, request);
        var raw = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new ValidationDomainException(
                $"Auth create failed. Status: {(int)response.StatusCode} {response.StatusCode}. " +
                $"Request: Email={request.Email}, FirstName={request.FirstName}, LastName={request.LastName}, " +
                $"PasswordLength={request.Password?.Length ?? 0}, ConfirmPasswordLength={request.ConfirmPassword?.Length ?? 0}. " +
                $"Response: {raw}");
        }
    }

    public async Task UpdateUserAsync(UpdateUserRequestDto request)
    {
        var response = await _http.PutAsJsonAsync(_usersEndpoint, request);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new ValidationDomainException(error);
        }
    }

    public async Task DeleteUserAsync(Guid id)
    {
        var response = await _http.DeleteAsync($"{_usersEndpoint}/{id}");

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new ValidationDomainException(error);
        }
    }
}