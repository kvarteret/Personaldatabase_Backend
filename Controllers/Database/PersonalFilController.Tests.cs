using System;
using System.Threading.Tasks;
using KvarteretBackend.Application.Services;
using KvarteretBackend.Data;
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
public class PersonalFilControllerTests
{
    [TestMethod]
    public async Task GetFile_Returns_NoContent_When_Missing()
    {
        var filService = new Mock<IFilManagementService>();
        filService.Setup(s => s.GetFileById(It.IsAny<int>()))
            .ReturnsAsync((Models.Database.PersonalFil?)null);

        var controller = CreateController(filService.Object);

        var result = await controller.GetFile(123);

        Assert.IsInstanceOfType(result, typeof(NoContentResult));
    }

    [TestMethod]
    public async Task RemoveUnused_Returns_Removed_Count()
    {
        var filService = new Mock<IFilManagementService>();
        filService.Setup(s => s.RemoveUnusedFiles()).ReturnsAsync(7);

        var controller = CreateController(filService.Object);

        var result = await controller.RemoveUnused();

        var ok = result as OkObjectResult;
        Assert.IsNotNull(ok);
        var removedCountProperty = ok.Value.GetType().GetProperty("removedCount");
        Assert.IsNotNull(removedCountProperty);
        Assert.AreEqual(7, removedCountProperty.GetValue(ok.Value));
    }

    private static PersonalFilController CreateController(IFilManagementService filService)
    {
        var options = new DbContextOptionsBuilder<KvarteretDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new KvarteretDbContext(options);

        var userManager = CreateUserManager();
        var authService = new Mock<IAuthorizationService>().Object;
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new PersonalFilController(
            context,
            userManager,
            authService,
            loggerFactory,
            filService);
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
