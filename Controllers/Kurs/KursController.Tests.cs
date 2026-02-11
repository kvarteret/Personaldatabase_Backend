using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Kurs
{

[TestClass]
public class KursControllerTests
{
    [TestMethod]
    public async Task Add_Returns_Conflict_When_Name_Taken()
    {
        var controller = ControllerTestFactory.CreateController<KursController>(CreateReturns(
            nameExists: Task.FromResult(true),
            addResult: Task.FromResult(42),
            getResult: Task.FromResult<Db.Kurs?>(null)));

        var model = new KursAddModel
        {
            navn = "Testkurs",
            beskrivelse = "Beskrivelse"
        };

        var result = await controller.Add(model);

        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));
    }

    [TestMethod]
    public async Task Get_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<KursController>(CreateReturns(
            nameExists: Task.FromResult(false),
            addResult: Task.FromResult(42),
            getResult: Task.FromResult<Db.Kurs?>(null)));

        var result = await controller.Get(5);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(
        Task<bool> nameExists,
        Task<int> addResult,
        Task<Db.Kurs?> getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.Kurs.IKursService"] = new()
            {
                ["NameExists"] = nameExists,
                ["Add"] = addResult,
                ["Get"] = getResult
            }
        };
    }
}
}
