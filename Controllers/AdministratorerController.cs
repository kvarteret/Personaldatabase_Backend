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
            entity.passord_sha1 = PasswordHashUtil.PasswordAsSha1(entity.passord);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Administratorer>(json);
            entity.passord_sha1 = PasswordHashUtil.PasswordAsSha1(entity.passord);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Administratorer Get(int id)
        {
            return dbSet.Select(entity => new Administratorer(entity.id, entity.brukernavn, entity.navn, entity.status, entity.logintype, entity.epost))
            .Where(entity => (entity.id == id))
            .Single();
        }

        [HttpGet]
        public List<Administratorer> GetAll()
        {
            return dbSet.Select(entity => new Administratorer(entity.id, entity.brukernavn, entity.navn, entity.status, entity.logintype, entity.epost)).ToList();
        }

        [HttpGet("{id:int}")]
        public IActionResult Remove(int id)
        {
            var entity = Get(id);
            if (entity == null) return NotFound();
            dbSet.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return NotFound();
            return Ok();
        }

        [HttpGet("{administratorId:int}/{gruppeId:int}")]
        public IActionResult AddRestriction(int administratorId, int gruppeId)
        {
            var entity = new Administrator_Restriksjoner(administratorId, gruppeId);
            _context.Administrator_Restriksjoner.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{administratorId:int}/{gruppeId:int}")]
        public IActionResult RemoveRestriction(int administratorId, int gruppeId)
        {
            var entity = new Administrator_Restriksjoner(administratorId, gruppeId);
            if (entity == null) return NotFound();
            _context.Administrator_Restriksjoner.Remove(entity);
            var result = _context.SaveChanges();
            if (result == 0) return NotFound();
            return Ok();
        }

        [HttpPost]
        public IActionResult Login([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<LoginModel>(json);
            var result = dbSet.Where(a => a.brukernavn == entity.Username);
            if (result.Count() == 0) return NotFound();
            var admin = result.Single();
            if (!entity.PasswordAsSha1().Equals(admin.passord_sha1)) return Unauthorized();
            return Ok(admin.id);
        }

        [HttpPost("{username}")]
        public IActionResult ResetPassword(string username)
        {
            var result = dbSet.Where(a => a.brukernavn == username);
            if (result.Count() == 0) return NotFound();
            var admin = result.Single();

            const string valid = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
            StringBuilder newPassword = new StringBuilder();
            Random rnd = new Random();
            int length = 10;
            while (0 < length--)
            {
                newPassword.Append(valid[rnd.Next(valid.Length)]);
            }

            admin.passord_sha1 = PasswordHashUtil.PasswordAsSha1(newPassword.ToString());
            dbSet.Update(admin);
            var updateResult = _context.SaveChanges();
            if (updateResult == 0) return StatusCode(500, admin);

            Console.WriteLine("newHash: " + newPassword);
            Console.WriteLine("newHash: " + admin.passord_sha1);

            _emailSender.SendEmailAsync(admin.epost, "Nytt passord", "Ditt nye passord er satt til: " + newPassword.ToString());

            return Ok();
        }
    }
}