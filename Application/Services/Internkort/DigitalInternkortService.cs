#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using KvarteretBackend.Application.DTOs.Internkort;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Personal;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Application.Services.Personal;
using KvarteretBackend.Utils;
using KvarteretBackend.ExternalServices.Email;

namespace KvarteretBackend.Application.Services.Internkort
{
    public interface IDigitalInternkortService
    {
        Task RequestAccessTokenOnEmail(string email);
        Task<InternKortInformation> GetInternkortInformation(string email, string accessToken);
    }

    public class DigitalInternkortService : IDigitalInternkortService
    {
        private readonly IPersonalRepository _personalRepository;
        private readonly IHistorieRepository _historieRepository;
        private readonly IEmailSender _emailSender;
        private readonly IPersonalBildeService _personalBildeService;

        public DigitalInternkortService(
            IPersonalRepository personalRepository,
            IHistorieRepository historieRepository,
            IEmailSender emailSender,
            IPersonalBildeService personalBildeService)
        {
            _personalRepository = personalRepository;
            _historieRepository = historieRepository;
            _emailSender = emailSender;
            _personalBildeService = personalBildeService;
        }

        private const string ReviewEmail = "review@kvarteret.no";
        private const string ReviewAccessToken = "123456";
        private const int AccessCodeLength = 6;

        public async Task RequestAccessTokenOnEmail(string email)
        {
            if (email.Equals(ReviewEmail, StringComparison.OrdinalIgnoreCase))
                return;

            var personal = await _personalRepository.GetByEmailList(email);
            if (personal.Count > 1)
            {
                throw new DuplicateException(
                    "More than one Kvarteret profile uses this email address. Contact your group leader to fix it.");
            }

            if (personal.Count == 0)
            {
                throw new NotFoundException(
                    "Email not found in the Kvarteret personnel database. Contact your group leader if this looks wrong.");
            }

            var person = personal[0];
            var accessToken = GenerateAccessCode(AccessCodeLength);
            person.InternKortAccessToken = accessToken;
            await _personalRepository.SaveChanges();

            var body = $"""
                        Your Kvarteret verification code is:
                        <br>
                        <br>
                        {accessToken}
                        <br>
                        <br>
                        This code expires in 10 minutes.
                        <br>
                        <br>
                        If you didn't request this code, you can ignore this email.
                        """;
            await _emailSender.SendEmailAsync(email, "Kvarteret Internkort is ready for you", body);
        }

        public async Task<InternKortInformation> GetInternkortInformation(string email, string accessToken)
        {
            if (email.Equals(ReviewEmail, StringComparison.OrdinalIgnoreCase) &&
                accessToken == ReviewAccessToken)
            {
                return new InternKortInformation
                {
                    Id = 0,
                    Fornavn = "App Store",
                    Etternavn = "Reviewer",
                    Fodselsdato = new DateTime(1990, 1, 1),
                    Opprettet = new DateTime(2024, 1, 1),
                    GyldigTil = DateTime.UtcNow + TimeSpan.FromDays(365),
                    BildeUrl = null,
                    PingvinPoengSum = 42,
                    AktiveVerv = new List<InternKortVerv>
                    {
                        new InternKortVerv
                        {
                            Navn = "Gjest",
                            Gruppe = "Kvarteret",
                            RabattTrinn = 0,
                            SignertKontrakt = true,
                        }
                    },
                    DagensOrd = DagensOrd.GetDagensOrd(),
                };
            }

            var personal = await _personalRepository.GetByEmailAndAccessToken(email, accessToken);
            if (personal == null)
            {
                throw new BusinessRuleException("Unable to find personal with this email and accessToken. Please try logging out and request a new accessToken by email. If the problem persists, contact your group leader.");
            }

            var pingvinPoengSum = await _historieRepository.GetPingvinPoengSum(personal.id);

            var semester = SemesterUtils.GetCurrentSemester(null);
            var aktiveHistorie = await _historieRepository.GetActiveHistorieForPerson(personal.id, semester);
            var aktiveVerv = aktiveHistorie
                .Where(h => h.verv != null && h.gruppe != null)
                .Select(h => new InternKortVerv
                {
                    Navn = h.verv.verv,
                    Gruppe = h.gruppe.navn,
                    PingvinPoeng = h.verv.pingvinpoeng,
                    SignertKontrakt = h.signert_kontrakt,
                    RabattTrinn = h.gruppe.rabatt_trinn,
                })
                .ToList();

            var bildeUrlResult = await _personalBildeService.GetImageSasFromPersonalId(personal.id);

            return new InternKortInformation
            {
                Id = personal.id,
                Fornavn = personal.fornavn,
                Etternavn = personal.etternavn,
                Fodselsdato = personal.fodselsdato,
                Opprettet = personal.opprettet,
                GyldigTil = DateTime.UtcNow + TimeSpan.FromDays(7),
                BildeUrl = bildeUrlResult?.Url,
                PingvinPoengSum = pingvinPoengSum,
                AktiveVerv = aktiveVerv,
                DagensOrd = DagensOrd.GetDagensOrd(),
            };
        }

        private static string GenerateAccessCode(int length)
        {
            const string chars = "0123456789";
            return new string(Enumerable.Range(0, length)
                .Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)])
                .ToArray());
        }
    }
}
