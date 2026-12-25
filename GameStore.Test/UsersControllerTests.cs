using System.Security.Claims;
using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class UsersControllerTests
{
    private readonly Mock<IUserEngine> _userEngine = new();

    [Fact]
    public async Task Login_ValidRequest_ReturnsOkWithResponse()
    {
        var request = new LoginRequestDto
        {
            Model = new LoginModelDto
            {
                Login = "user@test.com",
                Password = "Password123!",
            },
        };

        var response = new LoginResponseDto
        {
            Token = "jwt-token",
        };

        _userEngine.Setup(e => e.LoginAsync(request)).ReturnsAsync(response);

        var controller = CreateController();

        var result = await controller.Login(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var value = Assert.IsType<LoginResponseDto>(ok.Value);
        Assert.Equal("jwt-token", value.Token);
    }

    [Fact]
    public async Task CheckAccess_ValidUserClaim_ReturnsOkWithResponse()
    {
        var userId = Guid.NewGuid();
        var request = new AccessRequestDto
        {
            TargetPage = "Users",
        };

        var response = new AccessResponseDto
        {
            HasAccess = true,
        };

        _userEngine
            .Setup(e => e.CheckAccessAsync(userId, request))
            .ReturnsAsync(response);

        var controller = CreateController(userId: userId);

        var result = await controller.CheckAccess(request);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var value = Assert.IsType<AccessResponseDto>(ok.Value);
        Assert.True(value.HasAccess);
    }

    [Fact]
    public async Task CheckAccess_MissingUserClaim_ReturnsUnauthorized()
    {
        var request = new AccessRequestDto
        {
            TargetPage = "Users",
        };

        var controller = CreateController();

        var result = await controller.CheckAccess(request);

        Assert.IsType<UnauthorizedResult>(result.Result);
    }

    [Fact]
    public async Task CheckAccess_InvalidUserClaim_ReturnsUnauthorized()
    {
        var request = new AccessRequestDto
        {
            TargetPage = "Users",
        };

        var controller = CreateController(rawUserId: "not-a-guid");

        var result = await controller.CheckAccess(request);

        Assert.IsType<UnauthorizedResult>(result.Result);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithUsers()
    {
        var users = new List<UserDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Email = "user@test.com",
                FirstName = "Test",
                LastName = "User",
            },
        };

        _userEngine.Setup(e => e.GetUsersAsync()).ReturnsAsync(users);

        var controller = CreateController();

        var result = await controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var value = Assert.IsAssignableFrom<List<UserDto>>(ok.Value);
        Assert.Single(value);
    }

    [Fact]
    public async Task GetById_UserExists_ReturnsOk()
    {
        var id = Guid.NewGuid();
        var user = new UserDto
        {
            Id = id,
            Email = "user@test.com",
            FirstName = "Test",
            LastName = "User",
        };

        _userEngine.Setup(e => e.GetUserByIdAsync(id)).ReturnsAsync(user);

        var controller = CreateController();

        var result = await controller.GetById(id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var value = Assert.IsType<UserDto>(ok.Value);
        Assert.Equal(id, value.Id);
    }

    [Fact]
    public async Task GetById_UserMissing_ReturnsNotFound()
    {
        _userEngine.Setup(e => e.GetUserByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((UserDto?)null);

        var controller = CreateController();

        var result = await controller.GetById(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Delete_ValidId_ReturnsNoContent()
    {
        var id = Guid.NewGuid();

        _userEngine.Setup(e => e.DeleteUserAsync(id)).Returns(Task.CompletedTask);

        var controller = CreateController();

        var result = await controller.Delete(id);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task GetRoles_ReturnsOkWithRoles()
    {
        var id = Guid.NewGuid();
        var roles = new List<RoleDto>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Admin",
            },
        };

        _userEngine.Setup(e => e.GetUserRolesAsync(id)).ReturnsAsync(roles);

        var controller = CreateController();

        var result = await controller.GetRoles(id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var value = Assert.IsAssignableFrom<List<RoleDto>>(ok.Value);
        Assert.Single(value);
    }

    private UsersController CreateController(Guid? userId = null, string? rawUserId = null)
    {
        var claims = new List<Claim>();

        if (userId.HasValue)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
        }

        if (rawUserId is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, rawUserId));
        }

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var principal = new ClaimsPrincipal(identity);

        return new UsersController(_userEngine.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = principal,
                },
            },
        };
    }
}