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
    public class HistorieKursController : KvarteretController
    {
        private DbSet<Historie_Kurs> dbSet;

        public HistorieKursController(KvarteretDBContext context) : base(context) {
            this.dbSet = _context.Historie_Kurs;
        }

        [HttpPost]
        public EntityEntry Add([FromBody]string json)
        {
            Historie_Kurs entity = JsonConvert.DeserializeObject<Historie_Kurs>(json);
            var result = dbSet.Add(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpPost]
        public EntityEntry Update([FromBody]string json)
        {
            Historie_Kurs entity = JsonConvert.DeserializeObject<Historie_Kurs>(json);
            var result = dbSet.Update(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{id:int}")]
        public Historie_Kurs Get(int id)
        {
            return dbSet.Where(x => (x.id == id)).ToList()[0];
        }

        [HttpGet]
        public List<Historie_Kurs> GetAll(int id)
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