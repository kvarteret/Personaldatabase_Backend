using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.GenericModels;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Repositories;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Identity;

namespace KvarteretBackend.Services
{
    public class PersonalKortInfoService : IPersonalKortInfoService
    {
        private const string PersonalKortNotFound = "There is no personalKort for you user.";

        private readonly IPersonalRepository _personalRepository;
        private readonly UserManager<ApplicationUser> _userManager;

        public PersonalKortInfoService(IPersonalRepository personalRepository, UserManager<ApplicationUser> userManager)
        {
            _personalRepository = personalRepository;
            _userManager = userManager;
        }

        public async Task<ServiceResult<PersonalKortInfo>> GetForUserAsync(string username)
        {
            var user = await _userManager.FindByNameAsync(username);
            if (user == null)
            {
                return ServiceResult<PersonalKortInfo>.BadRequest(PersonalKortNotFound);
            }

            var personal = await _personalRepository.GetPersonalWithHistorieByEmailAsync(user.Email);
            if (personal == null) return ServiceResult<PersonalKortInfo>.BadRequest(PersonalKortNotFound);

            var lastHistorie = personal.historie.OrderByDescending(h => h.semester).FirstOrDefault();

            var personalKortInfo = new PersonalKortInfo()
            {
                fornavn = personal.fornavn,
                etternavn = personal.etternavn,
                epost = personal.epost,
                fodselsdato = personal.fodselsdato,
                gruppenavn = lastHistorie?.gruppe.navn,
                semester = lastHistorie?.semester ?? 0,
                pingvinpoeng = personal.historie.Select(h => h.verv.pingvinpoeng).Sum(),
                id = personal.id,
                dagensOrd = DagensOrd.GetDagensOrd()
            };

            return ServiceResult<PersonalKortInfo>.Ok(personalKortInfo);
        }
    }
}
