using System.Collections.Generic;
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
    public void Add_Returns_Conflict_When_Name_Taken()
    {
        var controller = ControllerTestFactory.CreateController<KursController>(CreateReturns(
            nameExists: true,
            addResult: 42,
            getResult: null));

        var model = new KursAddModel
        {
            navn = "Testkurs",
            beskrivelse = "Beskrivelse"
        };

        var result = controller.Add(model);

        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));
    }

    [TestMethod]
    public void Get_Returns_NotFound_When_Missing()
    {
        var controller = ControllerTestFactory.CreateController<KursController>(CreateReturns(
            nameExists: false,
            addResult: 42,
            getResult: null));

        var result = controller.Get(5);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    private static Dictionary<string, Dictionary<string, object>> CreateReturns(
        bool nameExists,
        int addResult,
        Db.Kurs? getResult)
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.IKursService"] = new()
            {
                ["NameExists"] = nameExists,
                ["Add"] = addResult,
                ["Get"] = getResult
            },
            ["KvarteretBackend.Services.IKursService"] = new()
            {
                ["NameExists"] = nameExists,
                ["Add"] = addResult,
                ["Get"] = getResult
            }
        };
    }
}
}
