using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Verv
{

[TestClass]
public class VervControllerTests
{
    [TestMethod]
    public async Task Get_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<VervController>(CreateReturns(
            getResult: Task.FromResult<Db.Verv?>(null)));

        var result = await controller.Get(4);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(Task<Db.Verv?> getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.IVervService"] = new()
            {
                ["Get"] = getResult
            },
            ["KvarteretBackend.Services.IVervService"] = new()
            {
                ["Get"] = getResult
            }
        };
    }
}
}
