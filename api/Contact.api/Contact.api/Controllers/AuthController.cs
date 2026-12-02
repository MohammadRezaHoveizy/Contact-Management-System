using Contact.api.Models.DTOs;
using Contact.api.Models.Table.UserTable;
using Contact.api.Services;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


namespace Contact.api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IDbConnection _db;
    private readonly PasswordService _passwordService;
    private readonly IConfiguration _configuration;

    public AuthController(IDbConnection db, PasswordService passwordService, IConfiguration configuration)
    {
        _db = db;
        _passwordService = passwordService;
        _configuration = configuration;
    }

    private string GenerateJwtToken(UserTable user)
    {
        Console.WriteLine("Token Key: " + _configuration["Jwt:Key"]);

        SymmetricSecurityKey key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));

        SigningCredentials credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims = new[]
        {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.UserName)
    };

        JwtSecurityToken token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(double.Parse(_configuration["Jwt:ExpiryInMinutes"])),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) ||
        string.IsNullOrWhiteSpace(dto.Password) ||
        string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("UserName, Password و FullName نمی‌توانند خالی باشند.");

        UserTable user = new UserTable { UserName = dto.UserName };
        user.FullName = dto.FullName;
        user.PasswordHash = _passwordService.HashPassword(user, dto.Password);

        string sql = "INSERT INTO dbo.[User] (UserName, PasswordHash, FullName) VALUES (@UserName, @PasswordHash, @FullName)";
        await _db.ExecuteAsync(sql, user);

        return Ok(new { message = "کاربر با موفقیت ثبت شد", userName = user.UserName });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest("UserName و Password الزامی هستند.");

        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>("SELECT * FROM dbo.[User] WHERE UserName = @UserName", new { dto.UserName });

        if (user == null)
            return Unauthorized("نام کاربری یا رمز عبور اشتباه است.");

        PasswordVerificationResult result = _passwordService.VerifyPassword(user, user.PasswordHash, dto.Password);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized("نام کاربری یا رمز عبور اشتباه است.");

        string token = GenerateJwtToken(user);

        return Ok(new { message = "ورود موفق", userName = user.UserName, token = token });
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(string userName)
    {
        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>("SELECT * FROM dbo.[User] WHERE UserName = @UserName", new { UserName = userName });

        if (user == null)
        {
            return NotFound("کاربر پیدا نشد.");
        }

        return Ok(new
        {
            userName = user.UserName,
            fullName = user.FullName,
            avatar = user.Avatar
        });
    }


    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(UpdateProfileDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("UserName و FullName نمی‌توانند خالی باشند.");

        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>(
            "SELECT * FROM dbo.[User] WHERE UserName = @UserName",
            new { dto.UserName });

        if (user == null)
            return NotFound("کاربر پیدا نشد.");

        string sql = "UPDATE dbo.[User] SET FullName = @FullName, Avatar = @Avatar WHERE UserName = @UserName";
        await _db.ExecuteAsync(sql, new { dto.FullName, dto.Avatar, dto.UserName });

        return Ok(new { message = "پروفایل با موفقیت به‌روزرسانی شد" });
    }

    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) ||
            string.IsNullOrWhiteSpace(dto.OldPassword) ||
            string.IsNullOrWhiteSpace(dto.NewPassword))
            return BadRequest("UserName, OldPassword و NewPassword نمی‌توانند خالی باشند.");

        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>(
            "SELECT * FROM dbo.[User] WHERE UserName = @UserName",
            new { dto.UserName });

        if (user == null)
            return NotFound("کاربر پیدا نشد.");

        PasswordVerificationResult result = _passwordService.VerifyPassword(
            user, user.PasswordHash, dto.OldPassword);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized("پسورد فعلی اشتباه است.");

        user.PasswordHash = _passwordService.HashPassword(user, dto.NewPassword);

        string sql = "UPDATE dbo.[User] SET PasswordHash = @PasswordHash WHERE UserName = @UserName";
        await _db.ExecuteAsync(sql, new { user.PasswordHash, user.UserName });

        return Ok(new { message = "پسورد با موفقیت تغییر کرد" });
    }

    [HttpDelete("delete")]
    public async Task<IActionResult> DeleteUser(DeleteUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest("UserName و Password نمی‌توانند خالی باشند.");

        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>(
            "SELECT * FROM dbo.[User] WHERE UserName = @UserName",
            new { dto.UserName });

        if (user == null)
            return NotFound("کاربر پیدا نشد.");

        PasswordVerificationResult result = _passwordService.VerifyPassword(
            user, user.PasswordHash, dto.Password);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized("پسورد اشتباه است.");

        string sql = "DELETE FROM dbo.[User] WHERE UserName = @UserName";
        await _db.ExecuteAsync(sql, new { dto.UserName });

        return Ok(new { message = "کاربر با موفقیت حذف شد" });
    }

    [HttpPut("change-username")]
    public async Task<IActionResult> ChangeUserName(ChangeUserNameDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName) ||
            string.IsNullOrWhiteSpace(dto.Password) ||
            string.IsNullOrWhiteSpace(dto.NewUserName))
            return BadRequest("UserName, Password و NewUserName نمی‌توانند خالی باشند.");

        // ۱. چک وجود کاربر
        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>(
            "SELECT * FROM dbo.[User] WHERE UserName = @UserName",
            new { dto.UserName });

        if (user == null)
            return NotFound("کاربر پیدا نشد.");

        // ۲. تأیید هویت با Password
        PasswordVerificationResult result = _passwordService.VerifyPassword(
            user, user.PasswordHash, dto.Password);

        if (result == PasswordVerificationResult.Failed)
            return Unauthorized("پسورد اشتباه است.");

        // ۳. چک تکراری نبودن NewUserName
        int exists = await _db.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM dbo.[User] WHERE UserName = @NewUserName",
            new { dto.NewUserName });

        if (exists > 0)
            return Conflict("این نام کاربری قبلاً استفاده شده است.");

        // ۴. UPDATE
        string sql = "UPDATE dbo.[User] SET UserName = @NewUserName WHERE UserName = @UserName";
        await _db.ExecuteAsync(sql, new { dto.NewUserName, dto.UserName });

        return Ok(new { message = "نام کاربری با موفقیت تغییر کرد", newUserName = dto.NewUserName });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetMe()
    {
        string? userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (userId == null)
            return Unauthorized();

        UserTable? user = await _db.QuerySingleOrDefaultAsync<UserTable>(
            "SELECT * FROM dbo.[User] WHERE Id = @Id",
            new { Id = int.Parse(userId) });

        if (user == null)
            return NotFound("کاربر پیدا نشد.");

        return Ok(new
        {
            id = user.Id,
            userName = user.UserName,
            fullName = user.FullName,
            avatar = user.Avatar
        });
    }
}
