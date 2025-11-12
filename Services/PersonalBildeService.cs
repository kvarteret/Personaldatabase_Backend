#nullable enable
using System;
using System.Threading.Tasks;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using KvarteretBackend.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Services;

public interface IPersonalBildeService
{
    Task<Image?> GetImageSasFromPersonalId(int personalId);
    Task UploadImage(string imageName, IFormFile image);
}

public class PersonalBildeService(KvarteretDbContext context, IConfiguration configuration, ILoggerFactory loggerFactory) : IPersonalBildeService
{
    private readonly ILogger _logger = loggerFactory.CreateLogger<PersonalBildeService>();
    
    public async Task<Image?> GetImageSasFromPersonalId(int personalId)
    {
        var bilde = await context.personal_bilde.FindAsync(personalId);
        if (bilde == null)
        {
            return null;
        }
        return await GetImageSasFromAzureBlob(bilde.sha1 + "." + bilde.filetype);
    }

    public async Task UploadImage(string imageName, IFormFile image)
    {
        var containerClient = GetBlobServiceClient().GetBlobContainerClient("images");
        
        // Create the container if it doesn't exist
        await containerClient.CreateIfNotExistsAsync();
        
        var blobClient = containerClient.GetBlobClient(imageName);
        
        // Upload with overwrite option to replace existing blobs
        await blobClient.UploadAsync(image.OpenReadStream(), overwrite: true);
    }

    /// <summary>
        /// Creates a shared access signature for the image in Azure Blob Storage
        /// This SaS token is used to access the image from the frontend.
        /// </summary>
        /// <param name="blobId">The id of the image stored in azure blob storage</param>
        /// <returns></returns>
        private async Task<Image> GetImageSasFromAzureBlob(string blobId)
        {
            var blobServiceClient = GetBlobServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient("images");

            // Ensure container exists
            await containerClient.CreateIfNotExistsAsync();

            var blobClient = containerClient.GetBlobClient(blobId);

            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = blobClient.BlobContainerName,
                BlobName = blobClient.Name,
                Resource = "b",
                StartsOn = DateTimeOffset.UtcNow,
                ExpiresOn = DateTimeOffset.UtcNow.AddDays(1),
            };
            
            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            var storageSharedKeyCredential = new StorageSharedKeyCredential(
                blobClient.AccountName,
                configuration.GetSection("Keys")
                    .GetValue<string>("AzureBlobStorage")
            );
            
            var uriBuilder = new BlobUriBuilder(blobClient.Uri)
            {
                Sas = sasBuilder.ToSasQueryParameters(
                    storageSharedKeyCredential
                ),
            };
            
            return new Image(uriBuilder.ToUri().ToString());
        }

        private BlobServiceClient GetBlobServiceClient()
        {
            var connectionString = configuration.GetConnectionString("AzureBlobStorage");
            if (connectionString == null)
            {
                throw new NullReferenceException("AzureBlobStorage connection string is null");
            }

            // Debug logging to see what connection string is being used
            _logger.LogInformation("Using AzureBlobStorage connection string: {ConnectionStringStart}...{ConnectionStringEnd}", 
                connectionString[..Math.Min(20, connectionString.Length)], 
                connectionString[^Math.Min(10, connectionString.Length)..]);

            try
            {
                return new BlobServiceClient(connectionString);
            }
            catch (Exception e)
            {
                _logger.LogCritical(e,
                    "Failed to get BlobServiceClient using connection string: \'{ConnectionStringStart}\'...\'{ConnectionStringEnd}\'",
                    connectionString[..5],
                    connectionString[^5..]
                );
                throw;
            }
        }
}

/// <summary>
/// Class used to represent an image in the frontend
/// Tells the frontend where to find the image
/// </summary>
public class Image
{
    public string Filetype { get; set; }
    public string Url { get; set; }

    public Image(string sasUri)
    {
        Filetype = "azure";
        Url = sasUri;
    }
}
