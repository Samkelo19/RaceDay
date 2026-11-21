
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaceDay.API.Services;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Organiser")]
    public class StorageTestController : ControllerBase
    {
        private readonly AzureBlobStorageService _blobService;

        public StorageTestController(
            AzureBlobStorageService blobService)
        {
            _blobService = blobService;
        }

        // Temporary endpoint to test our Azurite connection.
        [HttpGet("test")]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                bool connected =
                    await _blobService.TestConnectionAsync();

                if (connected)
                {
                    return Ok(new
                    {
                        message = "Azure Blob Storage connection successful!",
                        container = "event-banners"
                    });
                }

                return StatusCode(503, new
                {
                    message = "Storage container is unavailable."
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    message = "Could not connect to Blob Storage. Check that Azurite is running."
                });
            }
        }
    }
}
