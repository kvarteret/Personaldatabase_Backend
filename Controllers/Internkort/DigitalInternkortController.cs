#nullable enable
using System;
using System.Threading.Tasks;
using KvarteretBackend.Application.DTOs.Internkort;
using KvarteretBackend.Application.Services.Internkort;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using KvarteretBackend.Controllers;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Internkort
{

/// <summary>
/// Api controller used for the digital internkort system.
/// Process:
/// 1. Db.Personal is registered in the personal.kvarteret.no with email by authorized personnel
/// 2. Primary: user enters phone → Firebase SMS OTP → Firebase ID token → LoginWithFirebase
/// 3. Fallback: user enters email → RequestAccessTokenOnEmail sends 5-digit code → GetInternkortInformation
/// </summary>
[Route("api/[controller]/[action]")]
public class DigitalInternkortController : DatabaseController
{
    private readonly IDigitalInternkortService _digitalInternkortService;

    public DigitalInternkortController(
        IDigitalInternkortService digitalInternkortService,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authService,
        ILoggerFactory loggerFactory) : base(userManager, authService, loggerFactory)
    {
        _digitalInternkortService = digitalInternkortService;
    }

    /// <summary>
    /// Fallback email flow: request a 5-digit OTP code via email.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> RequestAccessTokenOnEmail([FromBody] DigitalInternKortRequest req)
    {
        if (string.IsNullOrEmpty(req.Email))
        {
            return BadRequest("Email is required.");
        }
        await _digitalInternkortService.RequestAccessTokenOnEmail(req.Email);
        return Ok();
    }

    /// <summary>
    /// Fallback email flow: authenticate with email + 5-digit OTP code.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<InternKortInformation>> GetInternkortInformation([FromBody] DigitalInternKortRequest req)
    {
        if (string.IsNullOrEmpty(req.AccessToken))
        {
            return BadRequest("AccessToken is required.");
        }

        return await _digitalInternkortService.GetInternkortInformation(req.Email, req.AccessToken);
    }

    /// <summary>
    /// Primary SMS flow: authenticate with a Firebase ID token from phone verification.
    /// Returns InternKortInformation with AccessToken for subsequent phone-based hydration.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<InternKortInformation>> LoginWithFirebase([FromBody] FirebaseLoginRequest req)
    {
        if (string.IsNullOrEmpty(req.IdToken))
        {
            return BadRequest("IdToken is required.");
        }

        return await _digitalInternkortService.LoginWithFirebase(req.IdToken);
    }

    /// <summary>
    /// Session hydration for phone-based login: authenticate with phone + accessToken stored after Firebase login.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<InternKortInformation>> GetInternkortInformationByPhone([FromBody] PhoneInternKortRequest req)
    {
        if (string.IsNullOrEmpty(req.Phone) || string.IsNullOrEmpty(req.AccessToken))
        {
            return BadRequest("Phone and AccessToken are required.");
        }

        return await _digitalInternkortService.GetInternkortInformationByPhone(req.Phone, req.AccessToken);
    }
}

public class DigitalInternKortRequest
{
    public string Email { get; set; } = null!;
    public string? AccessToken { get; set; }
}

public class FirebaseLoginRequest
{
    public string IdToken { get; set; } = null!;
}

public class PhoneInternKortRequest
{
    public string Phone { get; set; } = null!;
    public string AccessToken { get; set; } = null!;
}
}
