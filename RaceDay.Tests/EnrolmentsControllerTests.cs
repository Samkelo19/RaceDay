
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
    public class EnrolmentsControllerTests
    {
        // Create a separate temporary database for each test.
        private static RaceDayDbContext CreateDb()
        {
            var options = new DbContextOptionsBuilder<RaceDayDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new RaceDayDbContext(options);
        }

        // Pretend that a user is logged in.
        private static EnrolmentsController CreateController(
            RaceDayDbContext db,
            int userId,
            string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, "TestAuth");

            return new EnrolmentsController(db)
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

        // Add a race and category for testing.
        private static void SeedRace(RaceDayDbContext db)
        {
            db.Events.Add(new RaceEvent
            {
                Id = 2,
                Name = "Durban Marathon",
                Description = "Running event",
                EventDate = DateTime.UtcNow.AddDays(30),
                Location = "Durban",
                DistanceKm = 42.2m,
                EventType = "Run",
                OrganiserId = 2
            });

            db.Categories.Add(new RaceCategory
            {
                Id = 1,
                RaceEventId = 2,
                Name = "Half Marathon"
            });

            db.SaveChanges();
        }

        // Test 1: A participant can enrol successfully.
        [Fact]
        public async Task Participant_CanEnrol()
        {
            using var db = CreateDb();
            SeedRace(db);

            var controller = CreateController(db, 1, "Participant");

            var result = await controller.Create(new CreateEnrolmentDto
            {
                RaceEventId = 2,
                RaceCategoryId = 1
            });

            Assert.IsType<CreatedAtActionResult>(result);
            Assert.Single(db.Enrolments);
        }

        // Test 2: Duplicate enrolments are rejected.
        [Fact]
        public async Task DuplicateEnrolment_ReturnsConflict()
        {
            using var db = CreateDb();
            SeedRace(db);

            db.Enrolments.Add(new Enrolment
            {
                ParticipantId = 1,
                RaceEventId = 2,
                RaceCategoryId = 1
            });

            db.SaveChanges();

            var controller = CreateController(db, 1, "Participant");

            var result = await controller.Create(new CreateEnrolmentDto
            {
                RaceEventId = 2,
                RaceCategoryId = 1
            });

            Assert.IsType<ConflictObjectResult>(result);
            Assert.Single(db.Enrolments);
        }

        // Test 3: An event that does not exist is rejected.
        [Fact]
        public async Task InvalidEvent_ReturnsNotFound()
        {
            using var db = CreateDb();

            var controller = CreateController(db, 1, "Participant");

            var result = await controller.Create(new CreateEnrolmentDto
            {
                RaceEventId = 999,
                RaceCategoryId = 1
            });

            Assert.IsType<NotFoundObjectResult>(result);
        }

        // Test 4: An invalid category is rejected.
        [Fact]
        public async Task InvalidCategory_ReturnsBadRequest()
        {
            using var db = CreateDb();
            SeedRace(db);

            var controller = CreateController(db, 1, "Participant");

            var result = await controller.Create(new CreateEnrolmentDto
            {
                RaceEventId = 2,
                RaceCategoryId = 999
            });

            Assert.IsType<BadRequestObjectResult>(result);
        }

        // Test 5: Participants can view their own enrolments.
        [Fact]
        public async Task Participant_CanViewOwnEnrolments()
        {
            using var db = CreateDb();
            SeedRace(db);

            db.Enrolments.Add(new Enrolment
            {
                Id = 1,
                ParticipantId = 1,
                RaceEventId = 2,
                RaceCategoryId = 1
            });

            db.SaveChanges();

            var controller = CreateController(db, 1, "Participant");

            var result = await controller.GetMyEnrolments();

            var ok = Assert.IsType<OkObjectResult>(result);
            var enrolments = Assert.IsType<List<Enrolment>>(ok.Value);

            Assert.Single(enrolments);
        }

        // Test 6: Participants cannot view someone else's entry.
        [Fact]
        public async Task Participant_CannotViewAnotherEnrolment()
        {
            using var db = CreateDb();
            SeedRace(db);

            db.Enrolments.Add(new Enrolment
            {
                Id = 1,
                ParticipantId = 3,
                RaceEventId = 2,
                RaceCategoryId = 1
            });

            db.SaveChanges();

            var controller = CreateController(db, 1, "Participant");

            var result = await controller.GetById(1);

            Assert.IsType<ForbidResult>(result);
        }

        // Test 7: An organiser can view their event's entries.
        [Fact]
        public async Task Organiser_CanViewEventEnrolments()
        {
            using var db = CreateDb();
            SeedRace(db);

            db.Enrolments.Add(new Enrolment
            {
                Id = 1,
                ParticipantId = 1,
                RaceEventId = 2,
                RaceCategoryId = 1
            });

            db.SaveChanges();

            var controller = CreateController(db, 2, "Organiser");

            var result = await controller.GetEventEnrolments(2);

            var ok = Assert.IsType<OkObjectResult>(result);
            var enrolments = Assert.IsType<List<Enrolment>>(ok.Value);

            Assert.Single(enrolments);
        }
        
        // Test 8: An organiser cannot view another organiser's entries.
        [Fact]
        public async Task Organiser_CannotViewOtherOrganiserEvent()
        {
            using var db = CreateDb();
            SeedRace(db);

            var controller = CreateController(db, 3, "Organiser");

            var result = await controller.GetEventEnrolments(2);

            Assert.IsType<ForbidResult>(result);
        }
    }
}
