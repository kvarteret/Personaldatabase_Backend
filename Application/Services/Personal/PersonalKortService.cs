using KvarteretBackend.Data.Repositories.Personal;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.GenericModels;
using KvarteretBackend.Utils;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Application.Services.Personal
{
    /// <summary>
    /// Service for managing Db.Personal Kort (identity cards) business logic
    /// </summary>
    public interface IPersonalKortService
    {
        Task<int> CreateKort(int personalId, string kortnummer);
        Task<Db.Personal_Kort?> GetKortById(int kortId);
        Task<List<Db.Personal_Kort>> GetAllKortForPerson(int personalId);
        Task DeleteKort(int kortId);
        Task<PersonalKortInfo?> GetKortInfoForUser(string userEmail);
    }

    public class PersonalKortService : IPersonalKortService
    {
        private readonly IPersonalRepository _personalRepository;
        private readonly IPersonalKortRepository _personalKortRepository;
        private readonly ILogger<PersonalKortService> _logger;

        public PersonalKortService(
            IPersonalRepository personalRepository,
            IPersonalKortRepository personalKortRepository,
            ILogger<PersonalKortService> logger)
        {
            _personalRepository = personalRepository;
            _personalKortRepository = personalKortRepository;
            _logger = logger;
        }

        public async Task<int> CreateKort(int personalId, string kortnummer)
        {
            var kort = new Db.Personal_Kort
            {
                id_personal = personalId,
                kortnummer = kortnummer
            };

            _personalKortRepository.Add(kort);
            await _personalKortRepository.SaveChanges();

            _logger.LogInformation("Created kort {KortId} for personal {PersonalId}", kort.id, personalId);
            return kort.id;
        }

        public async Task<Db.Personal_Kort?> GetKortById(int kortId)
        {
            return await _personalKortRepository.GetById(kortId);
        }

        public async Task<List<Db.Personal_Kort>> GetAllKortForPerson(int personalId)
        {
            return await _personalKortRepository.GetAllForPerson(personalId);
        }

        public async Task DeleteKort(int kortId)
        {
            var kort = await GetKortById(kortId);
            if (kort == null)
            {
                _logger.LogWarning("Attempted to delete non-existent kort {KortId}", kortId);
                throw new NotFoundException("Db.Personal_Kort", kortId);
            }

            _personalKortRepository.Remove(kort);
            await _personalKortRepository.SaveChanges();

            _logger.LogInformation("Deleted kort {KortId}", kortId);
        }

        /// <summary>
        /// Gets comprehensive kort information for a user including their history and pingvinpoeng
        /// This replaces the fat controller method that had 50+ lines of LINQ queries
        /// </summary>
        public async Task<PersonalKortInfo?> GetKortInfoForUser(string userEmail)
        {
            // Single query with all needed includes
            var personal = await _personalRepository.GetByEmail(
                userEmail,
                PersonalIncludes.HistorieComplete);

            if (personal == null)
                return null;

            // Get most recent history record
            var lastHistorie = personal.historie
                .OrderByDescending(h => h.semester)
                .FirstOrDefault();

            // Calculate total pingvinpoeng (legacy behavior: all verv points)
            var totalPingvinpoeng = personal.historie
                .Where(h => h.verv != null)
                .Sum(h => h.verv.pingvinpoeng);

            return new PersonalKortInfo
            {
                id = personal.id,
                fornavn = personal.fornavn,
                etternavn = personal.etternavn,
                epost = personal.epost,
                fodselsdato = personal.fodselsdato,
                gruppenavn = lastHistorie?.gruppe?.navn,
                semester = lastHistorie?.semester ?? 0,
                pingvinpoeng = totalPingvinpoeng,
                dagensOrd = DagensOrd.GetDagensOrd()
            };
        }
    }
}
