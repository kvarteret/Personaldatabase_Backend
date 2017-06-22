using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Filters;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Authorization;
using KvarteretBackend.Authorization;
using KvarteretBackend.Controllers.Identity;

namespace KvarteretBackend.Controllers.Database
{
    [Route("api/[controller]/[action]")]
    public class GrupperController : DatabaseController
    {
        private DbSet<Grupper> _dbSet;
        private UserManager<User> _userManager;

        public GrupperController(KvarteretDbContext context, UserManager<User> userManager) : base(context)
        {
            this._dbSet = _context.Grupper;
            this._userManager = userManager;
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Add([FromBody] GrupperAddModel model)
        {
            var entity = model.ToEntity();

            // Add entity and check for failure
            var addRes = _dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok(entity.id);
        }

        [HttpPost]
        [ValidateModel]
        public IActionResult Update([FromBody] GrupperUpdateModel model)
        {
                var entity = _dbSet.AsNoTracking().Where(e => e.id == model.id).FirstOrDefault();

                // Check if entity exists
                if (entity == null) return NotFound(EntityDoesNotExist);

                // Update the entity based on the model
                entity = model.UpdateEntityFromModel(entity);

                // Update entity and check for failure
                _dbSet.Update(entity);
                var result = _context.SaveChanges();
                if (result == 0) return BadRequest(UnknownError);

                return Ok();
          
        }

        [HttpGet("{id:int}")]
        public Grupper Get(int id)
        {
            return _dbSet.Find(id);
        }

        [HttpGet]
        public List<Grupper> GetAll()
        {
            return _dbSet.OrderBy(x => x.navn).ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            var entity = Get(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        //ADMINS
        [HttpGet("{gruppeId:int}")]
        public List<Grupper_Admin_Kobling> GetAssociatedGruppeadmins(int gruppeId)
        {
            return _context.Grupper_Admin_Kobling.Where(x => x.id_gruppe == gruppeId).ToList();
        }

        [HttpGet("{gruppeId:int}")]
        public List<Grupper_Admin_Kobling> GetAssociatedGrupper(int userId)
        {
            return _context.Grupper_Admin_Kobling.Where(x => x.id_user == userId).ToList();
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        public async Task<IActionResult> AddGroupAdmin(int gruppeId, int userId)
        {
            var groupExist = _dbSet.AsNoTracking().Where(e => e.id == gruppeId).Any();
            if (!groupExist) return NotFound(EntityDoesNotExist + " No such group.");

            var userExist = await _userManager.FindByIdAsync(userId.ToString()) != null;
            if (!userExist) return NotFound(EntityDoesNotExist + " No such user.");

            var exist = _context.Grupper_Admin_Kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_user == userId)).Any();

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);

            var entity = new Grupper_Admin_Kobling(userId, gruppeId);

            // Add connection and check for failure
            _context.Grupper_Admin_Kobling.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{userId:int}")]
        public IActionResult RemoveGroupAdmin(int gruppeId, int userId)
        {
            var exist = _context.Grupper_Admin_Kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_user == userId)).Any();

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            var entity = new Grupper_Admin_Kobling(userId, gruppeId);

            // Remove connection and check for failure
            _context.Grupper_Admin_Kobling.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{userId:int}")]
        public IActionResult RemoveGroupsFromAdmin(int userId)
        {
            var exist = _context.Grupper_Admin_Kobling.AsNoTracking().Where(e => (e.id_user == userId)).Any();

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            // Remove connection and check for failure
            _context.Grupper_Admin_Kobling.ToList().RemoveAll(e => (e.id_user == userId));
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }


        //KURS
        [HttpGet("{gruppeId:int}")]
        public List<Kurs> GetAssociatedKurs(int gruppeId)
        {
            List<Grupper_Kurs_Kobling> koblinger = _context.Grupper_Kurs_Kobling.Where(x => x.id_gruppe == gruppeId).ToList();
            return koblinger.Select(x => _context.Kurs.Find(x.id_kurs)).ToList();
        }

        

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        public IActionResult AddGroupKurs(int gruppeId, int kursId)
        {
            var exist = _context.Grupper_Kurs_Kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_kurs == kursId)).Any();

            // Check if connection exist
            if (exist) return Conflict(EntityAlreadyExists);
            
            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);

            // Add connection and check for failure
            _context.Grupper_Kurs_Kobling.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }

        [HttpGet("{gruppeId:int}/{kursId:int}")]
        public IActionResult RemoveGroupKurs(int gruppeId, int kursId)
        {
            var exist = _context.Grupper_Kurs_Kobling.AsNoTracking().Where(e => (e.id_gruppe == gruppeId && e.id_kurs == kursId)).Any();

            // Check if connection exist
            if (!exist) return NotFound(EntityDoesNotExist);

            var entity = new Grupper_Kurs_Kobling(kursId, gruppeId);
            
            // Remove connection and check for failure
            _context.Grupper_Kurs_Kobling.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return BadRequest(UnknownError);

            return Ok();
        }
    }
}