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
public class HistorieKursControllerTests
{
    [TestMethod]
    public async Task Update_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<HistorieKursController>(CreateReturns(
            getResult: Task.FromResult<Db.Historie_Kurs?>(null)));

        var model = new HistorieKursUpdateModel
        {
            id = 8,
            gjennomfort_dato = 202401
        };

        var result = await controller.Update(model);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(Task<Db.Historie_Kurs?> getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.Historie.IHistorieKursService"] = new()
            {
                ["Get"] = getResult
            }
        };
    }
}
}
