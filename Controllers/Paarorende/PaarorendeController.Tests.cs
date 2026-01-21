using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Paarorende
{

[TestClass]
public class PaarorendeControllerTests
{
    [TestMethod]
    public async Task Update_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<PaarorendeController>(CreateReturns(
            getResult: Task.FromResult<Db.Paarorende?>(null)));

        var model = new PaarorendeUpdateModel
        {
            id = 3,
            navn = "Test",
            telefon = "123"
        };

        var result = await controller.Update(model);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(Task<Db.Paarorende?> getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.Paarorende.IPaarorendeService"] = new()
            {
                ["Get"] = getResult
            }
        };
    }
}
}
