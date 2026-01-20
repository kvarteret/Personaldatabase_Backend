using System;
using System.Threading.Tasks;
using KvarteretBackend.Application.DTOs.Personal;
using KvarteretBackend.Application.Services;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Database;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace KvarteretBackend.Controllers.Database;

[TestClass]
public class PersonalControllerTests
{
    [TestMethod]
    public async Task Add_Maps_Request_And_Returns_Id()
    {
        var service = new Mock<IPersonalService>();
        CreatePersonalRequest? captured = null;
        service
            .Setup(s => s.CreatePerson(It.IsAny<CreatePersonalRequest>()))
            .Callback<CreatePersonalRequest>(r => captured = r)
            .ReturnsAsync(42);

        var controller = CreateController(service.Object, new Mock<IPersonalKortService>().Object);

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
        Assert.IsNotNull(captured);
        Assert.AreEqual("Ada", captured.FirstName);
        Assert.AreEqual("Lovelace", captured.LastName);
        Assert.AreEqual("ada@example.org", captured.Email);
        Assert.AreEqual("F", captured.Gender);
        Assert.AreEqual("123", captured.Phone);
        Assert.AreEqual(new DateTime(2000, 1, 2), captured.BirthDate);
        Assert.AreEqual("Street 1", captured.StreetAddress);
        Assert.AreEqual("1234", captured.PostalCode);
    }

    [TestMethod]
    public async Task Update_Maps_Request_And_Returns_Ok()
    {
        var service = new Mock<IPersonalService>();
        UpdatePersonalRequest? captured = null;
        service
            .Setup(s => s.UpdatePerson(It.IsAny<UpdatePersonalRequest>()))
            .Callback<UpdatePersonalRequest>(r => captured = r)
            .Returns(Task.CompletedTask);

        var controller = CreateController(service.Object, new Mock<IPersonalKortService>().Object);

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
        Assert.IsNotNull(captured);
        Assert.AreEqual(7, captured.Id);
        Assert.AreEqual("Grace", captured.FirstName);
        Assert.AreEqual("Hopper", captured.LastName);
        Assert.AreEqual("grace@example.org", captured.Email);
        Assert.AreEqual("F", captured.Gender);
        Assert.AreEqual("321", captured.Phone);
        Assert.AreEqual(new DateTime(1999, 12, 31), captured.BirthDate);
        Assert.AreEqual("Street 2", captured.StreetAddress);
        Assert.AreEqual("5678", captured.PostalCode);
    }

    [TestMethod]
    public async Task Get_Returns_NotFound_When_Missing()
    {
        var service = new Mock<IPersonalService>();
        service.Setup(s => s.GetPerson(It.IsAny<int>())).ReturnsAsync((Personal?)null);

        var controller = CreateController(service.Object, new Mock<IPersonalKortService>().Object);

        var result = await controller.Get(123);

        Assert.IsInstanceOfType(result, typeof(NotFoundObjectResult));
    }

    [TestMethod]
    public async Task Remove_Deletes_Person_And_Returns_Ok()
    {
        var service = new Mock<IPersonalService>();
        service.Setup(s => s.DeletePerson(It.IsAny<int>())).Returns(Task.CompletedTask);

        var controller = CreateController(service.Object, new Mock<IPersonalKortService>().Object);

        var result = await controller.Remove(5);

        Assert.IsInstanceOfType(result, typeof(OkResult));
    }

    [TestMethod]
    public async Task AddKort_Calls_Service_And_Returns_Id()
    {
        var personalService = new Mock<IPersonalService>();
        var kortService = new Mock<IPersonalKortService>();
        kortService.Setup(s => s.CreateKort(3, "KORT1")).ReturnsAsync(99);

        var controller = CreateController(personalService.Object, kortService.Object);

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

    private static PersonalController CreateController(
        IPersonalService personalService,
        IPersonalKortService personalKortService)
    {
        var options = new DbContextOptionsBuilder<KvarteretDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new KvarteretDbContext(options);

        var userManager = CreateUserManager();
        var authService = new Mock<IAuthorizationService>().Object;
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new PersonalController(
            personalService,
            personalKortService,
            context,
            userManager,
            authService,
            loggerFactory);
    }

    private static UserManager<ApplicationUser> CreateUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new UserManager<ApplicationUser>(
            store.Object,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null);
    }
}
