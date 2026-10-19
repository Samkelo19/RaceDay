
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using System.Security.Claims;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/profile")]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly RaceDayDbContext _context;

        public ProfileController(RaceDayDbContext context)
        {
            _context = context;
        }

        // GET: api/profile
        // Shows the logged-in user's information.
        [HttpGet]
        public async Task<IActionResult> GetProfile()
        {
            var idValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(idValue, out int userId))
                return Unauthorized();

            var user = await _context.Users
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
                return NotFound("User not found.");

            return Ok(user);
        }

        // PUT: api/profile
        // Updates the logged-in user's information.
        [HttpPut]
        public async Task<IActionResult> UpdateProfile(
            [FromBody] UpdateProfileDto request)
        {
            var idValue = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(idValue, out int userId))
                return Unauthorized();

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return NotFound("User not found.");

            if (string.IsNullOrWhiteSpace(request.FullName)
                || string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(
                    "Full name and email are required.");
            }

            var email = request.Email.Trim();

            bool emailExists = await _context.Users
                .AnyAsync(u => u.Email == email
                            && u.Id != userId);

            if (emailExists)
                return Conflict("Email already in use.");

            user.FullName = request.FullName.Trim();
            user.Email = email;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Profile updated successfully",
                user.Id,
                user.FullName,
                user.Email,
                user.Role
            });
        }
    }

    public class UpdateProfileDto
    {
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
    }
}
