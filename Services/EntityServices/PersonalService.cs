using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Repositories;
using KvarteretBackend.Utils;

namespace KvarteretBackend.Services
{
    public class PersonalService : IPersonalService
    {
        private const string EntityDoesNotExist = "404: No entity with this ID exist.";

        private readonly IPersonalRepository _personalRepository;

        public PersonalService(IPersonalRepository personalRepository)
        {
            _personalRepository = personalRepository;
        }

        public async Task<ServiceResult<int>> AddAsync(PersonalAddModel model)
        {
            var entity = model.ToEntity();

            if (await _personalRepository.EmailExistsAsync(entity.epost))
            {
                return ServiceResult<int>.Conflict("The email " + entity.epost + " already exists");
            }

            await _personalRepository.AddAsync(entity);
            var result = await _personalRepository.SaveChangesAsync();
            if (result == 0) return ServiceResult<int>.BadRequest();

            return ServiceResult<int>.Ok(entity.id);
        }

        public async Task<ServiceResult> UpdateAsync(PersonalUpdateModel model)
        {
            var entity = await _personalRepository.FindNoTrackingAsync(model.id);

            if (entity == null) return ServiceResult.NotFound(EntityDoesNotExist);

            entity = model.UpdateEntityFromModel(entity);

            _personalRepository.Update(entity);
            var result = await _personalRepository.SaveChangesAsync();
            if (result == 0) return ServiceResult.BadRequest();

            return ServiceResult.Ok();
        }

        public Task<Personal?> GetAsync(int id) => _personalRepository.FindAsync(id);

        public Task<List<PersonalListItemModel>> GetAllAsync() => _personalRepository.GetAllListItemsAsync();

        public async Task<ServiceResult> RemoveAsync(int id)
        {
            var entity = await _personalRepository.FindAsync(id);

            if (entity == null) return ServiceResult.NotFound(EntityDoesNotExist);

            var historieKurs = await _personalRepository.GetHistorieKursByPersonalAsync(id);
            if (historieKurs.Any())
            {
                _personalRepository.RemoveRange(historieKurs);
            }

            var historie = await _personalRepository.GetHistorieByPersonalAsync(id);
            if (historie.Any())
            {
                _personalRepository.RemoveRange(historie);
            }

            var personalKort = await _personalRepository.GetPersonalKortByPersonalAsync(id);
            if (personalKort.Any())
            {
                _personalRepository.RemoveRange(personalKort);
            }

            var personalFil = await _personalRepository.GetPersonalFilByPersonalAsync(id);
            if (personalFil.Any())
            {
                _personalRepository.RemoveRange(personalFil);
            }

            var personalBilde = await _personalRepository.GetPersonalBildeByPersonalAsync(id);
            if (personalBilde.Any())
            {
                _personalRepository.RemoveRange(personalBilde);
            }

            var paarorende = await _personalRepository.GetPaarorendeByPersonalAsync(id);
            if (paarorende.Any())
            {
                _personalRepository.RemoveRange(paarorende);
            }

            await _personalRepository.SaveChangesAsync();

            _personalRepository.Remove(entity);
            var result = await _personalRepository.SaveChangesAsync();
            if (result == 0) return ServiceResult.BadRequest();

            return ServiceResult.Ok();
        }

        public Task<int> GetPingvinSumAsync(int id) => _personalRepository.GetPingvinSumAsync(id);

        public async Task<List<HistorieListItemForPersonal>> GetAllGrupperAsync(int id)
        {
            var historie = await _personalRepository.GetHistorieByPersonalAsync(id);

            var result = new List<Historie>();
            foreach (var record in historie)
            {
                if (!HasGroupInList(record.id_gruppe, result))
                {
                    result.Add(record);
                }
            }

            return result.Select(GetForPersonModel).ToList();
        }

        public async Task<ServiceResult<int>> AddKortAsync(PersonalKortAddModel model)
        {
            var entity = model.ToEntity();

            await _personalRepository.AddPersonalKortAsync(entity);
            var result = await _personalRepository.SaveChangesAsync();
            if (result == 0) return ServiceResult<int>.BadRequest();

            return ServiceResult<int>.Ok(entity.id);
        }

        public Task<Personal_Kort?> GetKortAsync(int id) => _personalRepository.FindPersonalKortAsync(id);

        public Task<List<Personal_Kort>> GetAllKortAsync(int personalId) => _personalRepository.GetPersonalKortByPersonalAsync(personalId);

        public async Task<ServiceResult> RemoveKortAsync(int kortId)
        {
            var entity = await _personalRepository.FindPersonalKortAsync(kortId);

            if (entity == null) return ServiceResult.NotFound(EntityDoesNotExist);

            _personalRepository.RemovePersonalKort(entity);
            var result = await _personalRepository.SaveChangesAsync();
            if (result == 0) return ServiceResult.BadRequest();

            return ServiceResult.Ok();
        }

        private HistorieListItemForPersonal GetForPersonModel(Historie historie)
        {
            var gruppe = _personalRepository.FindGruppe(historie.id_gruppe);
            var verv = historie.id_verv != null ? _personalRepository.FindVerv(historie.id_verv.Value) : null;

            return new HistorieListItemForPersonal(
                historie.id,
                gruppe.id,
                gruppe.navn,
                verv?.id,
                verv?.verv,
                0,
                SemesterUtils.GetSemesterString(historie.semester),
                historie.signert_kontrakt
            );
        }

        private static bool HasGroupInList(int groupId, IEnumerable<Historie> historie) =>
            historie.Any(h => h.id_gruppe == groupId);
    }
}
