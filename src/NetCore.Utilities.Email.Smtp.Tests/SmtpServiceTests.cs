using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MimeKit;
using Moq;
using Xunit;

namespace ICG.NetCore.Utilities.Email.Smtp.Tests
{
    public class SmtpServiceTests
    {
        private readonly Mock<IMimeKitService> _mimeKitServiceMock;
        private readonly Mock<IMimeMessageFactory> _mimeMessageFactoryMock;
        private readonly SmtpServiceOptions _options = new SmtpServiceOptions()
        {
            AdminEmail = "admin@test.com",
            Port = 15,
            UseSsl = true,
            SenderUsername = "User",
            SenderPassword = "Password",
            Server = "Server",
            AddEnvironmentSuffix = false,
            AlwaysTemplateEmails = false
        };
        private readonly IEmailService _service;

        public SmtpServiceTests()
        {
            _mimeKitServiceMock = new Mock<IMimeKitService>();
            _mimeMessageFactoryMock = new Mock<IMimeMessageFactory>();
            _service = new SmtpService(new OptionsWrapper<SmtpServiceOptions>(_options), _mimeMessageFactoryMock.Object,
                _mimeKitServiceMock.Object);
        }

        [Fact]
        public void AdminEmail_ShouldReturnConfigurationEmail()
        {
            //Arrange
            var expectedEmail = "admin@test.com";

            //Act
            var result = _service.AdminEmail;

            //Assert
            Assert.Equal(expectedEmail, result);
        }

        [Fact]
        public void AdminEmail_ShouldReturnNullWhenNoConfiguration()
        {
            //Arrange
            var testService = new SmtpService(new OptionsWrapper<SmtpServiceOptions>(null), _mimeMessageFactoryMock.Object, _mimeKitServiceMock.Object);

            //Act
            var result = testService.AdminEmail;

            //Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task SendToAdministratorAsync_ShouldSend_DefaultingFromAndToAddress()
        {
            //Arrange
            var subject = "Test";
            var message = "Message";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, _options.AdminEmail, null, subject, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageToAdministratorAsync(subject, message);

            //Verify
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendToAdministrator_ShouldSend_DefaultingFromAndToAddress_WithCCRecipients()
        {
            //Arrange
            var subject = "Test";
            var message = "Message";
            var cc = new List<string> {"recipient@test.com"};
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, _options.AdminEmail, cc, subject, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageToAdministratorAsync(cc, subject, message);

            //Verify
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessage_WithoutCCRecipients_ShouldSend_DefaultingFromAddress()
        {
            //Arrange
            var to = "tester@test.com";
            var subject = "test";
            var message = "message";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, null, subject, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageAsync(to, subject, message);

            //Verify
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessageWithReplyTo_WithoutCCRecipients_ShouldSend_DefaultingFromAddress()
        {
            //Arrange
            var replyTo = "me@me.com";
            var replyToName = "Bob";
            var to = "tester@test.com";
            var subject = "test";
            var message = "message";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, null, subject, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendWithReplyToAsync(replyTo, replyToName, to, subject, message);

            //Verify
            Assert.Single(mimeMessage.ReplyTo);
            var replyToAsAdded = mimeMessage.ReplyTo.First();
            Assert.Equal("\"Bob\" <me@me.com>", replyToAsAdded.ToString());
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessage_WithCCRecipients_ShouldSend_DefaultingFromAddress()
        {
            //Arrange
            var to = "tester@test.com";
            var cc = new List<string> {"Person1@test.com"};
            var subject = "test";
            var message = "message";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, cc, subject, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageAsync(to, cc, subject, message);

            //Verify
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessageWithReplyTo_WithCCRecipients_ShouldSend_DefaultingFromAddress()
        {
            //Arrange
            var replyTo = "me@me.com";
            var replyToName = "Bob";
            var to = "tester@test.com";
            var cc = new List<string> { "Person1@test.com" };
            var subject = "test";
            var message = "message";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, cc, subject, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendWithReplyToAsync(replyTo, replyToName, to, cc, subject, message);

            //Verify
            Assert.Single(mimeMessage.ReplyTo);
            var replyToAsAdded = mimeMessage.ReplyTo.First();
            Assert.Equal("\"Bob\" <me@me.com>", replyToAsAdded.ToString());
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessageWithAttachment_ShouldSend_DefaultingFromAddress()
        {
            //Arrange
            var to = "tester@test.com";
            var cc = new List<string> { "Person1@test.com" };
            var subject = "test";
            var fileContent = Encoding.ASCII.GetBytes("Testing");
            var fileName = "test.txt";
            var message = "message";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessageWithAttachment(_options.AdminEmail, _options.AdminName, to, cc, subject, fileContent, fileName, message, ""))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageWithAttachmentAsync(to, cc, subject, fileContent, fileName, message, null);

            //Assets
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessage_ShouldPassOptionalTemplateName_ToMessageMethods()
        {
            //Arrange
            var to = "tester@test.com";
            var cc = new List<string> { "Person1@test.com" };
            var subject = "test";
            var message = "message";
            var requestedTemplate = "Test";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, cc, subject, message, requestedTemplate))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageAsync(to, cc, subject, message, null, requestedTemplate);

            //Assets
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessageWithReplyTo_ShouldPassOptionalTemplateName_ToMessageMethods()
        {
            //Arrange
            var replyTo = "me@me.com";
            var replyToName = "Bob";
            var to = "tester@test.com";
            var cc = new List<string> { "Person1@test.com" };
            var subject = "test";
            var message = "message";
            var requestedTemplate = "Test";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, cc, subject, message, requestedTemplate))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendWithReplyToAsync(replyTo, replyToName, to, cc, subject, message, null, requestedTemplate);

            //Assets
            Assert.Single(mimeMessage.ReplyTo);
            var replyToAsAdded = mimeMessage.ReplyTo.First();
            Assert.Equal("\"Bob\" <me@me.com>", replyToAsAdded.ToString());
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessageWithAttachment_ShouldPassOptionalTemplateName_ToMessageMethods()
        {
            //Arrange
            var to = "tester@test.com";
            var cc = new List<string> { "Person1@test.com" };
            var subject = "test";
            var fileContent = Encoding.ASCII.GetBytes("Testing");
            var fileName = "test.txt";
            var message = "message";
            var requestedTemplate = "Test";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessageWithAttachment(_options.AdminEmail, _options.AdminName, to, cc, subject, fileContent, fileName, message, requestedTemplate))
                .Returns(mimeMessage).Verifiable();

            //Act
            await _service.SendMessageWithAttachmentAsync(to, cc, subject, fileContent, fileName, message, null, requestedTemplate);

            //Assets
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendWithCustomFromEmailAsync_ShouldSend_WithCustomSender()
        {
            var from = "custom@test.com";
            var fromName = "Custom Sender";
            var to = "recipient@test.com";
            var subject = "Subject";
            var bodyHtml = "<p>Body</p>";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(from, fromName, to, null, subject, bodyHtml, ""))
                .Returns(mimeMessage).Verifiable();
            await _service.SendWithCustomFromEmailAsync(from, fromName, to, subject, bodyHtml);
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendMessageAsync_WithTokens_ShouldReplaceTokens()
        {
            var to = "recipient@test.com";
            var subject = "Subject";
            var tokens = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("{Name}", "World") };
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(_options.AdminEmail, _options.AdminName, to, null, subject, "Hello, World", ""))
                .Returns(mimeMessage).Verifiable();

            await _service.SendMessageAsync(to, subject, "Hello, {Name}", tokens);

            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendWithCustomFromEmailAsync_ShouldSend_WithTokens()
        {
            var from = "custom@test.com";
            var fromName = "Custom Sender";
            var to = "recipient@test.com";
            var subject = "Subject";
            var bodyHtml = "Hello, {Name}";
            var tokens = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("{Name}", "World") };
            var expectedBody = "Hello, World";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(from, fromName, to, null, subject, expectedBody, ""))
                .Returns(mimeMessage).Verifiable();
            await _service.SendWithCustomFromEmailAsync(from, fromName, to, subject, bodyHtml, tokens);
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendWithCustomFromEmailAsync_ShouldSend_WithCC()
        {
            var from = "custom@test.com";
            var fromName = "Custom Sender";
            var to = "recipient@test.com";
            var cc = new List<string> { "cc@test.com" };
            var subject = "Subject";
            var bodyHtml = "<p>Body</p>";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(from, fromName, to, cc, subject, bodyHtml, ""))
                .Returns(mimeMessage).Verifiable();
            await _service.SendWithCustomFromEmailAsync(from, fromName, to, cc, subject, bodyHtml);
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendWithCustomFromEmailAsync_ShouldSend_WithCCAndTokens()
        {
            var from = "custom@test.com";
            var fromName = "Custom Sender";
            var to = "recipient@test.com";
            var cc = new List<string> { "cc@test.com" };
            var subject = "Subject";
            var bodyHtml = "Hello, {Name}";
            var tokens = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("{Name}", "World") };
            var expectedBody = "Hello, World";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(from, fromName, to, cc, subject, expectedBody, ""))
                .Returns(mimeMessage).Verifiable();
            await _service.SendWithCustomFromEmailAsync(from, fromName, to, cc, subject, bodyHtml, tokens);
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendWithCustomFromEmailAsync_ShouldSend_WithTemplateAndSenderKey()
        {
            var from = "custom@test.com";
            var fromName = "Custom Sender";
            var to = "recipient@test.com";
            var cc = new List<string> { "cc@test.com" };
            var subject = "Subject";
            var bodyHtml = "<p>Body</p>";
            var tokens = new List<KeyValuePair<string, string>>();
            var templateName = "CustomTemplate";
            var senderKeyName = "SenderKey";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessage(from, fromName, to, cc, subject, bodyHtml, templateName))
                .Returns(mimeMessage).Verifiable();
            await _service.SendWithCustomFromEmailAsync(from, fromName, to, cc, subject, bodyHtml, tokens, templateName, senderKeyName);
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }

        [Fact]
        public async Task SendWithCustomFromEmailAndAttachmentAsync_ShouldSend_WithAllParameters()
        {
            var from = "custom@test.com";
            var fromName = "Custom Sender";
            var to = "recipient@test.com";
            var cc = new List<string> { "cc@test.com" };
            var subject = "Subject";
            var fileContent = Encoding.ASCII.GetBytes("Attachment");
            var fileName = "file.txt";
            var bodyHtml = "Hello, {Name}";
            var tokens = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("{Name}", "World") };
            var expectedBody = "Hello, World";
            var templateName = "CustomTemplate";
            var senderKeyName = "SenderKey";
            var mimeMessage = new MimeMessage();
            _mimeMessageFactoryMock
                .Setup(f => f.CreateFromMessageWithAttachment(from, fromName, to, cc, subject, fileContent, fileName, expectedBody, templateName))
                .Returns(mimeMessage).Verifiable();
            await _service.SendWithCustomFromEmailAndAttachmentAsync(from, fromName, to, cc, subject, fileContent, fileName, bodyHtml, tokens, templateName, senderKeyName);
            _mimeMessageFactoryMock.Verify();
            _mimeKitServiceMock.Verify(k => k.SendEmailAsync(mimeMessage));
        }
    }
}
