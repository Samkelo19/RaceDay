
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace RaceDay.API.Services
{
    // Handles uploading event images to Azure Blob Storage.
    public class AzureBlobStorageService
    {
        private readonly BlobContainerClient _containerClient;

        public AzureBlobStorageService(
            IConfiguration configuration)
        {
            // Read the storage connection from configuration.
            var connectionString = configuration.GetConnectionString(
            "AzureStorage");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Azure Storage connection string is missing.");
            }

            var blobServiceClient = new BlobServiceClient(
                connectionString);

            // Store event images in this container.
            _containerClient = blobServiceClient
                .GetBlobContainerClient("event-banners");
        }

        // Upload an image and return its Blob Storage URL.
        public async Task<string> UploadImageAsync(
            IFormFile image)
        {
            if (image == null || image.Length == 0)
            {
                throw new ArgumentException(
                    "Please select an image.");
            }

            // Limit uploads to 5 MB.
            if (image.Length > 5 * 1024 * 1024)
            {
                throw new ArgumentException(
                    "Image must be smaller than 5 MB.");
            }

            var extension = Path.GetExtension(
                image.FileName).ToLowerInvariant();

            var contentType = extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => throw new ArgumentException(
                    "Only JPG, PNG and WEBP images are allowed.")
            };

            // Give every uploaded image a unique filename.
            var fileName = $"{Guid.NewGuid():N}{extension}";

            // Create the container if it doesn't exist.
            await _containerClient.CreateIfNotExistsAsync();

            var blobClient = _containerClient
                .GetBlobClient(fileName);

            using var stream = image.OpenReadStream();

            await blobClient.UploadAsync(
                stream,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = contentType
                    }
                });

            // Return the URL for saving in the database.
            return blobClient.Uri.ToString();
        }

        // Test the storage connection and create the container if needed.
        public async Task<bool> TestConnectionAsync()
        {
            await _containerClient.CreateIfNotExistsAsync();

            return await _containerClient.ExistsAsync();
        }


        // Download an event banner from private Blob Storage.
        public async Task<(Stream Content, string ContentType)>
            DownloadImageAsync(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
            {
                throw new ArgumentException(
                    "Image URL is missing.");
            }

            // Extract only the filename from the saved URL.
            var imageUri = new Uri(imageUrl);

            var fileName = Uri.UnescapeDataString(
                imageUri.Segments.Last());

            // Read the image from our event-banners container.
            var blobClient = _containerClient
                .GetBlobClient(fileName);

            var download = await blobClient.DownloadStreamingAsync();

            var contentType =
                download.Value.Details.ContentType
                ?? "application/octet-stream";

            return (download.Value.Content, contentType);
        }

    }
}
