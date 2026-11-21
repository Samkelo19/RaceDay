
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using RaceDay.API.DTOs;
using RaceDay.API.Models;
using System.Security.Claims;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly RaceDayDbContext _db;
        private readonly PasswordHasher<AppUser> _hasher = new();

        public AuthController(RaceDayDbContext db)
        {
            _db = db;
        }

        // POST: api/auth/register
        // Register a new Participant or Organiser
        [HttpPost("register")]
        public async Task<IActionResult> Register(
            RegisterDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            var role = dto.Role.Trim();

            if (role != "Organiser" && role != "Participant")
            {
                return BadRequest(new
                {
                    message = "Role must be Organiser or Participant"
                });
            }

            // Prevent duplicate email addresses
            if (await _db.Users.AnyAsync(u => u.Email == email))
            {
                return Conflict(new
                {
                    message = "Email already registered"
                });
            }

            var user = new AppUser
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                Role = role
            };

            // Store a hashed password, never plain text
            user.PasswordHash = _hasher.HashPassword(
                user, dto.Password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return StatusCode(201, new
            {
                message = "Registration successful",
                userId = user.Id,
                role = user.Role
            });
        }

        // POST: api/auth/login
        // Authenticate a registered user
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password"
                });
            }

            // Check the submitted password
            var result = _hasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                dto.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return Unauthorized(new
                {
                    message = "Invalid email or password"
                });
            }

            // Update the password hash if necessary
            if (result ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(
                    user, dto.Password);

                await _db.SaveChangesAsync();
            }

            // Create the authenticated user's claims
            var claims = new List<Claim>
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    user.Id.ToString()),

                new Claim(
                    ClaimTypes.Name,
                    user.FullName),

                new Claim(
                    ClaimTypes.Email,
                    user.Email),

                new Claim(
                    ClaimTypes.Role,
                    user.Role)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            // Create the authentication cookie
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return Ok(new
            {
                message = "Login successful",
                userId = user.Id,
                role = user.Role
            });
        }

        // GET: api/auth/me
        // Return the logged-in user's profile information
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetMyProfile()
        {
            // Retrieve the user's ID from their login cookie
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out var userId))
            {
                return Unauthorized(new
                {
                    message = "Please log in to view your profile."
                });
            }

            // Find the user in the database
            var user = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.Role
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(new
                {
                    message = "User profile not found."
                });
            }

            // PasswordHash is deliberately excluded
            return Ok(user);
        }


        // PUT: api/auth/me
        // Allow Participants to update their own profiles.
        [HttpPut("me")]
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> UpdateMyProfile(
            UpdateProfileDto dto)
        {
            // Identify the logged-in Participant.
            var userIdValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdValue, out int userId))
                return Unauthorized();

            // Find their account.
            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return NotFound("User profile not found.");

            // Validate the submitted information.
            if (string.IsNullOrWhiteSpace(dto.FullName) ||
                string.IsNullOrWhiteSpace(dto.Email))
            {
                return BadRequest(
                    "Full name and email are required.");
            }

            var fullName = dto.FullName.Trim();
            var email = dto.Email.Trim().ToLowerInvariant();

            if (fullName.Length > 100 ||
                email.Length > 254 ||
                !new System.ComponentModel.DataAnnotations
                    .EmailAddressAttribute().IsValid(email))
            {
                return BadRequest(
                    "Enter a valid name and email address.");
            }

            // Prevent using another account's email.
            bool emailExists = await _db.Users.AnyAsync(
                u => u.Email == email && u.Id != userId);

            if (emailExists)
                return Conflict("Email already registered.");

            // Update the Participant's information.
            user.FullName = fullName;
            user.Email = email;

            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Profile updated successfully.",
                user.Id,
                user.FullName,
                user.Email,
                user.Role
            });
        }


        // POST: api/auth/logout
        // Sign out the logged-in user
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return Ok(new
            {
                message = "Logged out successfully"
            });
        }
    }
}

// Information submitted when editing a profile.
public class UpdateProfileDto
{
    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";
}

