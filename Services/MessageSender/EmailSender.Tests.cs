using System.Threading.Tasks;
using KvarteretBackend.Models;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace KvarteretBackend.Services.MessageSender;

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
            Port = 587,
            SenderName = "Kvarteret Internbevis",
            SenderEmail = "noreply@kvarteret.no",
            Account = "noreply@kvarteret.no",
            Password = "PASSWORD",
            UseSsl = true,
        };

        var optionsMock = new Mock<IOptions<SmtpEmailSettings>>();
        optionsMock.Setup(x => x.Value).Returns(options);
        var emailSender = new SmtpEmailSender(optionsMock.Object);

        await emailSender.SendEmailAsync(email, subject, message);
        
        Assert.IsTrue(true);
    }

}