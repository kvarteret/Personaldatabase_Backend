#nullable enable
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalBildeController : DatabaseController
    {
        private readonly DbSet<Personal_Bilde> _dbSet;
        private readonly IConfiguration _configuration;
        private const string ImageDirectory = "img";

        public PersonalBildeController(
            IConfiguration configuration,
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            CreateDirectory();
            _dbSet = _context.personal_bilde;
            _configuration = configuration;
        }

        private static void CreateDirectory()
        {
            if (!Directory.Exists(ImageDirectory))
            {
                Directory.CreateDirectory(ImageDirectory);
            }
        }

        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            var filename = "INVALID_PATH";
            var entityExists = false;

            var bilde = await _dbSet.FindAsync(personalId);
            if (bilde != null)
            {
                entityExists = true;
                filename = bilde.sha1;
                if (System.IO.File.Exists(ImageDirectory + "/" + filename + "." + bilde.filetype))
                {
                    System.IO.File.Delete(filename);
                }
            }
            if (!entityExists)
            {
                const string chars = "abcdef0123456789";
                var stringChars = new char[40];
                var random = new Random();
                for (var i = 0; i < stringChars.Length; i++)
                {
                    stringChars[i] = chars[random.Next(chars.Length)];
                }
                filename = new string(stringChars);
            }

            var fileExtension = await UploadHttpFormFileToAzure(filename);
            if (fileExtension != null)
            {
                if (!entityExists)
                {
                    await _dbSet.AddAsync(new Personal_Bilde(personalId, filename, fileExtension.Substring(1)));
                    var result = await _context.SaveChangesAsync();
                    if (result == 0)
                    {
                        System.IO.File.Delete(ImageDirectory + "/" + filename + fileExtension);
                        return BadRequest(UnknownError);
                    }
                }
                else
                {
                    bilde.filetype = fileExtension.Substring(1);
                    await _context.SaveChangesAsync();
                }
                return Ok();
            }
            return BadRequest(UnknownError);
        }

        [Obsolete("2024: I don't think this is used anywhere, cant find any references in frontend code.")]
        [HttpGet("{imageName}")]
        [Authorize]
        public IActionResult ImageExists(string imageName)
        {
            return Ok(System.IO.File.Exists(ImageDirectory + "/" + imageName));
        }

        [Obsolete("2024: I don't think this is used anywhere, cant find any references in frontend code. GetBilde is used instead.")]
        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult DownloadBilde(int personalId)
        {
            var bilde = _dbSet.Find(personalId);
            if (bilde != null)
            {
                var imagePath = ImageDirectory + "/" + bilde.sha1 + "." + bilde.filetype;
                if (System.IO.File.Exists(imagePath))
                {
                    // TODO: FIX THIS
                    /*Configuration.Default.AddImageFormat(new JpegFormat());
                    Configuration.Default.AddImageFormat(new PngFormat());
                    Image<SixLabors.ImageSharp.Rgba32> image = Image.Load(imagePath);
                    using (MemoryStream m = new MemoryStream())
                    {
                        image.Save(m, image.CurrentImageFormat);
                        string typeOut = "image/jpeg";
                        if (bilde.filetype == "png")
                        {
                            typeOut = "image/png";
                        }
                        string personalName = _context.personal.Find(bilde.id_personal).GetFullName();
                        FileContentResult result = new FileContentResult(m.ToArray(), typeOut)
                        {
                            FileDownloadName = personalName + " - Profilbilde"
                        };
                        return result;
                    }*/
                }
            }
            return NoContent();
        }

        [HttpGet("{personalId:int}/{thumb:bool}")]
        [Authorize]
        public async Task<ActionResult<Image>> GetBilde(int personalId, bool thumb)
        {
            try
            {
                var bilde = await _dbSet.FindAsync(personalId);
                if (bilde == null) return NotFound(EntityDoesNotExist);
                
                return Ok(await GetImageSasFromAzureBlob(bilde.sha1 + "." + bilde.filetype));
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Failed to get image");
                return BadRequest(UnknownError + " " + e.Message);
            }
        }

        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult Remove(int personalId)
        {
            var bilde = _dbSet.Find(personalId);

            // Check if entity exists
            if (bilde == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            var filePath = ImageDirectory + "/" + bilde.sha1 + "." + bilde.filetype;
            var thumbPath = ImageDirectory + "/" + bilde.sha1 + "THUMB." + bilde.filetype;
            System.IO.File.Delete(filePath);
            System.IO.File.Delete(thumbPath);
            _dbSet.Remove(bilde);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        /// <summary>
        /// Creates a shared access signature for the image in Azure Blob Storage
        /// This SaS token is used to access the image from the frontend.
        /// </summary>
        /// <param name="blobId">The id of the image stored in azure blob storage</param>
        /// <returns></returns>
        private Task<Image> GetImageSasFromAzureBlob(string blobId)
        {
            var blobServiceClient = GetBlobServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient("images");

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
                _configuration.GetSection("Keys")
                    .GetValue<string>("AzureBlobStorage")
            );
            
            var uriBuilder = new BlobUriBuilder(blobClient.Uri)
            {
                Sas = sasBuilder.ToSasQueryParameters(
                    storageSharedKeyCredential
                ),
            };
            
            return Task.FromResult(new Image(uriBuilder.ToUri().ToString()));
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

        /// <summary>
        /// Uploads to Azure Blob Storage and returns the file extension of the uploaded file.
        /// Ex: ".png", ".jpg"
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns>".png" or ".jpg" for example</returns>
        private async Task<string?> UploadHttpFormFileToAzure(string fileName)
        {
            var blobServiceClient = GetBlobServiceClient();
            var containerClient = blobServiceClient.GetBlobContainerClient("images");

            string? fileExtension = null;
            if (ModelState.IsValid)
            {
                var files = HttpContext.Request.Form.Files;

                var image = files.FirstOrDefault();
                if (image != null && image.Length > 0)
                {
                    fileExtension = Path.GetExtension(image.FileName);
                    var imageName = fileName + fileExtension;
                    
                    await containerClient.UploadBlobAsync(imageName, image.OpenReadStream());
                }
            }
            else
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
                foreach (var error in errors)
                {
                    _logger.LogError("ModelValue is invalid, {ErrorMsg}", error.ErrorMessage);
                }
            }

            return fileExtension;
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
                    "Failed to get BlobServiceClient using connection string: \'{ConnectionStringStart}\'...\'{ConnectionStringEnd}\'",
                    connectionString[..5],
                    connectionString[^5..]
                );
                throw;
            }
        }
    }
}