#nullable enable
using System.Threading.Tasks;
using KvarteretBackend.Data.Repositories.Media;
using KvarteretBackend.ExternalServices.Azure;
using Microsoft.AspNetCore.Http;

namespace KvarteretBackend.Application.Services.Personal;

public interface IPersonalBildeService
{
    Task<Image?> GetImageSasFromPersonalId(int personalId);
    Task UploadImage(string imageName, IFormFile image);
}

public class PersonalBildeService(
    IPersonalBildeRepository personalBildeRepository,
    IAzureBlobStorageService azureBlobStorageService) : IPersonalBildeService
{
    private const string ImageContainerName = "images";

    public async Task<Image?> GetImageSasFromPersonalId(int personalId)
    {
        var bilde = await personalBildeRepository.Get(personalId);
        if (bilde == null)
        {
            return null;
        }

        var blobName = $"{bilde.sha1}.{bilde.filetype}";
        var sasUri = await azureBlobStorageService.GetBlobSasUriAsync(ImageContainerName, blobName);
        return new Image(sasUri);
    }

    public async Task UploadImage(string imageName, IFormFile image)
    {
        await azureBlobStorageService.UploadBlobAsync(
            ImageContainerName,
            imageName,
            image.OpenReadStream());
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
