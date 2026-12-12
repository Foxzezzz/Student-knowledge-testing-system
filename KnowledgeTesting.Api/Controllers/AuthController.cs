using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Models;
using KnowledgeTesting.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace KnowledgeTesting.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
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
        var error = InputValidation.ValidateLogin(request);
        if (error is not null)
            return BadRequest(new ProblemDetails { Title = error, Status = 400 });

        var login = InputValidation.NormalizeLogin(request.Login);
        var user = await db.Users.FirstOrDefaultAsync(item => item.Login == login);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
        {
            logger.LogWarning("Login failed");
            return Unauthorized(new ProblemDetails { Title = "Неверный логин или пароль", Status = 401 });
        }

        logger.LogInformation("Login succeeded: userId={UserId}, role={Role}", user.Id, user.Role);
        return Ok(BuildResponse(user));
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var error = InputValidation.ValidateRegistration(request);
        if (error is not null)
            return BadRequest(new ProblemDetails { Title = error, Status = 400 });

        var login = InputValidation.NormalizeLogin(request.Login);
        if (await db.Users.AnyAsync(item => item.Login == login))
            return LoginTaken();

        var user = new UserEntity
        {
            Login = login,
            FullName = request.FullName.Trim(),
            PasswordHash = hasher.Hash(request.Password),
            Role = Roles.Student
        };
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Параллельная регистрация с тем же логином успела раньше: уникальный индекс не даёт создать дубль.
            db.Entry(user).State = EntityState.Detached;
            return LoginTaken();
        }

        logger.LogInformation("User registered: userId={UserId}", user.Id);
        return Ok(BuildResponse(user));
    }

    private ConflictObjectResult LoginTaken() =>
        Conflict(new ProblemDetails { Title = "Логин уже занят", Status = 409 });

    private AuthResponse BuildResponse(UserEntity user)
    {
        var (token, expires) = tokens.Create(user);
        return new AuthResponse(token, user.Id, user.Login, user.FullName, user.Role, expires);
    }
}
