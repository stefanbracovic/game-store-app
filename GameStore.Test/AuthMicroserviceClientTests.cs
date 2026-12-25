using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;
using GameStore.Engine.Engine;
using GameStore.Engine.Exceptions;
using Microsoft.Extensions.Configuration;
using Moq;
using Moq.Protected;
using Xunit;

namespace GameStore.Test;

public sealed class AuthMicroserviceClientTests
{
    [Fact]
    public async Task LoginAsyncReturnsDeserializedResultWhenResponseIsSuccessful()
    {
        var payload = JsonSerializer.Serialize(new
        {
            Email = "user@test.com",
            FirstName = "Test",
            LastName = "User",
        });

        var client = CreateClient(HttpMethod.Post, "auth/login", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = CreateJsonContent(payload),
        });

        var request = new AuthServiceLoginRequestDto
        {
            Email = "user@test.com",
            Password = "Password123!",
        };

        var result = await client.LoginAsync(request);

        Assert.Equal("user@test.com", result.Email);
    }

    [Fact]
    public async Task LoginAsyncThrowsValidationDomainExceptionWhenResponseIsNotSuccessful()
    {
        var client = CreateClient(HttpMethod.Post, "auth/login", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.BadRequest,
            Content = new StringContent("bad credentials"),
        });

        var request = new AuthServiceLoginRequestDto
        {
            Email = "user@test.com",
            Password = "wrong",
        };

        var ex = await Assert.ThrowsAsync<ValidationDomainException>(() => client.LoginAsync(request));

        Assert.Contains("bad credentials", ex.Message);
    }

    [Fact]
    public async Task LoginAsyncThrowsValidationDomainExceptionWhenEmailIsMissing()
    {
        var payload = JsonSerializer.Serialize(new
        {
            Email = " ",
            FirstName = "Test",
            LastName = "User",
        });

        var client = CreateClient(HttpMethod.Post, "auth/login", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = CreateJsonContent(payload),
        });

        var request = new AuthServiceLoginRequestDto
        {
            Email = "user@test.com",
            Password = "Password123!",
        };

        var ex = await Assert.ThrowsAsync<ValidationDomainException>(() => client.LoginAsync(request));

        Assert.Contains("AuthService login response is invalid", ex.Message);
    }

    [Fact]
    public async Task GetUsersAsyncReturnsUsersWhenResponseIsSuccessful()
    {
        var payload = JsonSerializer.Serialize(new[]
        {
            new
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Email = "first@test.com",
                FirstName = "First",
                LastName = "User",
            },
            new
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Email = "second@test.com",
                FirstName = "Second",
                LastName = "User",
            },
        });

        var client = CreateClient(HttpMethod.Get, "users", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = CreateJsonContent(payload),
        });

        var result = await client.GetUsersAsync();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetUsersAsyncReturnsEmptyListWhenJsonIsNull()
    {
        var client = CreateClient(HttpMethod.Get, "users", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = CreateJsonContent("null"),
        });

        var result = await client.GetUsersAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetUsersAsyncThrowsValidationDomainExceptionWhenResponseIsNotSuccessful()
    {
        var client = CreateClient(HttpMethod.Get, "users", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.BadRequest,
            Content = new StringContent("users error"),
        });

        var ex = await Assert.ThrowsAsync<ValidationDomainException>(client.GetUsersAsync);

        Assert.Contains("users error", ex.Message);
    }

    [Fact]
    public async Task GetUserByIdAsyncReturnsUserWhenResponseIsSuccessful()
    {
        var userId = Guid.NewGuid();

        var payload = JsonSerializer.Serialize(new
        {
            Id = userId,
            Email = "user@test.com",
            FirstName = "Test",
            LastName = "User",
        });

        var client = CreateClient(HttpMethod.Get, $"users/{userId}", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = CreateJsonContent(payload),
        });

        var result = await client.GetUserByIdAsync(userId);

        Assert.NotNull(result);
        Assert.Equal("user@test.com", result!.Email);
    }

    [Fact]
    public async Task GetUserByIdAsyncReturnsNullWhenNotFound()
    {
        var userId = Guid.NewGuid();

        var client = CreateClient(HttpMethod.Get, $"users/{userId}", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.NotFound,
            Content = new StringContent(string.Empty),
        });

        var result = await client.GetUserByIdAsync(userId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetUserByIdAsyncThrowsValidationDomainExceptionWhenResponseIsNotSuccessful()
    {
        var userId = Guid.NewGuid();

        var client = CreateClient(HttpMethod.Get, $"users/{userId}", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.InternalServerError,
            Content = new StringContent("server error"),
        });

        var ex = await Assert.ThrowsAsync<ValidationDomainException>(() => client.GetUserByIdAsync(userId));

        Assert.Contains("server error", ex.Message);
    }

    [Fact]
    public async Task CreateUserAsyncSendsRequestWhenResponseIsSuccessful()
    {
        var handler = new Mock<HttpMessageHandler>(MockBehavior.Strict);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.ToString().EndsWith("users")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Created,
                Content = new StringContent(string.Empty),
            });

        var httpClient = new HttpClient(handler.Object)
        {
            BaseAddress = new Uri("https://auth.test/"),
        };

        var configuration = CreateConfiguration();
        var client = new AuthMicroserviceClient(httpClient, configuration);

        var request = new CreateUserDto
        {
            Email = "new@test.com",
            FirstName = "New",
            LastName = "User",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
        };

        await client.CreateUserAsync(request);

        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Post &&
                req.RequestUri != null &&
                req.RequestUri.ToString().EndsWith("users")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task CreateUserAsyncThrowsValidationDomainExceptionWhenResponseIsNotSuccessful()
    {
        var client = CreateClient(HttpMethod.Post, "users", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.BadRequest,
            Content = new StringContent("create failed"),
        });

        var request = new CreateUserDto
        {
            Email = "new@test.com",
            FirstName = "New",
            LastName = "User",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
        };

        var ex = await Assert.ThrowsAsync<ValidationDomainException>(() => client.CreateUserAsync(request));

        Assert.Contains("Auth create failed.", ex.Message);
        Assert.Contains("create failed", ex.Message);
    }

    [Fact]
    public async Task DeleteUserAsyncSendsRequestWhenResponseIsSuccessful()
    {
        var userId = Guid.NewGuid();
        var handler = new Mock<HttpMessageHandler>(MockBehavior.Strict);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Delete &&
                    req.RequestUri != null &&
                    req.RequestUri.ToString().EndsWith($"users/{userId}")),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.NoContent,
                Content = new StringContent(string.Empty),
            });

        var httpClient = new HttpClient(handler.Object)
        {
            BaseAddress = new Uri("https://auth.test/"),
        };

        var configuration = CreateConfiguration();
        var client = new AuthMicroserviceClient(httpClient, configuration);

        await client.DeleteUserAsync(userId);

        handler.Protected().Verify(
            "SendAsync",
            Times.Once(),
            ItExpr.Is<HttpRequestMessage>(req =>
                req.Method == HttpMethod.Delete &&
                req.RequestUri != null &&
                req.RequestUri.ToString().EndsWith($"users/{userId}")),
            ItExpr.IsAny<CancellationToken>());
    }

    [Fact]
    public async Task DeleteUserAsyncThrowsValidationDomainExceptionWhenResponseIsNotSuccessful()
    {
        var userId = Guid.NewGuid();

        var client = CreateClient(HttpMethod.Delete, $"users/{userId}", new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.BadRequest,
            Content = new StringContent("delete failed"),
        });

        var ex = await Assert.ThrowsAsync<ValidationDomainException>(() => client.DeleteUserAsync(userId));

        Assert.Contains("delete failed", ex.Message);
    }

    private static AuthMicroserviceClient CreateClient(
        HttpMethod method,
        string path,
        HttpResponseMessage response)
    {
        var handler = new Mock<HttpMessageHandler>(MockBehavior.Strict);

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == method &&
                    req.RequestUri != null &&
                    req.RequestUri.ToString().EndsWith(path)),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(response);

        var httpClient = new HttpClient(handler.Object)
        {
            BaseAddress = new Uri("https://auth.test/"),
        };

        return new AuthMicroserviceClient(httpClient, CreateConfiguration());
    }

    private static IConfiguration CreateConfiguration()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AuthService:AuthEndpoint"] = "auth/login",
                ["AuthService:UsersEndpoint"] = "users",
            })
            .Build();
    }

    private static StringContent CreateJsonContent(string json)
    {
        return new StringContent(json, Encoding.UTF8, "application/json");
    }
}