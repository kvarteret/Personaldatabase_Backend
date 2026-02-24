#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FirebaseAdmin.Auth;
using KvarteretBackend.Application.DTOs.Internkort;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data.Repositories.Personal;
using KvarteretBackend.Data.Repositories.Historie;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Application.Services.Personal;
using KvarteretBackend.Utils;
using KvarteretBackend.ExternalServices.Email;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Application.Services.Internkort
{
    public interface IDigitalInternkortService
    {
        Task RequestAccessTokenOnEmail(string email);
        Task<InternKortInformation> GetInternkortInformation(string email, string accessToken);
        Task<InternKortInformation> LoginWithFirebase(string idToken);
        Task<InternKortInformation> GetInternkortInformationByPhone(string phone, string accessToken);
    }

    public class DigitalInternkortService : IDigitalInternkortService
    {
        private readonly IPersonalRepository _personalRepository;
        private readonly IHistorieRepository _historieRepository;
        private readonly IEmailSender _emailSender;
        private readonly IPersonalBildeService _personalBildeService;
        private readonly ILogger<DigitalInternkortService> _logger;

        public DigitalInternkortService(
            IPersonalRepository personalRepository,
            IHistorieRepository historieRepository,
            IEmailSender emailSender,
            IPersonalBildeService personalBildeService,
            ILogger<DigitalInternkortService> logger)
        {
            _personalRepository = personalRepository;
            _historieRepository = historieRepository;
            _emailSender = emailSender;
            _personalBildeService = personalBildeService;
            _logger = logger;
        }

        private const string ReviewEmail = "review@kvarteret.no";
        private const string ReviewAccessToken = "APPSTOREREVIEW2026";
        private const string ReviewPhone = "+4799999999";

        public async Task RequestAccessTokenOnEmail(string email)
        {
            if (email.Equals(ReviewEmail, StringComparison.OrdinalIgnoreCase))
                return;

            _logger.LogInformation("Email fallback OTP requested for {Email}", email);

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
            var code = RandomDigitCode();
            person.InternKortAccessToken = code;
            await _personalRepository.SaveChanges();

            var body = $"""
                        Din bekreftelseskode for Kvarteret Internbevis er:
                        <br>
                        <br>
                        <strong style="font-size: 24px; letter-spacing: 4px;">{code}</strong>
                        <br>
                        <br>
                        Skriv inn denne koden i Internbevis-appen for å logge inn.
                        <br>
                        <br>
                        English:
                        <br>
                        Your verification code for Kvarteret Internbevis is:
                        <br>
                        <strong style="font-size: 24px; letter-spacing: 4px;">{code}</strong>
                        <br>
                        <br>
                        Enter this code in the Internbevis app to log in.
                        """;
            await _emailSender.SendEmailAsync(email, "Kvarteret Internbevis - Bekreftelseskode", body);
        }

        public async Task<InternKortInformation> GetInternkortInformation(string email, string accessToken)
        {
            if (email.Equals(ReviewEmail, StringComparison.OrdinalIgnoreCase) &&
                accessToken == ReviewAccessToken)
            {
                return BuildReviewUser();
            }

            var personal = await _personalRepository.GetByEmailAndAccessToken(email, accessToken);
            if (personal == null)
            {
                throw new BusinessRuleException("Unable to find personal with this email and accessToken. Please try logging out and request a new accessToken by email. If the problem persists, contact your group leader.");
            }

            return await BuildInternKortInformation(personal);
        }

        public async Task<InternKortInformation> LoginWithFirebase(string idToken)
        {
            FirebaseToken decodedToken;
            try
            {
                decodedToken = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
            }
            catch (Exception ex)
            {
                throw new BusinessRuleException($"Invalid Firebase token: {ex.Message}");
            }

            if (!decodedToken.Claims.TryGetValue("phone_number", out var phoneObj))
            {
                throw new BusinessRuleException("Firebase token does not contain a phone number.");
            }

            var phone = phoneObj?.ToString() ?? string.Empty;

            if (phone == ReviewPhone)
            {
                var reviewInfo = BuildReviewUser();
                reviewInfo.AccessToken = RandomString(32);
                return reviewInfo;
            }

            var phoneSuffix = NormalizePhoneSuffix(phone);
            _logger.LogInformation("Firebase phone login for phone ending {Suffix}", phone.Length >= 4 ? phone[^4..] : phone);

            var personal = await _personalRepository.GetByPhone(phoneSuffix);
            if (personal.Count == 0)
            {
                throw new BusinessRuleException("Phone number not registered. Please contact your group leader to register your phone number.");
            }

            var person = personal[0];
            var newAccessToken = RandomString(32);
            person.InternKortAccessToken = newAccessToken;
            await _personalRepository.SaveChanges();

            var result = await BuildInternKortInformation(person);
            result.AccessToken = newAccessToken;
            return result;
        }

        public async Task<InternKortInformation> GetInternkortInformationByPhone(string phone, string accessToken)
        {
            var phoneSuffix = NormalizePhoneSuffix(phone);
            var personal = await _personalRepository.GetByPhoneAndAccessToken(phoneSuffix, accessToken);
            if (personal == null)
            {
                throw new BusinessRuleException("Unable to find personal with this phone number and accessToken. Please try logging in again.");
            }

            return await BuildInternKortInformation(personal);
        }

        private async Task<InternKortInformation> BuildInternKortInformation(Personal personal)
        {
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

        private static InternKortInformation BuildReviewUser() =>
            new InternKortInformation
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

        private static string NormalizePhoneSuffix(string phone)
        {
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            return digits.Length >= 8 ? digits[^8..] : digits;
        }

        private static string RandomDigitCode() =>
            new Random().Next(10000, 99999).ToString();

        private static string RandomString(int length)
        {
            var random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }
    }
}
