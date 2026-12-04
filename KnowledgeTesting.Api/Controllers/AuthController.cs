using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Models;
using KnowledgeTesting.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeTesting.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext db;
    private readonly PasswordHasher hasher;
    private readonly TokenService tokens;
    private readonly ILogger<AuthController> logger;

    public AuthController(AppDbContext db, PasswordHasher hasher, TokenService tokens, ILogger<AuthController> logger)
    {
        this.db = db;
        this.hasher = hasher;
        this.tokens = tokens;
        this.logger = logger;
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var login = request.Login.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(item => item.Login == login);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
        {
            logger.LogWarning("Login failed: login={Login}", login);
            return Unauthorized(new ProblemDetails { Title = "Неверный логин или пароль", Status = 401 });
        }

        logger.LogInformation("Login succeeded: userId={UserId}, role={Role}", user.Id, user.Role);
        return Ok(BuildResponse(user));
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var login = request.Login.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(item => item.Login == login))
            return Conflict(new ProblemDetails { Title = "Логин уже занят", Status = 409 });

        var user = new UserEntity
        {
            Login = login,
            FullName = request.FullName.Trim(),
            PasswordHash = hasher.Hash(request.Password),
            Role = Roles.Student
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        logger.LogInformation("User registered: userId={UserId}", user.Id);
        return Ok(BuildResponse(user));
    }

    private AuthResponse BuildResponse(UserEntity user)
    {
        var (token, expires) = tokens.Create(user);
        return new AuthResponse(token, user.Id, user.Login, user.FullName, user.Role, expires);
    }
}
