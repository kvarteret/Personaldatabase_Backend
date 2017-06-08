using System;
using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Data;
using KvarteretBackend.Models;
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
        private DbSet<Administratorer> dbSet;

        public AdministratorerController(KvarteretDBContext context) : base(context)
        {
            this.dbSet = _context.Administratorer;
        }

        [HttpPost]
        public IActionResult Add([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Administratorer>(json);
            dbSet.Add(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpPost]
        public IActionResult Update([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<Administratorer>(json);
            dbSet.Update(entity);
            var result = _context.SaveChanges();
            if (result == 0) return StatusCode(422, entity);
            return Ok();
        }

        [HttpGet("{id:int}")]
        public Administratorer Get(int id)
        {
            return dbSet.Find(id);
        }

        [HttpGet]
        public List<Administratorer> GetAll()
        {
            return dbSet.Select(entity => new Administratorer(entity.id, entity.brukernavn, entity.navn, entity.logintype, entity.epost)).ToList();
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
            return Ok();
        }

        [HttpPost]
        public IActionResult ResetPassword([FromBody]string json)
        {
            var entity = JsonConvert.DeserializeObject<LoginModel>(json);
            var result = dbSet.Where(a => a.brukernavn == entity.Username);
            if (result.Count() == 0) return NotFound();
            var admin = result.Single();
            if (!entity.PasswordAsSha1().Equals(admin.passord_sha1)) return Unauthorized();
            return Ok();
        }
    }
}