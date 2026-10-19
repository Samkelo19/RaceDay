
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using RaceDay.API.Models;
using System.Security.Claims;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/results")]
    [Authorize]
    public class ResultsController : ControllerBase
    {
        private readonly RaceDayDbContext _db;

        public ResultsController(RaceDayDbContext db)
        {
            _db = db;
        }

        // Get the ID of the logged-in user.
        private int? CurrentUserId()
        {
            var value = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id)
                ? id : null;
        }

        // POST: api/results
        // Organisers record finishing times and positions.
        [HttpPost]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> Create(
            [FromBody] CreateResultDto dto)
        {
            var organiserId = CurrentUserId();

            if (organiserId == null)
                return Unauthorized();

            // Validate the finishing time and position.
            if (dto.FinishTime <= TimeSpan.Zero ||
                dto.Position <= 0)
            {
                return BadRequest(
                    "Finish time and position must be positive.");
            }

            // Find the enrolment and its race.
            var enrolment = await _db.Enrolments
                .FirstOrDefaultAsync(e =>
                    e.Id == dto.EnrolmentId);

            if (enrolment == null)
                return NotFound("Enrolment not found.");

            // Only the event owner can record results.
            var ownsEvent = await _db.Events
                .AnyAsync(e =>
                    e.Id == enrolment.RaceEventId &&
                    e.OrganiserId == organiserId.Value);

            if (!ownsEvent)
                return Forbid();

            // Prevent duplicate results for an enrolment.
            var resultExists = await _db.Results
                .AnyAsync(r =>
                    r.EnrolmentId == dto.EnrolmentId);

            if (resultExists)
                return Conflict(
                    "A result already exists for this enrolment.");

            // Prevent duplicate finishing positions
            // within the same event.
            var positionTaken = await _db.Results
                .Join(_db.Enrolments,
                    r => r.EnrolmentId,
                    e => e.Id,
                    (r, e) => new
                    {
                        Result = r,
                        Enrolment = e
                    })
                .AnyAsync(x =>
                    x.Enrolment.RaceEventId ==
                        enrolment.RaceEventId &&
                    x.Result.Position == dto.Position);

            if (positionTaken)
                return Conflict(
                    "This finishing position is already taken.");

            var result = new RaceResult
            {
                EnrolmentId = dto.EnrolmentId,
                FinishTime = dto.FinishTime,
                Position = dto.Position
            };

            _db.Results.Add(result);
            await _db.SaveChangesAsync();

            return StatusCode(201, result);
        }

        // GET: api/results/my
        // Participants view their own race results.
        [HttpGet("my")]
        [Authorize(Roles = "Participant")]
        public async Task<IActionResult> GetMyResults()
        {
            var participantId = CurrentUserId();

            if (participantId == null)
                return Unauthorized();

            var results = await _db.Results
                .Join(_db.Enrolments,
                    r => r.EnrolmentId,
                    e => e.Id,
                    (r, e) => new
                    {
                        r.Id,
                        r.EnrolmentId,
                        r.FinishTime,
                        r.Position,
                        e.ParticipantId,
                        e.RaceEventId,
                        e.RaceCategoryId
                    })
                .Where(x =>
                    x.ParticipantId == participantId.Value)
                .ToListAsync();

            return Ok(results);
        }

        // GET: api/results/event/{eventId}
        // Organisers view results for events they own.
        [HttpGet("event/{eventId:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> GetEventResults(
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

            var results = await _db.Results
                .Join(_db.Enrolments,
                    r => r.EnrolmentId,
                    e => e.Id,
                    (r, e) => new
                    {
                        r.Id,
                        r.EnrolmentId,
                        r.FinishTime,
                        r.Position,
                        e.ParticipantId,
                        e.RaceEventId,
                        e.RaceCategoryId
                    })
                .Where(x => x.RaceEventId == eventId)
                .ToListAsync();

            return Ok(results);
        }
    }

    // Data required when an Organiser records a result.
    public class CreateResultDto
    {
        public int EnrolmentId { get; set; }

        public TimeSpan FinishTime { get; set; }

        public int Position { get; set; }
    }
}
