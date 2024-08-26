using KvarteretBackend.Authorization;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;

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
            CreateDirectory();
            this._emailSender = emailSender;
            this._dbSet = _context.personal_bilde;
        }

        private static void CreateDirectory()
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
            var filename = "INVALID_PATH";
            var entityExists = false;

            var bilde = await _dbSet.FindAsync(personalId);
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
                for (var i = 0; i < stringChars.Length; i++)
                {
                    stringChars[i] = chars[random.Next(chars.Length)];
                }
                filename = new string(stringChars);
            }

            var filetype = await UploadToAzure(filename);
            if (filetype != null)
            {
                if (!entityExists)
                {
                    _dbSet.Add(new Personal_Bilde(personalId, filename, filetype.Substring(1)));
                    var result = await _context.SaveChangesAsync();
                    if (result == 0)
                    {
                        System.IO.File.Delete(IMAGE_DIRECTORY + "/" + filename + filetype);
                        return BadRequest(UnknownError);
                    }
                }
                else
                {
                    bilde.filetype = filetype.Substring(1);
                    await _context.SaveChangesAsync();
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
            var bilde = _dbSet.Find(personalId);
            if (bilde != null)
            {
                var imagePath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "." + bilde.filetype;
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
                var bilde = _dbSet.Find(personalId);
                return Ok(GetImageSasFromAzureBlob(bilde.sha1 + "." + bilde.filetype));
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Failed to get image");
            }

            return NoContent();
        }

        [HttpGet("{personalId:int}")]
        [Authorize(Policy = AuthConstants.Admin)]
        public IActionResult Remove(int personalId)
        {
            var bilde = _dbSet.Find(personalId);

            // Check if entity exists
            if (bilde == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            var filePath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "." + bilde.filetype;
            var thumbPath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "THUMB." + bilde.filetype;
            System.IO.File.Delete(filePath);
            System.IO.File.Delete(thumbPath);
            _dbSet.Remove(bilde);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        private string GetImageSasFromAzureBlob(string blobId)
        {
            // Use Azure.Storage.Blobs v12 to get the image from Azure Blob Storage
            // using access keys

            throw new NotImplementedException("TODO: FIXME!");
            //
            // var blobServiceClient = new BlobServiceClient("CONNECTION_STRING");
            // var containerClient = blobServiceClient.GetBlobContainerClient("images");
            // var blobClient = containerClient.GetBlobClient(blobId);
            //
            // var sasBuilder = new BlobSasBuilder
            // {
            //     BlobContainerName = "images",
            //     BlobName = blobId,
            //     Resource = "b",
            //     StartsOn = DateTimeOffset.UtcNow,
            //     ExpiresOn = DateTimeOffset.UtcNow.AddHours(24),
            // };
            //
            // sasBuilder.SetPermissions(BlobSasPermissions.Read);
            //
            //
            //
            // var sasURI = containerClient.GenerateSasUri(sasBuilder);
            //
            // // Generate the shared access signature on the container, setting the constraints directly on the signature.
            // string sasBlobToken = blockBlob.GetSharedAccessSignature(adHocSAS);
            //
            // return "{\"filetype\":\"azure\", \"url\":\"" + blockBlob.Uri + sasBlobToken + "\"}";
        }

        private async Task<string> UploadToAzure(string fileName)
        {
            var blobServiceClient = new BlobServiceClient("CONNECTION_STRING");
            var containerClient = blobServiceClient.GetBlobContainerClient("images");


            string ext = null;
            if (ModelState.IsValid)
            {
                var files = HttpContext.Request.Form.Files;

                var image = files[0];
                if (image != null && image.Length > 0)
                {
                    ext = System.IO.Path.GetExtension(image.FileName);

                    var imageStream = image.OpenReadStream();

                    var imageName = fileName + ext;
                    
                    containerClient.UploadBlobAsync(imageName, imageStream);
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

            return ext;
        }
    }
}