using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;
using Moq;
using Xunit;

namespace ICG.NetCore.Utilities.Email.Smtp.Tests
{
    public class DeliveryModeMimeKitServiceTests
    {
        private readonly Mock<IMimeKitService> _live = new();
        private readonly InMemoryEmailOutbox _outbox = new();

        private DeliveryModeMimeKitService Create(EmailDeliveryOptions delivery, string server = "smtp.test.com",
            string environment = "Development")
        {
            var env = new Mock<IHostEnvironment>();
            env.Setup(e => e.EnvironmentName).Returns(environment);
            var deliveryOptions = Options.Create(delivery);
            return new DeliveryModeMimeKitService(_live.Object,
                Options.Create(new SmtpServiceOptions { Server = server }), deliveryOptions,
                new EmailDeliveryModeResolver(deliveryOptions, env.Object), _outbox, env.Object, null);
        }

        private static MimeMessage Message()
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Sender", "from@test.com"));
            message.To.Add(MailboxAddress.Parse("to@test.com"));
            message.Cc.Add(MailboxAddress.Parse("cc@test.com"));
            message.Subject = "Welcome";
            var builder = new BodyBuilder { HtmlBody = "<p>Hello</p>" };
            builder.Attachments.Add("file.txt", Encoding.UTF8.GetBytes("abc"));
            message.Body = builder.ToMessageBody();
            return message;
        }

        [Fact]
        public async Task Live_ShouldSendWithoutCapturing()
        {
            var message = Message();

            await Create(new EmailDeliveryOptions()).SendEmailAsync(message);

            _live.Verify(l => l.SendEmailAsync(message), Times.Once);
            Assert.Empty(await _outbox.ListAsync());
        }

        [Fact]
        public async Task Capture_ShouldCaptureFullMessage_AndNotSend()
        {
            await Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.Capture }).SendEmailAsync(Message());

            _live.Verify(l => l.SendEmailAsync(It.IsAny<MimeMessage>()), Times.Never);
            var captured = Assert.Single(await _outbox.ListAsync());
            Assert.Equal("Smtp", captured.Provider);
            Assert.Equal(EmailDeliveryMode.Capture, captured.DeliveryMode);
            Assert.False(captured.SentLive);
            Assert.Equal("Development", captured.EnvironmentName);
            Assert.Equal("from@test.com", captured.From.Email);
            Assert.Equal("Sender", captured.From.Name);
            Assert.Equal("to@test.com", captured.To.Single().Email);
            Assert.Equal("cc@test.com", captured.Cc.Single().Email);
            Assert.Equal("Welcome", captured.Subject);
            Assert.Equal("<p>Hello</p>", captured.HtmlBody);
            var attachment = Assert.Single(captured.Attachments);
            Assert.Equal("file.txt", attachment.FileName);
            Assert.Equal(3, attachment.SizeBytes);
            Assert.Equal("message/rfc822", captured.RawContentType);
            Assert.Contains("Subject: Welcome", captured.RawContent);
        }

        [Fact]
        public async Task MissingServer_ShouldAutoCapture_OutsideProduction()
        {
            await Create(new EmailDeliveryOptions(), server: null).SendEmailAsync(Message());

            _live.Verify(l => l.SendEmailAsync(It.IsAny<MimeMessage>()), Times.Never);
            Assert.Single(await _outbox.ListAsync());
        }

        [Fact]
        public async Task MissingServer_ShouldStillSendLive_InProduction()
        {
            await Create(new EmailDeliveryOptions(), server: null, environment: "Production").SendEmailAsync(Message());

            _live.Verify(l => l.SendEmailAsync(It.IsAny<MimeMessage>()), Times.Once);
            Assert.Empty(await _outbox.ListAsync());
        }

        [Fact]
        public async Task Capture_InProduction_ShouldThrow()
        {
            var service = Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.Capture },
                environment: "Production");

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.SendEmailAsync(Message()));
            _live.Verify(l => l.SendEmailAsync(It.IsAny<MimeMessage>()), Times.Never);
        }

        [Fact]
        public async Task CaptureAndLive_ShouldCaptureAndSend()
        {
            var message = Message();

            await Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.CaptureAndLive }).SendEmailAsync(message);

            _live.Verify(l => l.SendEmailAsync(message), Times.Once);
            Assert.True(Assert.Single(await _outbox.ListAsync()).SentLive);
        }

        [Fact]
        public async Task Redirect_ShouldReplaceRecipients_AndSend()
        {
            var message = Message();
            message.Bcc.Add(MailboxAddress.Parse("bcc@test.com"));

            await Create(new EmailDeliveryOptions { Mode = EmailDeliveryMode.Redirect, RedirectTo = "qa@test.com" })
                .SendEmailAsync(message);

            _live.Verify(l => l.SendEmailAsync(message), Times.Once);
            Assert.Equal("qa@test.com", message.To.Mailboxes.Single().Address);
            Assert.Empty(message.Cc);
            Assert.Empty(message.Bcc);
            Assert.Equal("[Redirected | To: to@test.com | Cc: cc@test.com | Bcc: bcc@test.com] Welcome", message.Subject);
        }
    }
}
