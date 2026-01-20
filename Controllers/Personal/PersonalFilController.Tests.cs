using System.Threading.Tasks;
using KvarteretBackend.Application.Services.Personal;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Db = KvarteretBackend.Models.Database;

namespace KvarteretBackend.Controllers.Personal
{

[TestClass]
public class PersonalFilControllerTests
{
    [TestMethod]
    public async Task GetFile_Returns_NoContent_When_Missing()
    {
        var filService = new Mock<IFilManagementService>();
        filService.Setup(s => s.GetFileById(It.IsAny<int>()))
            .ReturnsAsync((Db.PersonalFil?)null);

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
        var userManager = CreateUserManager();
        var authService = new Mock<IAuthorizationService>().Object;
        var loggerFactory = LoggerFactory.Create(_ => { });

        return new PersonalFilController(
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
}
