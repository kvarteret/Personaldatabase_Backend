#nullable enable
using System.IO;
using System.Threading.Tasks;

namespace KvarteretBackend.ExternalServices.Azure;

/// <summary>
/// Service for interacting with Azure Blob Storage
/// </summary>
public interface IAzureBlobStorageService
{
    /// <summary>
    /// Uploads a blob to the specified container
    /// </summary>
    /// <param name="containerName">The name of the container</param>
    /// <param name="blobName">The name of the blob</param>
    /// <param name="content">The stream containing the blob content</param>
    Task UploadBlobAsync(string containerName, string blobName, Stream content);

    /// <summary>
    /// Gets a SAS URI for a blob that allows read access for 24 hours
    /// </summary>
    /// <param name="containerName">The name of the container</param>
    /// <param name="blobName">The name of the blob</param>
    /// <returns>A URI with SAS token for accessing the blob</returns>
    Task<string> GetBlobSasUriAsync(string containerName, string blobName);
}
