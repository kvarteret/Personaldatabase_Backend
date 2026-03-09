#nullable enable
using System;
using System.Threading.Tasks;
using KvarteretBackend.Application.DTOs.Internkort;
using KvarteretBackend.Application.Exceptions;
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
/// 2. Db.Personal requests an access code by email from the internkort app
/// 3. This backend sends a 6-character access code by email to the personal
/// 4. Person enters the access code in the internkort app
/// 5. Internkort app stores the access token in local storage and uses it to authenticate with this backend to get the personal data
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
    /// The first step in the process of setting up the internkort app, request an access code by email.
    /// This will look for personal with the email and send an email with the access code to the email.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> RequestAccessTokenOnEmail([FromBody] DigitalInternKortRequest req)
    {
        if (string.IsNullOrEmpty(req.Email))
        {
            return BadRequest("Email is required.");
        }

        try
        {
            await _digitalInternkortService.RequestAccessTokenOnEmail(req.Email);
            return Ok();
        }
        catch (NotFoundException exception)
        {
            return NotFound(exception.Message);
        }
        catch (DuplicateException exception)
        {
            return Conflict(exception.Message);
        }
        catch (BusinessRuleException exception)
        {
            return BadRequest(exception.Message);
        }
    }


    /// <summary>
    /// Get the internkort information based on the accessToken and email.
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
}

public class DigitalInternKortRequest
{
    public string Email { get; set; } = null!;
    public string? AccessToken { get; set; }
}
}
