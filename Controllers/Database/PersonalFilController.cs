using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Http;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class PersonalFilController : DatabaseController
    {
        private DbSet<PersonalFil> _dbSet;
        private const string FILE_DIRECTORY = "files";

        public PersonalFilController(KvarteretDbContext context) : base(context)
        {
            this._dbSet = _context.Personal_Fil;
        }

        [HttpPost("{personalId:int}")]
        public async Task<IActionResult> Upload(int personalId)
        {
            var file = HttpContext.Request.Form.Files[0];

            if (_dbSet.Where(x => x.filename == file.FileName).Count() == 0)
            {
                string directory = FILE_DIRECTORY + "/" + personalId;
                Directory.CreateDirectory(directory);
                PersonalFil fil = new PersonalFil(personalId, file.FileName, System.IO.Path.GetExtension(file.FileName).Substring(1));
                if (await UploadFile(file, directory))
                {
                    _dbSet.Add(fil);
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        System.IO.File.Delete(directory + "/" + file.FileName + System.IO.Path.GetExtension(file.FileName));
                        return BadRequest(UnknownError);
                    }
                    return Ok();
                }
                return BadRequest("Upload failed");
            }
            return BadRequest("File already exists");
        }

        [HttpPost("{id:int}")]
        public async Task<IActionResult> Replace(int id)
        {
            var file = HttpContext.Request.Form.Files[0];

            PersonalFil fil = _dbSet.Find(id);
            if (fil != null)
            {
                string directory = FILE_DIRECTORY + "/" + fil.id_personal;
                System.IO.File.Delete(directory + "/" + fil.filename + "." + fil.filetype);
                if (await UploadFile(file, directory))
                {
                    fil.filename = file.FileName;
                    fil.filetype = System.IO.Path.GetExtension(file.FileName).Substring(1);
                    _dbSet.Update(fil);
                    var result = _context.SaveChanges();
                    if (result == 0)
                    {
                        System.IO.File.Delete(directory + "/" + file.FileName + System.IO.Path.GetExtension(file.FileName));
                        return BadRequest(UnknownError);
                    }
                    return Ok();
                }
                return BadRequest("Upload failed");
            }
            return BadRequest("Trying to replace nonexistent file");
        }

        [HttpGet("{personalId:int}")]
        public List<PersonalFil> GetAll(int personalId)
        {
            return _dbSet.Where(entity => (entity.id_personal == personalId)).ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult GetFile(int id)
        {
            PersonalFil fil = _dbSet.Find(id);
            if (fil != null)
            {
                string directory = FILE_DIRECTORY + "/" + fil.id_personal;
                string filePath = directory + "/" + fil.filename + "." + fil.filetype;
                if (System.IO.File.Exists(filePath))
                {
                    string typeOut = "image/jpeg";
                    if (fil.filetype == "png")
                    {
                        typeOut = "image/png";
                    }
                    if (fil.filetype == "pdf")
                    {
                        typeOut = "application/pdf";
                    }

                    string personalName = _context.Personal.Find(fil.id_personal).GetFullName();

                    FileContentResult result = new FileContentResult(System.IO.File.ReadAllBytes(filePath), typeOut)
                    {
                        FileDownloadName = personalName + fil.filename
                    };
                    return result;
                }
            }
            return NoContent();

        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            PersonalFil fil = _dbSet.Find(id);

            // Check if entity exists
            if (fil == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            string directory = FILE_DIRECTORY + "/" + fil.id_personal;
            string filePath = directory + "/" + fil.filename + "." + fil.filetype;
            System.IO.File.Delete(filePath);
            _dbSet.Remove(fil);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }


        private async Task<bool> UploadFile(IFormFile file, string directory)
        {
            bool result = false;
            if (file != null && file.Length > 0)
            {
                string ext = System.IO.Path.GetExtension(file.FileName);
                string filePath = directory + "/" + file.FileName + ext;

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                    result = true;
                }
            }
            else
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors);
            }

            return result;
        }

    }
}
