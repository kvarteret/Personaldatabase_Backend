using KvarteretBackend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Controllers
{
    public class KvarteretController : Controller
    {
        protected KvarteretDBContext _context;

        protected const string UnprocessableJSON = "422: The entity is semantically unprocessable. Review JSON content.";
        protected const string EntityAlreadyExists = "409: An entity with this username already exists.";
        protected const string EntityDoesNotExist = "404: No entity with this ID exists.";
        protected const string EntityRemoveFailed = "400: Failed to remove entity.";
        protected const string UnknownError = "400: Unknown Error.";

        public KvarteretController(KvarteretDBContext context) { 
            this._context = context;
        }
    }
}