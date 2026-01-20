using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Grupper
{

[TestClass]
public class GrupperControllerTests
{
    [TestMethod]
    public async Task Add_Returns_Conflict_When_Name_Taken()
    {
        var controller = ControllerTestFactory.CreateController<GrupperController>(CreateReturns(
            nameExists: Task.FromResult(true),
            addResult: Task.FromResult(10),
            getResult: new ValueTask<Db.Grupper?>(result: null)));

        var model = new GrupperAddModel
        {
            navn = "Testgruppe",
            beskrivelse = "Beskrivelse"
        };

        var result = await controller.Add(model);

        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));
    }

    [TestMethod]
    public async Task Get_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<GrupperController>(CreateReturns(
            nameExists: Task.FromResult(false),
            addResult: Task.FromResult(10),
            getResult: new ValueTask<Db.Grupper?>(result: null)));

        var result = await controller.Get(12);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(
        Task<bool> nameExists,
        Task<int> addResult,
        ValueTask<Db.Grupper?> getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.IGrupperService"] = new()
            {
                ["NameExists"] = nameExists,
                ["Add"] = addResult,
                ["Get"] = getResult
            },
            ["KvarteretBackend.Services.IGrupperService"] = new()
            {
                ["NameExists"] = nameExists,
                ["Add"] = addResult,
                ["Get"] = getResult
            }
        };
    }
}
}
