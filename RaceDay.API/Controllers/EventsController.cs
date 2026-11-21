
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using RaceDay.API.Models;
using System.Security.Claims;
using RaceDay.API.Services;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/events")]
    [Authorize]
    public class EventsController : ControllerBase
    {
        private readonly RaceDayDbContext _db;
        private readonly AzureBlobStorageService _blobService;

        // Connect the database and Azure Blob Storage service.
        public EventsController(
            RaceDayDbContext db,
            AzureBlobStorageService blobService)
        {
            _db = db;
            _blobService = blobService;
        }



        // GET: api/events
        // Both roles can view all events.
        [HttpGet]
        public async Task<IActionResult> GetEvents()
        {
            var events = await _db.Events
                .AsNoTracking()
                .ToListAsync();

            return Ok(events);
        }

        // GET: api/events/1
        // Both roles can view one event.
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetEvent(int id)
        {
            var raceEvent = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            return Ok(raceEvent);
        }

        // POST: api/events
        // Only Organisers can create events.
        [HttpPost]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> CreateEvent(
            [FromBody] EventRequestDto request)
        {
            if (!IsValid(request))
                return BadRequest(
                    "Enter valid event details.");

            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            var raceEvent = new RaceEvent
            {
                Name = request.Name.Trim(),
                Description = request.Description.Trim(),
                EventDate = request.EventDate,
                Location = request.Location.Trim(),
                DistanceKm = request.DistanceKm,
                EventType = request.EventType.Trim(),
                OrganiserId = organiserId
            };

            _db.Events.Add(raceEvent);
            await _db.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetEvent),
                new { id = raceEvent.Id },
                raceEvent);
        }

        // PUT: api/events/1
        // Only the event's Organiser can edit it.
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> UpdateEvent(
            int id, [FromBody] EventRequestDto request)
        {
            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            var raceEvent = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (raceEvent.OrganiserId != organiserId)
                return Forbid();

            if (!IsValid(request))
                return BadRequest(
                    "Enter valid event details.");

            raceEvent.Name = request.Name.Trim();
            raceEvent.Description =
                request.Description.Trim();
            raceEvent.EventDate = request.EventDate;
            raceEvent.Location = request.Location.Trim();
            raceEvent.DistanceKm = request.DistanceKm;
            raceEvent.EventType = request.EventType.Trim();

            await _db.SaveChangesAsync();

            return Ok(raceEvent);
        }

        // DELETE: api/events/1
        // Only the event's Organiser can delete it.
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            var raceEvent = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (raceEvent.OrganiserId != organiserId)
                return Forbid();

            _db.Events.Remove(raceEvent);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Event deleted successfully"
            });
        }


        // POST: api/events/1/banner
        // Only the event's Organiser can upload a banner.
        [HttpPost("{id:int}/banner")]
        [Authorize(Roles = "Organiser")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadEventBanner(
            int id, IFormFile image)
        {
            // Identify the logged-in Organiser.
            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            // Find the event in the database.
            var raceEvent = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            // Prevent Organisers from changing other people's events.
            if (raceEvent.OrganiserId != organiserId)
                return Forbid();

            // Check that an image was selected.
            if (image == null || image.Length == 0)
                return BadRequest("Please select an image.");

            try
            {
                // Upload the image to Blob Storage.
                string imageUrl =
                    await _blobService.UploadImageAsync(image);

                // Save the image URL in SQL Server.
                raceEvent.BannerImageUrl = imageUrl;

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    message = "Event banner uploaded successfully.",
                    bannerImageUrl = imageUrl
                });
            }
            catch (ArgumentException ex)
            {
                // Return validation errors to the user.
                return BadRequest(ex.Message);
            }
            catch (Exception)
            {
                // Avoid exposing storage connection details.
                return StatusCode(500,
                    "Image upload failed. Please try again.");
            }
        }


        // GET: api/events/1002/banner
        // Return an event banner from private Blob Storage.
        [HttpGet("{id:int}/banner")]
        public async Task<IActionResult> GetEventBanner(int id)
        {
            var raceEvent = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (string.IsNullOrWhiteSpace(raceEvent.BannerImageUrl))
                return NotFound("This event has no banner.");

            try
            {
                var (imageStream, contentType) =
                    await _blobService.DownloadImageAsync(
                        raceEvent.BannerImageUrl);

                return File(imageStream, contentType);
            }
            catch (Azure.RequestFailedException ex)
                when (ex.Status == 404)
            {
                return NotFound("Banner image not found in storage.");
            }
            catch (Exception)
            {
                return StatusCode(
                    500,
                    "Unable to retrieve the event banner.");
            }
        }



        // Read the logged-in user's ID.
        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier),
                out userId);
        }

        // Check that the event details are valid.
        private static bool IsValid(EventRequestDto dto)
        {
            return !string.IsNullOrWhiteSpace(dto.Name)
                && !string.IsNullOrWhiteSpace(dto.Location)
                && dto.DistanceKm > 0
                && dto.EventDate > DateTime.Now
                && new[] { "Run", "Walk", "Cycle" }
                    .Contains(dto.EventType);
        }
    }

    public class EventRequestDto
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = "";
        public decimal DistanceKm { get; set; }
        public string EventType { get; set; } = "";
    }
}
