#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.ExternalServices.Azure;

public class AzureBlobStorageService : IAzureBlobStorageService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<AzureBlobStorageService> _logger;

    public AzureBlobStorageService(
        IConfiguration configuration,
        ILogger<AzureBlobStorageService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task UploadBlobAsync(string containerName, string blobName, Stream content)
    {
        var containerClient = GetBlobServiceClient().GetBlobContainerClient(containerName);
        await containerClient.CreateIfNotExistsAsync();
        var blobClient = containerClient.GetBlobClient(blobName);

        await blobClient.UploadAsync(content, overwrite: true);
    }

    public Task<string> GetBlobSasUriAsync(string containerName, string blobName)
    {
        var blobServiceClient = GetBlobServiceClient();
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(blobName);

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
            _configuration.GetSection("Keys")
                .GetValue<string>("AzureBlobStorage")
        );

        var uriBuilder = new BlobUriBuilder(blobClient.Uri)
        {
            Sas = sasBuilder.ToSasQueryParameters(storageSharedKeyCredential),
        };

        return Task.FromResult(uriBuilder.ToUri().ToString());
    }

    private BlobServiceClient GetBlobServiceClient()
    {
        var connectionString = _configuration.GetConnectionString("AzureBlobStorage");
        if (connectionString == null)
        {
            throw new NullReferenceException("AzureBlobStorage connection string is null");
        }

        try
        {
            return new BlobServiceClient(connectionString);
        }
        catch (Exception e)
        {
            _logger.LogCritical(e,
                "Failed to get BlobServiceClient using connection string: '{ConnectionStringStart}'...'{ConnectionStringEnd}'",
                connectionString[..5],
                connectionString[^5..]
            );
            throw;
        }
    }
}
