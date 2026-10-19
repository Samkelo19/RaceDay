
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using RaceDay.API.Models;
using System.Security.Claims;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/enrolments")]
    [Authorize]
    public class EnrolmentsController : ControllerBase
    {
        private readonly RaceDayDbContext _db;

        public EnrolmentsController(RaceDayDbContext db)
        {
            _db = db;
        }

        // Get the logged-in user's ID from the session.
        private int? CurrentUserId()
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id)
                ? id : null;
        }

        // POST: api/enrolments
        // Only Participants can enter races.
        [HttpPost]
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> Create(
            [FromBody] CreateEnrolmentDto dto)
        {
            var participantId = CurrentUserId();

            if (participantId == null)
                return Unauthorized();

            // Check that the race exists.
            var race = await _db.Events.FindAsync(
                dto.RaceEventId);

            if (race == null)
                return NotFound("Event not found.");

            // Check that the category belongs to this race.
            var category = await _db.Categories
                .FirstOrDefaultAsync(c =>
                    c.Id == dto.RaceCategoryId &&
                    c.RaceEventId == dto.RaceEventId);

            if (category == null)
                return BadRequest(
                    "Invalid category for this event.");

            // Prevent entering the same race twice.
            var alreadyEnrolled = await _db.Enrolments
                .AnyAsync(e =>
                    e.ParticipantId == participantId.Value &&
                    e.RaceEventId == dto.RaceEventId);

            if (alreadyEnrolled)
                return Conflict(
                    "You are already enrolled in this event.");

            var enrolment = new Enrolment
            {
                ParticipantId = participantId.Value,
                RaceEventId = dto.RaceEventId,
                RaceCategoryId = dto.RaceCategoryId,
                EnrolledAt = DateTime.UtcNow
            };

            _db.Enrolments.Add(enrolment);
            await _db.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = enrolment.Id },
                enrolment);
        }

        // GET: api/enrolments/{id}
        // Participants see their own enrolments.
        // Organisers see enrolments for their events.
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var userId = CurrentUserId();

            if (userId == null)
                return Unauthorized();

            var enrolment = await _db.Enrolments
                .FindAsync(id);

            if (enrolment == null)
                return NotFound("Enrolment not found.");

            if (User.IsInRole("Participant"))
            {
                if (enrolment.ParticipantId != userId.Value)
                    return Forbid();
            }
            else if (User.IsInRole("Organiser"))
            {
                var ownsEvent = await _db.Events
                    .AnyAsync(e =>
                        e.Id == enrolment.RaceEventId &&
                        e.OrganiserId == userId.Value);

                if (!ownsEvent)
                    return Forbid();
            }
            else
            {
                return Forbid();
            }

            return Ok(enrolment);
        }

        // GET: api/enrolments/my
        // Participants view their own race entries.
        [HttpGet("my")]
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> GetMyEnrolments()
        {
            var participantId = CurrentUserId();

            if (participantId == null)
                return Unauthorized();

            var enrolments = await _db.Enrolments
                .Where(e =>
                    e.ParticipantId == participantId.Value)
                .ToListAsync();

            return Ok(enrolments);
        }

        // GET: api/enrolments/event/{eventId}
        // Organisers view entries for events they own.
        [HttpGet("event/{eventId:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> GetEventEnrolments(
            int eventId)
        {
            var organiserId = CurrentUserId();

            if (organiserId == null)
                return Unauthorized();

            var ownsEvent = await _db.Events
                .AnyAsync(e =>
                    e.Id == eventId &&
                    e.OrganiserId == organiserId.Value);

            if (!ownsEvent)
                return Forbid();

            var enrolments = await _db.Enrolments
                .Where(e => e.RaceEventId == eventId)
                .ToListAsync();

            return Ok(enrolments);
        }
    }

    // Only allow the participant to choose
    // an event and one of its categories.
    public class CreateEnrolmentDto
    {
        public int RaceEventId { get; set; }

        public int RaceCategoryId { get; set; }
    }
}
