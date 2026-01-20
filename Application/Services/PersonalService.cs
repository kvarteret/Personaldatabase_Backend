using KvarteretBackend.Application.DTOs.Personal;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Utils;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace KvarteretBackend.Application.Services
{
    /// <summary>
    /// Service for managing personnel (Personal) business logic.
    ///
    /// This is a DEEP MODULE:
    /// - Simple interface: CreatePerson, UpdatePerson, DeletePerson
    /// - Handles complexity internally: validation, transactions, data mapping
    ///
    /// Why: ONE place for all Personal business logic.
    /// "How do I create a person?" → Check PersonalService.CreatePerson()
    /// No need to hunt through controllers or repositories.
    /// </summary>
    public interface IPersonalService
    {
        // Basic operations with clear names
        Task<int> CreatePerson(CreatePersonalRequest request);
        Task UpdatePerson(UpdatePersonalRequest request);
        Task DeletePerson(int personId);

        // Queries with self-explanatory names
        Task<PersonalDetails?> GetPersonDetails(int personId);
        Task<List<PersonalSummary>> GetAllPeople();
        Task<List<PersonalSummary>> SearchPeople(PersonalSearchCriteria criteria);
        Task<Personal?> GetPerson(int personId);
        Task<List<PersonalListItemModel>> GetAllListItems();
        Task<int> GetPingvinSum(int personId);
        Task<List<HistorieListItemForPersonal>> GetAllGrupper(int personId);

        // Business rule checks
        Task<bool> PersonExists(int personId);
        Task<bool> EmailExists(string email, int? excludePersonId = null);
    }

    public class PersonalService : IPersonalService
    {
        private readonly IPersonalRepository _personalRepo;
        private readonly ILogger<PersonalService> _logger;

        public PersonalService(
            IPersonalRepository personalRepo,
            ILogger<PersonalService> logger)
        {
            _personalRepo = personalRepo;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new person in the database.
        ///
        /// Business rules enforced:
        /// - Email must be unique
        /// - All required fields must be provided
        /// </summary>
        public async Task<int> CreatePerson(CreatePersonalRequest request)
        {
            // GUARD CLAUSE: Check business rules first (fail fast)
            var emailAlreadyExists = await _personalRepo.EmailExists(request.Email);
            if (emailAlreadyExists)
            {
                _logger.LogWarning("Attempted to create person with duplicate email: {Email}", request.Email);
                throw new DuplicateException("Personal", request.Email);
            }

            // HAPPY PATH: Create the person
            var newPerson = new Personal
            {
                fornavn = request.FirstName,
                etternavn = request.LastName,
                epost = request.Email,
                kjonn = request.Gender,
                telefon = request.Phone,
                fodselsdato = request.BirthDate,
                gateadresse = request.StreetAddress,
                postnummerid = request.PostalCode,
                opprettet = DateTime.UtcNow
            };

            await _personalRepo.Create(newPerson);
            await _personalRepo.SaveChanges();

            _logger.LogInformation(
                "Created person {PersonId}: {FirstName} {LastName} ({Email})",
                newPerson.id,
                newPerson.fornavn,
                newPerson.etternavn,
                newPerson.epost);

            return newPerson.id;
        }

        /// <summary>
        /// Updates an existing person.
        ///
        /// Business rules enforced:
        /// - Person must exist
        /// - Email must be unique (can keep own email)
        /// </summary>
        public async Task UpdatePerson(UpdatePersonalRequest request)
        {
            // GUARD CLAUSE: Person must exist
            var person = await _personalRepo.GetById(request.Id);
            if (person == null)
            {
                _logger.LogWarning("Attempted to update non-existent person {PersonId}", request.Id);
                throw new NotFoundException("Personal", request.Id);
            }

            // GUARD CLAUSE: Email must be unique (excluding this person)
            var emailTakenByAnotherPerson = await _personalRepo.EmailExists(request.Email, excludePersonId: request.Id);
            if (emailTakenByAnotherPerson)
            {
                _logger.LogWarning(
                    "Attempted to update person {PersonId} with duplicate email: {Email}",
                    request.Id,
                    request.Email);
                throw new DuplicateException("Email", request.Email);
            }

            // HAPPY PATH: Update the person
            person.fornavn = request.FirstName;
            person.etternavn = request.LastName;
            person.epost = request.Email;
            person.kjonn = request.Gender;
            person.telefon = request.Phone;
            person.fodselsdato = request.BirthDate;
            person.gateadresse = request.StreetAddress;
            person.postnummerid = request.PostalCode;

            await _personalRepo.Update(person);
            await _personalRepo.SaveChanges();

            _logger.LogInformation(
                "Updated person {PersonId}: {FirstName} {LastName}",
                person.id,
                person.fornavn,
                person.etternavn);
        }

        /// <summary>
        /// Deletes a person and all related records.
        ///
        /// Why this is safe:
        /// - Repository/database handles cascade delete
        /// - All related records removed automatically
        /// - No risk of orphaned data
        /// </summary>
        public async Task DeletePerson(int personId)
        {
            // GUARD CLAUSE: Person must exist
            var personExists = await _personalRepo.Exists(personId);
            if (!personExists)
            {
                _logger.LogWarning("Attempted to delete non-existent person {PersonId}", personId);
                throw new NotFoundException("Personal", personId);
            }

            // HAPPY PATH: Delete person (cascade handled by DB)
            await _personalRepo.Delete(personId);
            await _personalRepo.SaveChanges();

            _logger.LogInformation("Deleted person {PersonId}", personId);
        }

        /// <summary>
        /// Gets detailed information about a person.
        ///
        /// Why separate from entity:
        /// - Returns DTO, not entity (API contract separate from DB)
        /// - Includes calculated fields (total pingvinpoeng)
        /// - Eager loads all needed data (no N+1 queries)
        /// </summary>
        public async Task<PersonalDetails?> GetPersonDetails(int personId)
        {
            // Load person with all related data in ONE query
            var person = await _personalRepo.GetById(
                personId,
                PersonalIncludes.HistorieComplete); // Includes historie, grupper, verv

            // Early return: Not found
            if (person == null)
                return null;

            // Calculate total pingvinpoeng
            var pingvinpoengTotals = await _personalRepo.GetPingvinpoengSums(new List<int> { personId });
            var totalPoints = pingvinpoengTotals.GetValueOrDefault(personId, 0);

            // Map entity to DTO with meaningful names
            return new PersonalDetails
            {
                Id = person.id,
                FirstName = person.fornavn,
                LastName = person.etternavn,
                FullName = person.GetFullName(),
                Email = person.epost,
                Phone = person.telefon,
                BirthDate = person.fodselsdato,
                Gender = person.kjonn,
                StreetAddress = person.gateadresse,
                PostalCode = person.postnummerid,
                TotalPingvinpoeng = totalPoints,
                CreatedAt = person.opprettet,
                HistoryRecords = person.historie?
                    .OrderByDescending(h => h.semester)
                    .Select(MapToHistorySummary)
                    .ToList() ?? new List<HistorySummary>()
            };
        }

        /// <summary>
        /// Gets a summary list of all people.
        ///
        /// Why summary instead of full details:
        /// - Faster: Less data transferred
        /// - Clearer: Only shows what's needed for lists
        /// - Scalable: Pagination can be added easily
        /// </summary>
        public async Task<List<PersonalSummary>> GetAllPeople()
        {
            var allPeople = await _personalRepo.GetAll();

            // Early return: No people
            if (!allPeople.Any())
                return new List<PersonalSummary>();

            // Calculate pingvinpoeng and last semester for all people in 2 queries (not N queries!)
            var personIds = allPeople.Select(p => p.id).ToList();
            var pingvinpoengByPerson = await _personalRepo.GetPingvinpoengSums(personIds);
            var lastSemesterByPerson = await _personalRepo.GetLastSemesterForPeople(personIds);

            // Map to summary DTOs
            var summaries = allPeople.Select(person =>
            {
                var totalPoints = pingvinpoengByPerson.GetValueOrDefault(person.id, 0);
                var lastSemester = lastSemesterByPerson.ContainsKey(person.id)
                    ? SemesterUtils.GetSemesterString(lastSemesterByPerson[person.id])
                    : null;

                return new PersonalSummary
                {
                    Id = person.id,
                    FullName = person.GetFullName(),
                    Email = person.epost,
                    Phone = person.telefon,
                    BirthDate = person.fodselsdato,
                    TotalPingvinpoeng = totalPoints,
                    LastSemester = lastSemester
                };
            }).ToList();

            return summaries;
        }

        /// <summary>
        /// Searches for people based on criteria.
        ///
        /// Why separate method:
        /// - Clear intent: "I'm searching"
        /// - Can add more criteria easily
        /// - Testable search logic
        /// </summary>
        public async Task<List<PersonalSummary>> SearchPeople(PersonalSearchCriteria criteria)
        {
            // Start with birth date filter
            var matchingPeople = await _personalRepo.SearchByBirthDateRange(
                criteria.BornAfter,
                criteria.BornBefore);

            // Early return: No matches
            if (!matchingPeople.Any())
                return new List<PersonalSummary>();

            // Calculate aggregates
            var personIds = matchingPeople.Select(p => p.id).ToList();
            var pingvinpoengByPerson = await _personalRepo.GetPingvinpoengSums(personIds);
            var lastSemesterByPerson = await _personalRepo.GetLastSemesterForPeople(personIds);

            // Filter by pingvinpoeng if specified
            if (criteria.MinPingvinpoeng.HasValue || criteria.MaxPingvinpoeng.HasValue)
            {
                matchingPeople = matchingPeople.Where(person =>
                {
                    var points = pingvinpoengByPerson.GetValueOrDefault(person.id, 0);

                    var meetsMinimum = !criteria.MinPingvinpoeng.HasValue || points >= criteria.MinPingvinpoeng.Value;
                    var meetsMaximum = !criteria.MaxPingvinpoeng.HasValue || points <= criteria.MaxPingvinpoeng.Value;

                    return meetsMinimum && meetsMaximum;
                }).ToList();
            }

            // Map to summaries
            var summaries = matchingPeople.Select(person =>
            {
                var totalPoints = pingvinpoengByPerson.GetValueOrDefault(person.id, 0);
                var lastSemester = lastSemesterByPerson.ContainsKey(person.id)
                    ? SemesterUtils.GetSemesterString(lastSemesterByPerson[person.id])
                    : null;

                return new PersonalSummary
                {
                    Id = person.id,
                    FullName = person.GetFullName(),
                    Email = person.epost,
                    Phone = person.telefon,
                    BirthDate = person.fodselsdato,
                    TotalPingvinpoeng = totalPoints,
                    LastSemester = lastSemester
                };
            }).ToList();

            return summaries;
        }

        /// <summary>
        /// Gets a person entity by ID.
        /// </summary>
        public async Task<Personal?> GetPerson(int personId)
        {
            return await _personalRepo.GetById(personId);
        }

        /// <summary>
        /// Gets basic list items for all people (legacy API shape).
        /// </summary>
        public async Task<List<PersonalListItemModel>> GetAllListItems()
        {
            var allPeople = await _personalRepo.GetAll();

            if (!allPeople.Any())
            {
                return new List<PersonalListItemModel>();
            }

            return allPeople
                .Select(person => new PersonalListItemModel(
                    person.id,
                    person.fornavn,
                    person.etternavn,
                    person.fodselsdato,
                    person.telefon))
                .ToList();
        }

        /// <summary>
        /// Gets total pingvinpoeng for a person.
        /// </summary>
        public Task<int> GetPingvinSum(int personId)
        {
            return _personalRepo.GetPingvinSum(personId);
        }

        /// <summary>
        /// Gets unique group history entries for a person.
        /// </summary>
        public async Task<List<HistorieListItemForPersonal>> GetAllGrupper(int personId)
        {
            var historie = await _personalRepo.GetHistorieForPerson(personId);

            var uniqueGroups = historie
                .GroupBy(h => h.id_gruppe)
                .Select(g => g.First())
                .ToList();

            return uniqueGroups.Select(MapToHistorieListItem).ToList();
        }

        /// <summary>
        /// Checks if a person exists.
        /// </summary>
        public async Task<bool> PersonExists(int personId)
        {
            return await _personalRepo.Exists(personId);
        }

        /// <summary>
        /// Checks if an email is already registered.
        /// </summary>
        public async Task<bool> EmailExists(string email, int? excludePersonId = null)
        {
            return await _personalRepo.EmailExists(email, excludePersonId);
        }

        /// <summary>
        /// Maps a Historie entity to a HistorySummary DTO.
        /// Private helper to keep mapping logic contained.
        /// </summary>
        private HistorySummary MapToHistorySummary(Historie historie)
        {
            return new HistorySummary
            {
                Id = historie.id,
                GroupName = historie.gruppe?.navn ?? "Unknown",
                RoleName = historie.verv?.verv,
                Semester = SemesterUtils.GetSemesterString(historie.semester),
                ContractSigned = historie.signert_kontrakt,
                Pingvinpoeng = historie.signert_kontrakt && historie.verv != null
                    ? historie.verv.pingvinpoeng
                    : 0
            };
        }

        private static HistorieListItemForPersonal MapToHistorieListItem(Historie historie)
        {
            return new HistorieListItemForPersonal(
                historie.id,
                historie.gruppe?.id ?? historie.id_gruppe,
                historie.gruppe?.navn ?? "Unknown",
                historie.verv?.id,
                historie.verv?.verv,
                0,
                SemesterUtils.GetSemesterString(historie.semester),
                historie.signert_kontrakt);
        }
    }

    /// <summary>
    /// Criteria for searching people.
    /// Separate class makes it easy to add new search criteria without changing method signatures.
    /// </summary>
    public class PersonalSearchCriteria
    {
        public DateTime? BornAfter { get; set; }
        public DateTime? BornBefore { get; set; }
        public int? MinPingvinpoeng { get; set; }
        public int? MaxPingvinpoeng { get; set; }

        // Can easily add more criteria:
        // public List<int>? GroupIds { get; set; }
        // public string? NameContains { get; set; }
    }
}
