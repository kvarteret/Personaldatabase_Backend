using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using KvarteretBackend.Services;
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

    public DigitalInternkortController(
        KvarteretDbContext context,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory,
        IEmailSender emailSender) : base(context, userManager, authService, loggerFactory)
    {
        _emailSender = emailSender;
    }
    
    /// <summary>
    /// The first step in the process of setting up the internkort app, request an access token by email.
    /// This will look for personal with the email and send an email with the accessToken to the email.
    /// </summary>
    /// <param name="email"></param>
    [HttpPost]
    public async Task<IActionResult> RequestAccessTokenOnEmail([FromBody] string email)
    {
        // Could have used firstOrDefault, but we want to make sure that there is only one user with the email
        var personal = await _context.personal.Where(p => p.epost == email).ToListAsync();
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
        var body = @$"
Ditt Internkort er klart til bruk.
Klikk på lenken under for å gå direkte til Internkort-appen og logge inn.

<a href='https://internkort.kvarteret.no/?accessToken={accessToken}'>https://internkort.kvarteret.no/?accessToken={accessToken}</a>

Virker ikke lenken, kopier og lim inn følgende kode i Internkort-appen.

{accessToken}

English:

Your digital interncard is ready for use.
Click the link below to go directly to the Internkort app and log in.

<a href='https://internkort.kvarteret.no/?accessToken={accessToken}'>https://internkort.kvarteret.no/?accessToken={accessToken}</a>

If the link does not work, copy and paste the following code into the Internkort app.

{accessToken}

Greetings from Kvarteret!
";
        await _emailSender.SendEmailAsync(email, "Kvarteret Internkort is ready for you", body);

        return Ok();
    }
    
    [HttpGet]
    public async Task<ActionResult<InternKortInformation>> GetInternkortInformation([FromBody] string email, [FromBody] string accessToken)
    {
        var personal = await _context.personal.FirstOrDefaultAsync(p => p.epost == email && p.InternKortAccessToken == accessToken);
        if (personal == null)
        {
            return BadRequest("Unable to find personal with this email and accessToken. Please try logging out and request a new accessToken by email. If the problem persists, contact your group leader.");
        }
        
        // Get pingvinPoengSum
        var pingvinPoengSum = 0;
        // Get aktiveVerv
        var aktiveVerv = new List<InternKortVerv>();
        // Get bildeUrl sasToken for blob storage
        var bildeUrl = "WIP";
        
        // Get gyldigTil based on the latest verv
        var gyldigTil = DateTime.Now;
        
        return new InternKortInformation()
        {
            id = personal.id,
            fornavn = personal.fornavn,
            etternavn = personal.etternavn,
            fodselsdato = personal.fodselsdato,
            opprettet = personal.opprettet,
            gyldigTil = gyldigTil,
            bildeUrl = bildeUrl,
            pingvinPoengSum = pingvinPoengSum,
            aktiveVerv = aktiveVerv,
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
    public int id { get; set; }
    public string fornavn { get; set; }
    public string etternavn { get; set; }
    public DateTime? fodselsdato { get; set; }
    public DateTime opprettet { get; set; }
    
    public DateTime gyldigTil { get; set; }
    public string bildeUrl { get; set; }
    /// <summary>
    /// Total sum of pingvinPoeng from all active and historical verv
    /// </summary>
    public int pingvinPoengSum { get; set; }
    public IEnumerable<InternKortVerv> aktiveVerv { get; set; }
}

public class InternKortVerv
{
    public string navn { get; set; }
    public string gruppe { get; set; }
    /// <summary>
    /// A verv is not valid if contract is not signed
    /// </summary>
    public bool signert_kontrakt { get; set; }
}