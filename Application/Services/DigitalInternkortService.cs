#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Application.DTOs.Internkort;
using KvarteretBackend.Application.Exceptions;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Services;
using KvarteretBackend.Utils;
using Microsoft.EntityFrameworkCore;

namespace KvarteretBackend.Application.Services
{
    public interface IDigitalInternkortService
    {
        Task RequestAccessTokenOnEmail(string email);
        Task<InternKortInformation> GetInternkortInformation(string email, string accessToken);
    }

    public class DigitalInternkortService : IDigitalInternkortService
    {
        private readonly KvarteretDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly IPersonalBildeService _personalBildeService;

        public DigitalInternkortService(
            KvarteretDbContext context,
            IEmailSender emailSender,
            IPersonalBildeService personalBildeService)
        {
            _context = context;
            _emailSender = emailSender;
            _personalBildeService = personalBildeService;
        }

        public async Task RequestAccessTokenOnEmail(string email)
        {
            var personal = await _context.personal.Where(p => p.epost == email).ToListAsync();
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
                await _context.SaveChangesAsync();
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
            var personal = await _context.personal
                .FirstOrDefaultAsync(p => p.epost == email && p.InternKortAccessToken == accessToken);
            if (personal == null)
            {
                throw new BusinessRuleException("Unable to find personal with this email and accessToken. Please try logging out and request a new accessToken by email. If the problem persists, contact your group leader.");
            }

            var pingvinPoengSum = await _context.historie
                .Where(entity => entity.id_personal == personal.id && entity.signert_kontrakt)
                .SumAsync(e => e.verv.pingvinpoeng);

            var aktiveVerv = await _context.historie
                .Where(h => h.id_personal == personal.id && h.signert_kontrakt && h.semester == SemesterUtils.GetCurrentSemester(null))
                .Include(h => h.verv)
                .Include(h => h.gruppe)
                .Select(h => new InternKortVerv
                {
                    Navn = h.verv.verv,
                    Gruppe = h.verv.gruppe.navn,
                    SignertKontrakt = h.signert_kontrakt,
                    RabattTrinn = h.verv.gruppe.rabatt_trinn,
                })
                .ToListAsync();

            var bildeUrlResult = await _personalBildeService.GetImageSasFromPersonalId(personal.id);

            return new InternKortInformation
            {
                Id = personal.id,
                Fornavn = personal.fornavn,
                Etternavn = personal.etternavn,
                Fodselsdato = personal.fodselsdato,
                Opprettet = personal.opprettet,
                GyldigTil = DateTime.Now + TimeSpan.FromDays(7),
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
