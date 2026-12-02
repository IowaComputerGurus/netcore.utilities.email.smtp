using System.IO;
using System.Linq;
using System.Text;
using MimeKit;

namespace ICG.NetCore.Utilities.Email.Smtp
{
    /// <summary>
    ///     Converts a <see cref="MimeMessage" /> into a provider-neutral <see cref="CapturedEmail" />
    /// </summary>
    public static class MimeMessageCaptureConverter
    {
        /// <summary>
        ///     The provider name recorded on captured messages
        /// </summary>
        public const string ProviderName = "Smtp";

        /// <summary>
        ///     Creates a <see cref="CapturedEmail" /> from the message, including the full .eml as raw content
        /// </summary>
        public static CapturedEmail ToCapturedEmail(MimeMessage message)
        {
            var captured = new CapturedEmail
            {
                Provider = ProviderName,
                From = ToAddress(message.From.Mailboxes.FirstOrDefault()),
                ReplyTo = ToAddress(message.ReplyTo.Mailboxes.FirstOrDefault()),
                Subject = message.Subject,
                HtmlBody = message.HtmlBody,
                TextBody = message.TextBody,
                RawContentType = "message/rfc822"
            };
            captured.To.AddRange(message.To.Mailboxes.Select(ToAddress));
            captured.Cc.AddRange(message.Cc.Mailboxes.Select(ToAddress));
            captured.Bcc.AddRange(message.Bcc.Mailboxes.Select(ToAddress));

            foreach (var part in message.Attachments.OfType<MimePart>())
            {
                using var content = new MemoryStream();
                part.Content?.DecodeTo(content);
                captured.Attachments.Add(CapturedEmailAttachment.FromContent(part.FileName, part.ContentType.MimeType,
                    content.ToArray()));
            }

            using var raw = new MemoryStream();
            message.WriteTo(raw);
            captured.RawContent = Encoding.UTF8.GetString(raw.ToArray());
            return captured;
        }

        private static CapturedEmailAddress ToAddress(MailboxAddress address) =>
            address == null ? null : new CapturedEmailAddress(address.Address, address.Name);
    }
}
