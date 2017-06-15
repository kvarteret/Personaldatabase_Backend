using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using ImageSharp;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;
using ImageSharp.Formats;
using ImageSharp.Processing;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalBildeController : DatabaseController
    {
        private DbSet<Personal_Bilde> _dbSet;
        private const string IMAGE_DIRECTORY = "img";

        public PersonalBildeController(KvarteretDbContext context) : base(context)
        {
            this._dbSet = _context.Personal_Bilde;
        }

        [HttpPost("{personalId:int}")]
        public async Task<IActionResult> Upload(int personalId)
        {
            string filename = "INVALID_PATH";
            bool entityExistsAlready = false;

            Personal_Bilde bilde = _dbSet.Find(personalId);
            if (bilde != null)
            {
                entityExistsAlready = true;
                filename =  bilde.sha1;
                if (System.IO.File.Exists(IMAGE_DIRECTORY + "/" + filename + "." + bilde.filetype))
                {
                    System.IO.File.Delete(filename);
                }
            }
            if (!entityExistsAlready)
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

            string filetype = await UploadImage(filename);
            if (filetype != null)
            {
                if (!entityExistsAlready)
                {
                    _dbSet.Add(new Personal_Bilde(personalId, filename, filetype.Substring(1)));
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        System.IO.File.Delete(IMAGE_DIRECTORY + "/" + filename + filetype);
                        return BadRequest(UnknownError);
                    }
                } else
                {
                    bilde.filetype = filetype.Substring(1);
                    _context.SaveChanges();
                }
                return Ok();
            }
            return BadRequest(UnknownError);
        }

        [HttpGet("{personalId:int}/{thumb:bool}")]
        public IActionResult GetBilde(int personalId, bool thumb)
        {
            Personal_Bilde bilde = _dbSet.Find(personalId);
            if (bilde != null)
            {
                string imagePath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "." + bilde.filetype;
                string thumbPath = IMAGE_DIRECTORY + "/" + bilde.sha1 + "THUMB." + bilde.filetype;
                if (System.IO.File.Exists(imagePath))
                {
                    string typeOut = "image/jpeg";
                    if (bilde.filetype == "png")
                    {
                        typeOut = "image/png";
                    }

                    if (thumb)
                    {
                        if (!System.IO.File.Exists(thumbPath))
                        {
                            const int size = 50;

                            Configuration.Default.AddImageFormat(new JpegFormat());
                            using (var input = System.IO.File.OpenRead(imagePath))
                            {
                                using (var output = System.IO.File.OpenWrite(thumbPath))
                                {
                                    var image = Image.Load(imagePath)
                                        .Resize(new ResizeOptions
                                        {
                                            Size = new Size(size, size),
                                            Mode = ResizeMode.Max
                                        });
                                    image.Save(output);
                                }
                            }
                        }
                        FileContentResult thumbResult = new FileContentResult(System.IO.File.ReadAllBytes(thumbPath), typeOut)
                        {
                            FileDownloadName = Path.GetFileName(imagePath)
                        };
                        return thumbResult;

                    }
                    FileContentResult result = new FileContentResult(System.IO.File.ReadAllBytes(imagePath), typeOut)
                    {
                        FileDownloadName = Path.GetFileName(imagePath)
                    };
                    return result;
                }
            }
            return NoContent();

        }

        [HttpGet("{personalId:int}")]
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