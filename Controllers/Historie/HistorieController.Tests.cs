using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Historie
{

[TestClass]
public class HistorieControllerTests
{
    [TestMethod]
    public async Task Get_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<HistorieController>(CreateReturns(
            getResult: Task.FromResult<Db.Historie?>(null)));

        var result = await controller.Get(77);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(Task<Db.Historie?> getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.IHistorieService"] = new()
            {
                ["Get"] = getResult
            },
            ["KvarteretBackend.Services.IHistorieService"] = new()
            {
                ["Get"] = getResult
            }
        };
    }
}
}
