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
    public class GrupperController : KvarteretController
    {
        private DbSet<Grupper> dbSet;

        public GrupperController(KvarteretDBContext context) : base(context) {
            this.dbSet = _context.Grupper;
        }

        [HttpPost]
        public EntityEntry Add([FromBody]string json)
        {
            Grupper entity = JsonConvert.DeserializeObject<Grupper>(json);
            var result = dbSet.Add(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpPost]
        public EntityEntry Update([FromBody]string json)
        {
            Grupper entity = JsonConvert.DeserializeObject<Grupper>(json);
            var result = dbSet.Update(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{id:int}")]
        public Grupper Get(int id)
        {
            return dbSet.Where(x => (x.id == id)).ToList()[0];
        }

        [HttpGet]
        public List<Grupper> GetAll(int id)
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

        [HttpGet("{gruppeId:int/kursId:int")]
        public EntityEntry AddConnection(int gruppeId, int kursId) 
        {
            var result = _context.Grupper_Kurs_Kobling.Add(new Grupper_Kurs_Kobling(kursId, gruppeId));
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{gruppeId:int/kursId:int")]
        public EntityEntry RemoveConnection(int gruppeId, int kursId) 
        {
            var result = _context.Grupper_Kurs_Kobling.Remove(new Grupper_Kurs_Kobling(kursId, gruppeId));
            _context.SaveChanges();
            return result;
        }
    }
}