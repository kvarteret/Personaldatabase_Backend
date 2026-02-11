using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace KvarteretBackend.Controllers
{

[Route("api/[controller]")]
public class VersionController(IOptions<VersionOptions> versionOptions) : Controller
{
    [AllowAnonymous]
    [HttpGet("")]
    public VersionOptions GetVersion() => versionOptions.Value;
}

public class VersionOptions
{
    public string BuildDate { get; set; } = null!;
}
}
