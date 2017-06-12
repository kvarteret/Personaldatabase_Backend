using KvarteretBackend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Controllers
{
    public class KvarteretController : Controller
    {
        protected const string EntityAlreadyExists = "409: An entity with this username already exist.";
        protected const string EntityDoesNotExist = "404: No entity with this ID exist.";
        protected const string ErrorsInJSONInput = "400: Errors in JSON input.";
        protected const string UnknownError = "400: Unknown Error.";

        public KvarteretController() { }

        #region Helpers

        protected IActionResult Conflict() {
            return StatusCode(409);
        }

        protected IActionResult Conflict(object value) {
            return StatusCode(409, value);
        }

        protected IActionResult Forbidden() {
            return StatusCode(403);
        }

        protected IActionResult Forbidden(object value) {
            return StatusCode(403, value);
        }

        #endregion
    }
}