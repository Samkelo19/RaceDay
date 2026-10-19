
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Controllers;
using RaceDay.API.Data;
using RaceDay.API.DTOs;
using RaceDay.API.Models;
using Xunit;

namespace RaceDay.Tests
{
    public class AuthControllerTests
    {
        // Create a separate test database.
        private RaceDayDbContext CreateDatabase()
        {
            var options = new DbContextOptionsBuilder<RaceDayDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new RaceDayDbContext(options);
        }

        [Fact]
        public async Task Register_ValidUser_Returns201()
        {
            using var db = CreateDatabase();
            var controller = new AuthController(db);

            var dto = new RegisterDto
            {
                FullName = "Test Organiser",
                Email = "organiser@test.com",
                Password = "TestPassword123!",
                Role = "Organiser"
            };

            var result = await controller.Register(dto);

            var response = Assert.IsType<ObjectResult>(result);

            Assert.Equal(201, response.StatusCode);

            var savedUser = await db.Users.SingleAsync();

            Assert.Equal("organiser@test.com", savedUser.Email);
            Assert.Equal("Organiser", savedUser.Role);
            Assert.NotEqual(dto.Password, savedUser.PasswordHash);
        }

        [Fact]
        public async Task Register_InvalidRole_Returns400()
        {
            using var db = CreateDatabase();
            var controller = new AuthController(db);

            var dto = new RegisterDto
            {
                FullName = "Test User",
                Email = "user@test.com",
                Password = "TestPassword123!",
                Role = "Admin"
            };

            var result = await controller.Register(dto);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Empty(await db.Users.ToListAsync());
        }

        [Fact]
        public async Task Register_DuplicateEmail_Returns409()
        {
            using var db = CreateDatabase();
            var controller = new AuthController(db);

            var dto = new RegisterDto
            {
                FullName = "First User",
                Email = "duplicate@test.com",
                Password = "TestPassword123!",
                Role = "Participant"
            };

            await controller.Register(dto);

            var result = await controller.Register(dto);

            Assert.IsType<ConflictObjectResult>(result);
            Assert.Equal(1, await db.Users.CountAsync());
        }

        [Fact]
        public async Task Login_UnknownEmail_Returns401()
        {
            using var db = CreateDatabase();
            var controller = new AuthController(db);

            var dto = new LoginDto
            {
                Email = "unknown@test.com",
                Password = "WrongPassword123!"
            };

            var result = await controller.Login(dto);

            Assert.IsType<UnauthorizedObjectResult>(result);
        }

        // Check that a registered user cannot log in
        // when the password is incorrect.
        [Fact]
        public async Task Login_IncorrectPassword_Returns401()
        {
            using var db = CreateDatabase();
            var controller = new AuthController(db);

            // First, register a valid participant.
            var registerDto = new RegisterDto
            {
                FullName = "Test Participant",
                Email = "participant@test.com",
                Password = "CorrectPassword123!",
                Role = "Participant"
            };

            await controller.Register(registerDto);

            // Try to log in using the wrong password.
            var loginDto = new LoginDto
            {
                Email = "participant@test.com",
                Password = "WrongPassword123!"
            };

            var result = await controller.Login(loginDto);

            // The API must reject the incorrect password.
            Assert.IsType<UnauthorizedObjectResult>(result);

            // Registration should still exist in the database.
            Assert.Equal(1, await db.Users.CountAsync());
        }

    }
}
