using System.Collections.Generic;
using System.Threading.Tasks;
using KvarteretBackend.Application.DTOs.Personal;
using KvarteretBackend.Models.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using KvarteretBackend.Controllers.TestSupport;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Personal
{

[TestClass]
public class PersonalControllerTests
{
    [TestMethod]
    public async Task Add_Returns_Id()
    {
        var controller = ControllerTestFactory.CreateController<PersonalController>(CreateServiceReturns());

        var model = new PersonalAddModel
        {
            fornavn = "Ada",
            etternavn = "Lovelace",
            epost = "ada@example.org",
            kjonn = "F",
            telefon = "123",
            fodselsdato = "2000-01-02",
            gateadresse = "Street 1",
            postnummerid = "1234"
        };

        var result = await controller.Add(model);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(42, ok.Value);
    }

    [TestMethod]
    public async Task Update_Returns_Ok()
    {
        var controller = ControllerTestFactory.CreateController<PersonalController>(CreateServiceReturns());

        var model = new PersonalUpdateModel
        {
            id = 7,
            fornavn = "Grace",
            etternavn = "Hopper",
            epost = "grace@example.org",
            kjonn = "F",
            telefon = "321",
            fodselsdato = "1999-12-31",
            gateadresse = "Street 2",
            postnummerid = "5678"
        };

        var result = await controller.Update(model);

        Assert.IsInstanceOfType(result, typeof(OkResult));
    }

    [TestMethod]
    public async Task Get_Missing_Returns_NotFound_Or_NoContent()
    {
        var controller = ControllerTestFactory.CreateController<PersonalController>(CreateServiceReturns());

        var result = await controller.Get(123);

        Assert.IsTrue(result is NotFoundObjectResult || result is NoContentResult);
    }

    [TestMethod]
    public async Task Remove_Returns_Ok()
    {
        var controller = ControllerTestFactory.CreateController<PersonalController>(CreateServiceReturns());

        var result = await controller.Remove(5);

        Assert.IsInstanceOfType(result, typeof(OkResult));
    }

    [TestMethod]
    public async Task AddKort_Returns_Id()
    {
        var controller = ControllerTestFactory.CreateController<PersonalController>(CreateServiceReturns());

        var model = new PersonalKortAddModel
        {
            id_personal = 3,
            kortnummer = "KORT1"
        };

        var result = await controller.AddKort(model);

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        Assert.AreEqual(99, ok.Value);
    }

    private static Dictionary<string, Dictionary<string, object>> CreateServiceReturns()
    {
        return new Dictionary<string, Dictionary<string, object>>
        {
            ["KvarteretBackend.Application.Services.Personal.IPersonalService"] = new()
            {
                ["CreatePerson"] = Task.FromResult(42),
                ["UpdatePerson"] = Task.CompletedTask,
                ["GetPerson"] = Task.FromResult<Db.Personal?>(null),
                ["DeletePerson"] = Task.CompletedTask,
                ["GetPingvinSum"] = Task.FromResult(0),
                ["GetAllGrupper"] = Task.FromResult(new List<Db.HistorieListItemForPersonal>())
            },
            ["KvarteretBackend.Application.Services.Personal.IPersonalKortService"] = new()
            {
                ["CreateKort"] = Task.FromResult(99),
                ["GetKortById"] = Task.FromResult<Db.Personal_Kort?>(null),
                ["GetAllKortForPerson"] = Task.FromResult(new List<Db.Personal_Kort>())
            }
        };
    }

}
}
