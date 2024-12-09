#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
using KvarteretBackend.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KvarteretBackend.Controllers.Database;

/// <summary>
/// Api controller used for the digital internkort system.
/// Process:
/// 1. Personal is registered in the personal.kvarteret.no with email by authorized personnel
/// 2. Personal requests access token by email from the internkort app
/// 3. This backend sends an accessToken by email to the personal
/// 4. Person clicks on the link in the email or pastes the accessToken in the internkort app
/// 5. Internkort app stores the accessToken in local storage and uses it to authenticate with this backend to get the personal data
/// </summary>
[Route("api/[controller]/[action]")]
public class DigitalInternkortController : DatabaseController
{
    private readonly IEmailSender _emailSender;
    private readonly IPersonalBildeService _personalBildeService;

    public DigitalInternkortController(
        KvarteretDbContext context,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory,
        IEmailSender emailSender, IPersonalBildeService personalBildeService) : base(context, userManager, authService, loggerFactory)
    {
        _emailSender = emailSender;
        _personalBildeService = personalBildeService;
    }
    
    /// <summary>
    /// The first step in the process of setting up the internkort app, request an access token by email.
    /// This will look for personal with the email and send an email with the accessToken to the email.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> RequestAccessTokenOnEmail([FromBody] DigitalInternKortRequest req)
    {
        if (string.IsNullOrEmpty(req.Email))
        {
            return BadRequest("Email is required.");
        }
        
        // Could have used firstOrDefault, but we want to make sure that there is only one user with the email
        var personal = await _context.personal.Where(p => p.epost == req.Email).ToListAsync();
        if (personal.Count > 1)
        {
            return BadRequest("Multiple users with the same email, please contact your group leader to correct it.");
        }

        if (personal.Count == 0)
        {
            // Indicating that the email is not found could potentially be used by phishers to know if the email exists
            return BadRequest("Email not found, contact your group leader to correct it.");
            // return Ok(); // Return Ok to make it harder for phishers to know if the email exists
        }
        
        var person = personal[0];
        // If no accessToken has been assigned to this person, assign one
        if (person.InternKortAccessToken == null)
        {
            var randomAccessToken = RandomString(32);
            person.InternKortAccessToken = randomAccessToken;
            await _context.SaveChangesAsync();
        }
        var accessToken = person.InternKortAccessToken;
        // Send the accessToken to the email with link directly into the internkort app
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
        await _emailSender.SendEmailAsync(req.Email, "Kvarteret Internkort is ready for you", body);

        return Ok();
    }


    /// <summary>
    /// Get the internkort information based on the accessToken and email.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<InternKortInformation>> GetInternkortInformation([FromBody] DigitalInternKortRequest req)
    {
        var personal = await _context.personal.FirstOrDefaultAsync(p => p.epost == req.Email && p.InternKortAccessToken == req.AccessToken);
        if (personal == null)
        {
            return BadRequest("Unable to find personal with this email and accessToken. Please try logging out and request a new accessToken by email. If the problem persists, contact your group leader.");
        }
        
        // Get pingvinPoengSum
        var pingvinPoengSum = await _context.historie
            .Where(entity => entity.id_personal == personal.id && entity.signert_kontrakt)
            .SumAsync(e => e.verv.pingvinpoeng);
        
        // Get aktiveVerv
        var aktiveVerv = await _context.historie
            .Where(h => h.id_personal == personal.id && h.signert_kontrakt && h.semester == SemesterUtils.GetCurrentSemester(null))
            .Include(h => h.verv)
            .Include(h => h.gruppe)
            .Select(h => new InternKortVerv()
            {
                Navn = h.verv.verv,
                Gruppe = h.verv.gruppe.navn,
                SignertKontrakt = h.signert_kontrakt,
                RabattTrinn = h.verv.gruppe.rabatt_trinn,
            })
            .ToListAsync();
        // Get bildeUrl sasToken for blob storage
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

public class InternKortInformation
{
    public int Id { get; set; }
    public string Fornavn { get; set; }
    public string Etternavn { get; set; }
    public DateTime? Fodselsdato { get; set; }
    public DateTime Opprettet { get; set; }
    
    public DateTime GyldigTil { get; set; }
    public string? BildeUrl { get; set; }
    /// <summary>
    /// Total sum of pingvinPoeng from all active and historical verv
    /// </summary>
    public int PingvinPoengSum { get; set; }
    public IEnumerable<InternKortVerv> AktiveVerv { get; set; }
    /// <summary>
    /// Used to display a random quote on the internkort app in order to replicating the internkort app with fake data
    /// </summary>
    public string DagensOrd { get; set; }
}

public class InternKortVerv
{
    public string Navn { get; set; }
    public string Gruppe { get; set; }
    /// <summary>
    /// 4 levels of discount for the different groups
    /// 3 -> Internal groups in Kvarteret. Ex: Vakt, PR-Etaten, Kraftetaten
    /// 2 -> BORG-medlemmer. Ex: Studentkoret Blandede Akademikere, Arme Riddere, Sirenene
    /// 1 -> Student discount
    /// 4 -> External groups with discount. Ex: friByte, BSTV, SRIB
    /// </summary>
    public int? RabattTrinn { get; set; }
    /// <summary>
    /// A verv is not valid if contract is not signed
    /// </summary>
    public bool SignertKontrakt { get; set; }
}

public class DigitalInternKortRequest
{
    public string Email { get; set; } = null!;
    public string? AccessToken { get; set; }
}