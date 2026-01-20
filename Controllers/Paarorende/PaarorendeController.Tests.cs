using System.Collections.Generic;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;

namespace KvarteretBackend.Controllers;

[TestClass]
public class PaarorendeControllerTests
{
    [TestMethod]
    public void Update_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<PaarorendeController>(CreateReturns(
            getResult: null));

        var model = new PaarorendeUpdateModel
        {
            id = 3,
            navn = "Test",
            telefon = "123"
        };

        var result = controller.Update(model);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(Paarorende? getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.IPaarorendeService"] = new()
            {
                ["Get"] = getResult
            },
            ["KvarteretBackend.Services.IPaarorendeService"] = new()
            {
                ["Get"] = getResult
            }
        };
    }
}
