using Azure.Storage.Blobs.Models;
using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Auth;
using Microsoft.WindowsAzure.Storage.Blob;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure;
using Azure.Identity;
using Azure.Storage.Sas;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalBildeController : DatabaseController
    {
        private readonly DbSet<Personal_Bilde> _dbSet;
        private readonly IEmailSender _emailSender;
        private const string IMAGE_DIRECTORY = "img";

        public PersonalBildeController(
            IEmailSender emailSender,
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory) : base(context, userManager, authService, loggerFactory)
        {
            this.CreateDirectory();
            this._emailSender = emailSender;
            this._dbSet = _context.personal_bilde;
        }

        private void CreateDirectory()
        {
            if (!Directory.Exists(IMAGE_DIRECTORY))
            {
                Directory.CreateDirectory(IMAGE_DIRECTORY);
            }
        }

        [HttpPost("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public async Task<IActionResult> Upload(int personalId)
        {
            string filename = "INVALID_PATH";
            bool entityExists = false;

            Personal_Bilde bilde = _dbSet.Find(personalId);
            if (bilde != null)
            {
                entityExists = true;
                filename = bilde.sha1;
                if (System.IO.File.Exists(IMAGE_DIRECTORY + "/" + filename + "." + bilde.filetype))
                {
                    System.IO.File.Delete(filename);
                }
            }
            if (!entityExists)
            {
                var chars = "abcdef0123456789";
                var stringChars = new char[40];
                var random = new Random();
                for (int i = 0; i < stringChars.Length; i++)
                {
                    stringChars[i] = chars[random.Next(chars.Length)];
                }
                filename = new String(stringChars);
            }

            string filetype = await UploadToAzure(filename);
            if (filetype != null)
            {
                if (!entityExists)
                {
                    _dbSet.Add(new Personal_Bilde(personalId, filename, filetype.Substring(1)));
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        System.IO.File.Delete(IMAGE_DIRECTORY + "/" + filename + filetype);
                        return BadRequest(UnknownError);
                    }
                }
                else
                {
                    bilde.filetype = filetype.Substring(1);
                    _context.SaveChanges();
                }
                return Ok();
            }
            return BadRequest(UnknownError);
        }

        [HttpGet("{imageName}")]
        [Authorize]
        public IActionResult ImageExists(string imageName)
        {
            return Ok(System.IO.File.Exists(IMAGE_DIRECTORY + "/" + imageName));
        }

        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Gruppeadmin)]
        public IActionResult DownloadBilde(int personalId)
        {
            Personal_Bilde bilde = _dbSet.Find(personalId);
            if (bilde != null)
            {
                string imagePath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "." + bilde.filetype;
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
        public IActionResult GetBilde(int personalId, bool thumb)
        {
            try
            {
                // Find image in personal_bilde table
                Personal_Bilde bilde = _dbSet.Find(personalId);
                return Ok(GetImageFromAzureBlob(bilde.sha1 + "." + bilde.filetype));
                if (bilde != null)
                {
                    string imagePath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "." + bilde.filetype;

                    // Check if imagepath is a valid file
                    if (System.IO.File.Exists(imagePath))
                    {
                        // Load the image using ImageSharp
                        Image<SixLabors.ImageSharp.PixelFormats.Rgba32> image = Image.Load(imagePath);

                        // Resize to proper size
                        if (thumb)
                        {
                            const int size = 30;
                            image.Mutate(i => i.Resize(size, size));
                        }
                        else
                        {
                            const int size = 200;
                            image.Mutate(i => i.Resize(size, size));
                        }

                        // Save to a stream and return base64 to client
                        // Don't think this is the best method
                        // Streaming the image data would be better?
                        using (MemoryStream m = new MemoryStream())
                        {
                            SixLabors.ImageSharp.Formats.IImageFormat imageFormat;
                            if (bilde.filetype.Equals("jpg"))
                            {
                                imageFormat = JpegFormat.Instance;
                            }
                            else if (bilde.filetype.Equals("png"))
                            {
                                imageFormat = PngFormat.Instance;
                            }
                            else
                            {
                                // Just PNG and JPG is supported for some reason
                                throw new InvalidDataException();
                            }

                            // Rewrite front-end to just take the base64String and put it to the image, instead of making a new Bilde?
                            return Ok(new Bilde(image.ToBase64String(imageFormat), bilde.filetype));
                        }

                    }
                }
            }
            catch (Exception e)
            {
                _logger.LogWarning(100, e.Message);
                return NoContent();
            }

            return NoContent();
        }

        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult Remove(int personalId)
        {
            Personal_Bilde bilde = _dbSet.Find(personalId);

            // Check if entity exists
            if (bilde == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            string filePath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "." + bilde.filetype;
            string thumbPath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "THUMB." + bilde.filetype;
            System.IO.File.Delete(filePath);
            System.IO.File.Delete(thumbPath);
            _dbSet.Remove(bilde);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        private string GetImageFromAzureBlob(string blobId)
        {

            StorageCredentials storageCredentials = new StorageCredentials("personaldatabasen", "WN19aRjvEjHYwwHbtm/MbU7JHpqU15O2CT/3S8pVZF9n2BkDcmcoL0zBQasIwDlyvU7M81DgHrbAn3yYiH02hQ==");

            CloudStorageAccount storageAccount = new CloudStorageAccount(storageCredentials, true);

            // Create the blob client.
            CloudBlobClient blobClient = storageAccount.CreateCloudBlobClient();

            // Get reference to the blob container by passing the name by reading the value from the configuration (appsettings.json)
            CloudBlobContainer container = blobClient.GetContainerReference("images");

            CloudBlockBlob blockBlob = container.GetBlockBlobReference(blobId);

            SharedAccessBlobPolicy adHocSAS = new SharedAccessBlobPolicy()
            {
                // When the start time for the SAS is omitted, the start time is assumed to be the time when the storage service receives the request.
                // Omitting the start time for a SAS that is effective immediately helps to avoid clock skew.
                SharedAccessExpiryTime = DateTime.UtcNow.AddHours(24),
                Permissions = SharedAccessBlobPermissions.Read
            };

            // Generate the shared access signature on the container, setting the constraints directly on the signature.
            string sasBlobToken = blockBlob.GetSharedAccessSignature(adHocSAS);

            return "{\"filetype\":\"azure\", \"url\":\"" + blockBlob.Uri + sasBlobToken + "\"}";
        }

        private async Task<string> UploadToAzure(string fileName)
        {
            StorageCredentials storageCredentials = new StorageCredentials("personaldatabasen", "WN19aRjvEjHYwwHbtm/MbU7JHpqU15O2CT/3S8pVZF9n2BkDcmcoL0zBQasIwDlyvU7M81DgHrbAn3yYiH02hQ==");

            CloudStorageAccount storageAccount = new CloudStorageAccount(storageCredentials, true);

            // Create the blob client.
            CloudBlobClient blobClient = storageAccount.CreateCloudBlobClient();

            // Get reference to the blob container by passing the name by reading the value from the configuration (appsettings.json)
            CloudBlobContainer container = blobClient.GetContainerReference("images");


            string ext = null;
            if (ModelState.IsValid)
            {
                var files = HttpContext.Request.Form.Files;

                var image = files[0];
                if (image != null && image.Length > 0)
                {
                    ext = System.IO.Path.GetExtension(image.FileName);

                    var imageStream = image.OpenReadStream();

                    string tempImagePath = fileName + ext;
                    // Get the reference to the block blob from the container
                    CloudBlockBlob blockBlob = container.GetBlockBlobReference(tempImagePath);

                    // Upload the file
                    await blockBlob.UploadFromStreamAsync(imageStream, imageStream.Length);

                }
            }
            else
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
            }

            return ext;
        }

        private async Task<string> UploadImage(string filename)
        {
            string ext = null;
            if (ModelState.IsValid)
            {
                var files = HttpContext.Request.Form.Files;

                var image = files[0];
                if (image != null && image.Length > 0)
                {
                    ext = System.IO.Path.GetExtension(image.FileName);

                    string tempImagePath = IMAGE_DIRECTORY + "/" + filename + ext;

                    using (var fileStream = new FileStream(tempImagePath, FileMode.Create))
                    {
                        await image.CopyToAsync(fileStream);
                    }
                }
            }
            else
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
            }

            return ext;
        }
    }
}