using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend;
using KvarteretBackend.Models;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace KvarteretBackend.Controllers
{
    [Route("api/[controller]/[action]")]
    public class PersonalController : Controller
    {
        private readonly KvarteretDBContext _context;

        public PersonalController(KvarteretDBContext context) {
            this._context = context;
        }

        [HttpPost]
        public bool Add([FromBody]string json)
        {
            Personal personal = JsonConvert.DeserializeObject<Personal>(json);
            var result = _context.Personal.Add(personal);
            _context.SaveChanges();
            return false;
        }

        [HttpPost]
        public bool Update([FromBody]string json)
        {
            Personal personal = JsonConvert.DeserializeObject<Personal>(json);
            var result = _context.Personal.Update(personal);
            _context.SaveChanges();
            return false;
        }

        [HttpGet("{id:int}")]
        public Personal Get(int id)
        {
            var personal = _context.Personal.Where(x => (x.id == id)).ToList();
            return personal[0];
        }

        [HttpGet]
        public List<Personal> GetAll(int id)
        {
            var personal = _context.Personal.ToList();
            return personal;
        }

        [HttpGet("{id:int}")]
        public bool Delete(int id)
        {   
            var personal = Get(id);
            var result = _context.Personal.Remove(personal);
            _context.SaveChanges();
            return false;
        }
    }
}