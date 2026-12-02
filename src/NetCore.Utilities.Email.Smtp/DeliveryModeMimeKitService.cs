using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ICG.NetCore.Utilities.Email.Smtp
{
    /// <summary>
    ///     An <see cref="IMimeKitService" /> that honors <see cref="EmailDeliveryOptions" />, capturing and/or redirecting
    ///     messages before handing them to the live <see cref="MimeKitService" />.
    /// </summary>
    public class DeliveryModeMimeKitService : IMimeKitService
    {
        private readonly IMimeKitService _liveService;
        private readonly IOptions<SmtpServiceOptions> _smtpOptions;
        private readonly IOptions<EmailDeliveryOptions> _deliveryOptions;
        private readonly IEmailDeliveryModeResolver _modeResolver;
        private readonly IEmailOutbox _outbox;
        private readonly IHostEnvironment _hostEnvironment;
        private readonly ILogger<DeliveryModeMimeKitService> _logger;

        /// <summary>
        ///     Creates the service
        /// </summary>
        /// <param name="liveService">The service used for live delivery, normally <see cref="MimeKitService" /></param>
        /// <param name="smtpOptions">SMTP options, used to determine if the provider is configured</param>
        /// <param name="deliveryOptions">Delivery options</param>
        /// <param name="modeResolver">Resolves the effective delivery mode</param>
        /// <param name="outbox">Where captured messages are stored</param>
        /// <param name="hostEnvironment">The host environment (optional)</param>
        /// <param name="logger">Logger (optional)</param>
        public DeliveryModeMimeKitService(IMimeKitService liveService, IOptions<SmtpServiceOptions> smtpOptions,
            IOptions<EmailDeliveryOptions> deliveryOptions, IEmailDeliveryModeResolver modeResolver, IEmailOutbox outbox,
            IHostEnvironment hostEnvironment = null, ILogger<DeliveryModeMimeKitService> logger = null)
        {
            _liveService = liveService;
            _smtpOptions = smtpOptions;
            _deliveryOptions = deliveryOptions;
            _modeResolver = modeResolver;
            _outbox = outbox;
            _hostEnvironment = hostEnvironment;
            _logger = logger ?? NullLogger<DeliveryModeMimeKitService>.Instance;
        }

        /// <inheritdoc />
        public async Task SendEmailAsync(MimeMessage toSend)
        {
            var configured = !string.IsNullOrWhiteSpace(_smtpOptions.Value?.Server);
            var mode = _modeResolver.Resolve(MimeMessageCaptureConverter.ProviderName, configured);

            switch (mode)
            {
                case EmailDeliveryMode.Capture:
                    await CaptureAsync(toSend, mode, false);
                    return;
                case EmailDeliveryMode.CaptureAndLive:
                    await CaptureAsync(toSend, mode, true);
                    await _liveService.SendEmailAsync(toSend);
                    return;
                case EmailDeliveryMode.Redirect:
                    Redirect(toSend);
                    await _liveService.SendEmailAsync(toSend);
                    return;
                default:
                    await _liveService.SendEmailAsync(toSend);
                    return;
            }
        }

        private async Task CaptureAsync(MimeMessage message, EmailDeliveryMode mode, bool sentLive)
        {
            var captured = MimeMessageCaptureConverter.ToCapturedEmail(message);
            captured.DeliveryMode = mode;
            captured.SentLive = sentLive;
            captured.EnvironmentName = _hostEnvironment?.EnvironmentName;
            await _outbox.SaveAsync(captured);
            _logger.LogWarning("Captured email {EmailId} '{Subject}' to {To} ({Mode}); see the email outbox",
                captured.Id, captured.Subject, string.Join(", ", captured.To.Select(t => t.Email)), mode);
        }

        private void Redirect(MimeMessage message)
        {
            var redirectTo = _deliveryOptions.Value.RedirectTo;
            message.Subject = EmailRedirectHelper.BuildRedirectedSubject(message.Subject,
                message.To.Mailboxes.Select(m => m.Address), message.Cc.Mailboxes.Select(m => m.Address),
                message.Bcc.Mailboxes.Select(m => m.Address));
            message.To.Clear();
            message.Cc.Clear();
            message.Bcc.Clear();
            message.To.Add(MailboxAddress.Parse(redirectTo));
            _logger.LogWarning("Redirecting email '{Subject}' to {RedirectTo}", message.Subject, redirectTo);
        }
    }
}
