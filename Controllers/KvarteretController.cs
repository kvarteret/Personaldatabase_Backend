using KvarteretBackend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Controllers
{
    public class KvarteretController : Controller
    {
        protected KvarteretDBContext _context;

        public KvarteretController(KvarteretDBContext context) { 
            this._context = context;
        }
    }
}