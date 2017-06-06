using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend;
using KvarteretBackend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class PaarorendeController : KvarteretController
    {
        private DbSet<Paarorende> dbSet;

        public PaarorendeController(KvarteretDBContext context) : base(context) { 
            this.dbSet = _context.Paarorende;
        }

        [HttpPost]
        public EntityEntry Add([FromBody]string json)
        {
            Paarorende entity = JsonConvert.DeserializeObject<Paarorende>(json);
            var result = dbSet.Add(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpPost]
        public EntityEntry Update([FromBody]string json)
        {
            Paarorende entity = JsonConvert.DeserializeObject<Paarorende>(json);
            var result = dbSet.Update(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{id:int}")]
        public Paarorende Get(int id)
        {
            return dbSet.Where(x => (x.id == id)).ToList()[0];
        }

        [HttpGet]
        public List<Paarorende> GetAll(int id)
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
    }
}