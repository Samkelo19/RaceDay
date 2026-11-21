
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Controllers;
using RaceDay.API.Data;
using RaceDay.API.Models;
using System.Security.Claims;
using Xunit;

namespace RaceDay.Tests
{
    public class EventsControllerTests
    {
        // Each test uses its own temporary database.
        private RaceDayDbContext CreateDatabase()
        {
            var options = new DbContextOptionsBuilder<RaceDayDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new RaceDayDbContext(options);
        }

        // Simulate a logged-in user.
        private EventsController CreateController(
            RaceDayDbContext db, int userId, string role)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier,
                    userId.ToString()),
                new Claim(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, "TestAuth");

            return new EventsController(db, null!)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(identity)
                    }
                }
            };
        }

        private EventRequestDto ValidEvent()
        {
            return new EventRequestDto
            {
                Name = "Durban Marathon",
                Description = "Community running event",
                EventDate = DateTime.Now.AddDays(30),
                Location = "Durban",
                DistanceKm = 42.2m,
                EventType = "Run"
            };
        }

        [Fact]
        public async Task CreateEvent_ValidDetails_Returns201()
        {
            using var db = CreateDatabase();

            db.Users.Add(new AppUser
            {
                Id = 2,
                FullName = "Test Organiser",
                Email = "organiser@test.com",
                Role = "Organiser",
                PasswordHash = "test-hash"
            });
            await db.SaveChangesAsync();

            var controller = CreateController(db, 2, "Organiser");

            var result = await controller.CreateEvent(ValidEvent());

            var response = Assert.IsType<CreatedAtActionResult>(result);

            Assert.Equal(201, response.StatusCode);
            Assert.Equal(1, await db.Events.CountAsync());

            var savedEvent = await db.Events.SingleAsync();
            Assert.Equal(2, savedEvent.OrganiserId);
        }

        [Fact]
        public async Task CreateEvent_InvalidDistance_Returns400()
        {
            using var db = CreateDatabase();
            var controller = CreateController(db, 2, "Organiser");

            var request = ValidEvent();
            request.DistanceKm = -5;

            var result = await controller.CreateEvent(request);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Empty(await db.Events.ToListAsync());
        }

        [Fact]
        public async Task GetEvent_UnknownId_Returns404()
        {
            using var db = CreateDatabase();
            var controller = CreateController(db, 1, "Participant");

            var result = await controller.GetEvent(999);

            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task GetEvents_EmptyDatabase_Returns200()
        {
            using var db = CreateDatabase();
            var controller = CreateController(db, 1, "Participant");

            var result = await controller.GetEvents();

            var response = Assert.IsType<OkObjectResult>(result);

            Assert.Equal(200, response.StatusCode);
        }

        [Fact]
        public async Task UpdateEvent_DifferentOrganiser_Returns403()
        {
            using var db = CreateDatabase();

            db.Events.Add(new RaceEvent
            {
                Id = 1,
                Name = "Durban Marathon",
                Description = "Running event",
                EventDate = DateTime.Now.AddDays(30),
                Location = "Durban",
                DistanceKm = 42.2m,
                EventType = "Run",
                OrganiserId = 2
            });

            await db.SaveChangesAsync();

            // Organiser 3 tries to edit Organiser 2's event.
            var controller = CreateController(db, 3, "Organiser");

            var result = await controller.UpdateEvent(
                1, ValidEvent());

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task DeleteEvent_Owner_Returns200()
        {
            using var db = CreateDatabase();

            db.Events.Add(new RaceEvent
            {
                Id = 1,
                Name = "Durban Marathon",
                Description = "Running event",
                EventDate = DateTime.Now.AddDays(30),
                Location = "Durban",
                DistanceKm = 42.2m,
                EventType = "Run",
                OrganiserId = 2
            });

            await db.SaveChangesAsync();

            var controller = CreateController(db, 2, "Organiser");

            var result = await controller.DeleteEvent(1);

            Assert.IsType<OkObjectResult>(result);
            Assert.Empty(await db.Events.ToListAsync());
        }

        // Check that an organiser can update their own event.
        [Fact]
        public async Task UpdateEvent_Owner_Returns200()
        {
            using var db = CreateDatabase();

            db.Events.Add(new RaceEvent
            {
                Id = 1,
                Name = "Old Race Name",
                Description = "Original event",
                EventDate = DateTime.Now.AddDays(30),
                Location = "Durban",
                DistanceKm = 10m,
                EventType = "Run",
                OrganiserId = 2
            });

            await db.SaveChangesAsync();

            var controller = CreateController(db, 2, "Organiser");

            var request = ValidEvent();
            request.Name = "Updated Durban Marathon";

            var result = await controller.UpdateEvent(1, request);

            var response = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(200, response.StatusCode);

            var updatedEvent = await db.Events.FindAsync(1);

            Assert.NotNull(updatedEvent);
            Assert.Equal("Updated Durban Marathon", updatedEvent.Name);
            Assert.Equal(42.2m, updatedEvent.DistanceKm);
        }

        // Check that deleting a missing event returns 404.
        [Fact]
        public async Task DeleteEvent_UnknownId_Returns404()
        {
            using var db = CreateDatabase();

            // Simulate a logged-in organiser.
            var controller = CreateController(db, 2, "Organiser");

            // Event 999 does not exist.
            var result = await controller.DeleteEvent(999);

            // The API should return Not Found.
            Assert.IsType<NotFoundObjectResult>(result);

            // No events should have been deleted.
            Assert.Empty(await db.Events.ToListAsync());
        }


    }
}
