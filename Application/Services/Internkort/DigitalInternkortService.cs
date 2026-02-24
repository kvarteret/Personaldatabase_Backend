#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
        private const string ReviewAccessToken = "APPSTOREREVIEW2026";

        public async Task RequestAccessTokenOnEmail(string email)
        {
            if (email.Equals(ReviewEmail, StringComparison.OrdinalIgnoreCase))
                return;

            var personal = await _personalRepository.GetByEmailList(email);
            if (personal.Count > 1)
            {
                throw new BusinessRuleException("Multiple users with the same email, please contact your group leader to correct it.");
            }

            if (personal.Count == 0)
            {
                throw new BusinessRuleException("Email not found, contact your group leader to correct it.");
            }

            var person = personal[0];
            if (person.InternKortAccessToken == null)
            {
                var randomAccessToken = RandomString(32);
                person.InternKortAccessToken = randomAccessToken;
                await _personalRepository.SaveChanges();
            }

            var accessToken = person.InternKortAccessToken;
            var body = $"""
                        Ditt Internbevis er klart til bruk.
                        <br>
                        Klikk på lenken under for å gå direkte til Internbevis-appen og logge inn.
                        <br>
                        <a href='https://internbevis.kvarteret.no/?accessToken={accessToken}'>https://internbevis.kvarteret.no/?accessToken={accessToken}</a>
                        <br>
                        <br>
                        Virker ikke lenken, kopier og lim inn følgende kode i Internbevis-appen.
                        <br>
                        {accessToken}
                        <br>
                        <br>
                        English:
                        <br>
                        Your digital intern certificate is ready for use.
                        <br>
                        Click the link below to go directly to the Internbevis app and log in.
                        <br>
                        <a href='https://internbevis.kvarteret.no/?accessToken={accessToken}'>https://internbevis.kvarteret.no/?accessToken={accessToken}</a>
                        <br>
                        <br>
                        If the link does not work, copy and paste the following code into the Internbevis app.
                        <br>
                        {accessToken}
                        <br>
                        <br>
                        <br>
                        Looking forward to see you at Kvarteret!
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
                .Select(h => new InternKortVerv
                {
                    Navn = h.verv.verv,
                    Gruppe = h.verv.gruppe.navn,
                    SignertKontrakt = h.signert_kontrakt,
                    RabattTrinn = h.verv.gruppe.rabatt_trinn,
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

        private static string RandomString(int length)
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }
    }
}
