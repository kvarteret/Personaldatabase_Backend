using System.Threading.Tasks;
using KvarteretBackend.Models;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using KvarteretBackend.Application.Services.Messaging;

namespace KvarteretBackend.Application.Services.Messaging;

[TestClass]
public class EmailSenderTests
{
    [Ignore("This test requires a valid email account")]
    [TestMethod]
    public async Task SendEmailAsyncTest()
    {
        var email = "mathiash98@gmail.com";
        var subject = "Test";
        var message = "This is a test email";
        var options = new SmtpEmailSettings()
        {
            Server = "smtp.gmail.com",
            SenderName = "Kvarteret Internbevis",
            SenderEmail = "noreply@kvarteret.no",
            Account = "noreply@kvarteret.no",
            Password = "<PASSWORD>",
        };

        var optionsMock = new Mock<IOptions<SmtpEmailSettings>>();
        optionsMock.Setup(x => x.Value).Returns(options);
        var emailSender = new SmtpEmailSender(optionsMock.Object);

        await emailSender.SendEmailAsync(email, subject, message);
        
        Assert.IsTrue(true);
    }

}