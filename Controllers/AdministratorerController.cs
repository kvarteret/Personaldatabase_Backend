using System.Collections.Generic;
using System.Linq;
using KvarteretBackend.Models;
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

        public AdministratorerController(KvarteretDBContext context) : base(context) {
            this.dbSet = _context.Administratorer;
        }

        [HttpPost]
        public EntityEntry Add([FromBody]string json)
        {
            Administratorer entity = JsonConvert.DeserializeObject<Administratorer>(json);
            var result = dbSet.Add(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpPost]
        public EntityEntry Update([FromBody]string json)
        {
            Administratorer entity = JsonConvert.DeserializeObject<Administratorer>(json);
            var result = dbSet.Update(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{id:int}")]
        public Administratorer Get(int id)
        {
            return dbSet.Where(x => (x.id == id)).ToList()[0];
        }

        [HttpGet]
        public List<Administratorer> GetAll(int id)
        {
            return dbSet.ToList();
        }

        [HttpGet("{id:int}")]
        public EntityEntry Remove(int id)
        {
            var entity = Get(id);
            var result = dbSet.Remove(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{administratorId:int/gruppeId:int")]
        public EntityEntry AddRestriction(int administratorId, int gruppeId) 
        {
            var result = _context.Administrator_Restriksjoner.Add(new Administrator_Restriksjoner(administratorId, gruppeId));
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{administratorId:int/gruppeId:int")]
        public EntityEntry RemoveRestriction(int administratorId, int gruppeId) 
        {
            var result = _context.Administrator_Restriksjoner.Remove(new Administrator_Restriksjoner(administratorId, gruppeId));
            _context.SaveChanges();
            return result;
        }
    }
}