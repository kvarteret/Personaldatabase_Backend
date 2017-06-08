using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
using KvarteretBackend.Services;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class AdministratorerController : KvarteretController
    {
        private readonly IEmailSender _emailSender;
        public readonly DbSet<Administratorer> dbSet;

        public AdministratorerController(KvarteretDBContext context, IEmailSender emailSender) : base(context)
        {
            this._emailSender = emailSender;
            this.dbSet = _context.Administratorer;
        }

        [HttpPost]
        public IActionResult Add([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Administratorer>(json);

            // Check if username is taken
            if (dbSet.Where(e => e.brukernavn.Equals(entity.brukernavn)).Count() != 0) return StatusCode(409, EntityAlreadyExists);

            // Convert password to hash
            entity.passord_sha1 = PasswordUtil.PasswordAsSha1(entity.passord);
            
            // Add entity and check for failure
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, UnprocessableJSON);

            return Ok(entity.id);
        }

        [HttpPost]
        public IActionResult Update([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Administratorer>(json);

            // Check if entity exists
            if (dbSet.Where(e => e.brukernavn.Equals(entity.brukernavn)).Count() == 0) return NotFound(EntityDoesNotExist);

            // Convert password to hash
            entity.passord_sha1 = PasswordUtil.PasswordAsSha1(entity.passord);

            // Update entity and check for failure
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, UnprocessableJSON);

            return Ok();
        }

        [HttpGet("{id:int}")]
        public AdminViewModel Get(int id)
        {
            return dbSet.Select(entity => new AdminViewModel(entity.id, entity.brukernavn, entity.navn, entity.status, entity.logintype, entity.epost))
            .Where(entity => (entity.id == id))
            .Single();
        }

        [HttpGet]
        public List<AdminViewModel> GetAll()
        {
            return dbSet.Select(entity => new AdminViewModel(entity.id, entity.brukernavn, entity.navn, entity.status, entity.logintype, entity.epost)).ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            var entity = dbSet.Find(id);

            // Check if entity exists
            if (entity == null) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(400, UnknownError);
            
            return Ok();
        }

        [HttpGet("{administratorId:int}/{gruppeId:int}")]
        public IActionResult AddRestriction(int administratorId, int gruppeId)
        {
            var entity = new Administrator_Restriksjoner(administratorId, gruppeId);

            // Check if entity exists
            if (_context.Administrator_Restriksjoner.Where(e => (e.id_administrator == administratorId && e.id_gruppe == gruppeId)).Count() != 0) return StatusCode(409, EntityAlreadyExists);

            // Add entity and check for failure
            _context.Administrator_Restriksjoner.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(400, UnknownError);

            return Ok();
        }

        [HttpGet("{administratorId:int}/{gruppeId:int}")]
        public IActionResult RemoveRestriction(int administratorId, int gruppeId)
        {
            var entity = new Administrator_Restriksjoner(administratorId, gruppeId);

            // Check if entity exists
            if (_context.Administrator_Restriksjoner.Where(e => (e.id_administrator == administratorId && e.id_gruppe == gruppeId)).Count() == 0) return NotFound(EntityDoesNotExist);

            // Remove entity and check for failure
            _context.Administrator_Restriksjoner.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(400, UnknownError);

            return Ok();
        }

        [HttpPost]
        public IActionResult Login([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<LoginModel>(json);

            // Check if entity exits
            var result = dbSet.Where(a => a.brukernavn == entity.Username);
            if (result.Count() == 0) return NotFound(EntityDoesNotExist);
            var admin = result.Single();

            // Check if password is valid
            if (!entity.PasswordAsSha1().Equals(admin.passord_sha1)) return Unauthorized();

            return Ok(admin.id);
        }

        [HttpGet("{brukernavn}")]
        public IActionResult ResetPassword(string brukernavn)
        {
            // Check if entity exists
            var result = dbSet.Where(a => a.brukernavn == brukernavn);
            if (result.Count() == 0) return NotFound(EntityDoesNotExist);
            var admin = result.Single();

            // Create and hash a new password
            var newPassword = PasswordUtil.CreatePassword();
            admin.passord_sha1 = PasswordUtil.PasswordAsSha1(newPassword);

            // Update entity and check for failure
            dbSet.Update(admin);
            var updateResult = _context.SaveChanges();
            if (updateResult == 0) return StatusCode(400, UnknownError);

            // Send new password to registered email
            _emailSender.SendEmailAsync(admin.epost, "Nytt passord", "Ditt nye passord er satt til: " + newPassword);

            return Ok();
        }
    }
}