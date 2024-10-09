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
using KvarteretBackend.Services;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalBildeController : DatabaseController
    {
        private readonly DbSet<Personal_Bilde> _dbSet;
        private const string ImageDirectory = "img";
        private readonly IPersonalBildeService _personalBildeService;

        public PersonalBildeController(
            KvarteretDbContext context,
            UserManager<ApplicationUser> userManager,
            IAuthorizationService authService,
            ILoggerFactory loggerFactory, IPersonalBildeService personalBildeService) : base(context, userManager, authService, loggerFactory)
        {
            _personalBildeService = personalBildeService;
            CreateDirectory();
            _dbSet = _context.personal_bilde;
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

        [HttpGet("{personalId:int}/{thumb:bool}")]
        [Authorize]
        public async Task<ActionResult<Image>> GetBilde(int personalId, bool thumb)
        {
            try
            {
                var sasUrl = await _personalBildeService.GetImageSasFromPersonalId(personalId);
                if (sasUrl == null) return NotFound(EntityDoesNotExist);
                
                return Ok(sasUrl);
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
        /// Uploads to Azure Blob Storage and returns the file extension of the uploaded file.
        /// Ex: ".png", ".jpg"
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns>".png" or ".jpg" for example</returns>
        private async Task<string?> UploadHttpFormFileToAzure(string fileName)
        {
            string? fileExtension = null;
            if (ModelState.IsValid)
            {
                var image = HttpContext.Request.Form.Files.FirstOrDefault();
                if (image != null && image.Length > 0)
                {
                    fileExtension = Path.GetExtension(image.FileName);
                    var imageName = fileName + fileExtension;
                    
                    await _personalBildeService.UploadImage(imageName, image);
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
    }
}