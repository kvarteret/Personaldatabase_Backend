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
    public class HistorieController : KvarteretController
    {
        private DbSet<Historie> dbSet;

        public HistorieController(KvarteretDBContext context) : base(context) {
            this.dbSet = _context.Historie;
        }

        [HttpPost]
        public EntityEntry Add([FromBody]string json)
        {
            Historie entity = JsonConvert.DeserializeObject<Historie>(json);
            var result = dbSet.Add(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpPost]
        public EntityEntry Update([FromBody]string json)
        {
            Historie entity = JsonConvert.DeserializeObject<Historie>(json);
            var result = dbSet.Update(entity);
            _context.SaveChanges();
            return result;
        }

        [HttpGet("{id:int}")]
        public Historie Get(int id)
        {
            return dbSet.Where(x => (x.id == id)).ToList()[0];
        }

        [HttpGet]
        public List<Historie> GetAll(int id)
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