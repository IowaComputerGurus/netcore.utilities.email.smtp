using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ICG.NetCore.Utilities.Email.Smtp
{
    /// <inheritdoc />
    public class SmtpService : IEmailService
    {
        private readonly SmtpServiceOptions _serviceOptions;
        private readonly IMimeMessageFactory _mimeMessageFactory;
        private readonly IMimeKitService _mimeKitService;

        /// <inheritdoc />
        public string AdminEmail => _serviceOptions?.AdminEmail;

        /// <inheritdoc />
        public string AdminName => _serviceOptions?.AdminName;
        
        /// <summary>
        ///     DI Capable Constructor for SMTP message delivery using MimeKit/MailKit
        /// </summary>
        /// <param name="serviceOptions"></param>
        /// <param name="mimeMessageFactory"></param>
        /// <param name="mimeKitService"></param>
        public SmtpService(IOptions<SmtpServiceOptions> serviceOptions, IMimeMessageFactory mimeMessageFactory,
            IMimeKitService mimeKitService)
        {
            _serviceOptions = serviceOptions.Value;
            _mimeMessageFactory = mimeMessageFactory;
            _mimeKitService = mimeKitService;
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageToAdministratorAsync(string subject, string bodyHtml)
        {
            //Force to address
            return await SendMessageAsync(_serviceOptions.AdminEmail, null, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageToAdministratorAsync(IEnumerable<string> ccAddressList, string subject, string bodyHtml)
        {
            return await SendMessageAsync(_serviceOptions.AdminEmail, ccAddressList, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageAsync(string toAddress, string subject, string bodyHtml)
        {
            //Call full overload
            return await SendMessageAsync(toAddress, null, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageAsync(string toAddress, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens)
        {
            return await SendMessageAsync(toAddress, null, subject, bodyHtml, tokens, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageAsync(string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml)
        {
            return await SendMessageAsync(toAddress, ccAddressList, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageAsync(string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens)
        {
            return await SendMessageAsync(toAddress, ccAddressList, subject, bodyHtml, tokens, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageAsync(string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml,
            List<KeyValuePair<string, string>> tokens,
            string templateName, string senderKeyName = "")
        {
            //TODO: Optimize this
            if (tokens != null)
            {
                foreach (var item in tokens)
                {
                    bodyHtml = bodyHtml.Replace(item.Key, item.Value);
                }
            }

            //Convert to a mime message
            var toSend = _mimeMessageFactory.CreateFromMessage(_serviceOptions.AdminEmail, _serviceOptions.AdminName, toAddress, ccAddressList,
                subject, bodyHtml, templateName);

            //Send
            await _mimeKitService.SendEmailAsync(toSend);

            return true; //Success
        }

        /// <inheritdoc />
        public async Task<bool> SendMessageWithAttachmentAsync(string toAddress, IEnumerable<string> ccAddressList, string subject,
            byte[] fileContent, string fileName, string bodyHtml, List<KeyValuePair<string, string>> tokens, string templateName = "", string senderKeyName = "")
        {
            //TODO: Optimize this
            if (tokens != null)
            {
                foreach (var item in tokens)
                {
                    bodyHtml = bodyHtml.Replace(item.Key, item.Value);
                }
            }

            //Covert to a mime message
            var toSend = _mimeMessageFactory.CreateFromMessageWithAttachment(_serviceOptions.AdminEmail, _serviceOptions.AdminName, toAddress,
                ccAddressList, subject, fileContent, fileName, bodyHtml, templateName);

            //Send
            await _mimeKitService.SendEmailAsync(toSend);

            return true;
        }

        /// <inheritdoc />
        public async Task<bool> SendWithReplyToAsync(string replyToAddress, string replyToName, string toAddress, string subject, string bodyHtml)
        {
            //Call full overload
            return await SendWithReplyToAsync(replyToAddress, replyToName, toAddress, null, subject, bodyHtml);
        }

        /// <inheritdoc />
        public async Task<bool> SendWithReplyToAsync(string replyToAddress, string replyToName, string toAddress, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens)
        {
            //Call full overload
            return await SendWithReplyToAsync(replyToAddress, replyToName, toAddress, null, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithReplyToAsync(string replyToAddress, string replyToName, string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml)
        {
            //Call full overload
            return await SendWithReplyToAsync(replyToAddress, replyToName, toAddress, ccAddressList, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithReplyToAsync(string replyToAddress, string replyToName, string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens)
        {
            //Call full overload
            return await SendWithReplyToAsync(replyToAddress, replyToName, toAddress, ccAddressList, subject, bodyHtml, tokens, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithReplyToAsync(string replyToAddress, string replyToName, string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens, string templateName, string senderKeyName = "")
        {
            if (string.IsNullOrEmpty(replyToAddress))
                throw new ArgumentNullException(nameof(replyToAddress));

            if (tokens != null)
            {
                foreach (var item in tokens)
                {
                    bodyHtml = bodyHtml.Replace(item.Key, item.Value);
                }
            }

            //Get the message to send
            var toSend = _mimeMessageFactory.CreateFromMessage(_serviceOptions.AdminEmail, _serviceOptions.AdminName, toAddress, ccAddressList,
                subject, bodyHtml, templateName);

            //Add the reply to if needed
            if (!string.IsNullOrEmpty(replyToAddress))
            {
                var address = MailboxAddress.Parse(replyToAddress);
                if(!string.IsNullOrEmpty(replyToName))
                    address.Name = replyToName;
                toSend.ReplyTo.Add(address);
            }

            //Send
            await _mimeKitService.SendEmailAsync(toSend);
            return true;
        }

        /// <inheritdoc />
        public async Task<bool> SendWithCustomFromEmailAsync(string fromAddress, string fromName, string toAddress, string subject, string bodyHtml)
        {
            return await SendWithCustomFromEmailAsync(fromAddress, fromName, toAddress, null, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithCustomFromEmailAsync(string fromAddress, string fromName, string toAddress, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens)
        {
            return await SendWithCustomFromEmailAsync(fromAddress, fromName, toAddress, null, subject, bodyHtml, tokens, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithCustomFromEmailAsync(string fromAddress, string fromName, string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml)
        {
            return await SendWithCustomFromEmailAsync(fromAddress, fromName, toAddress, ccAddressList, subject, bodyHtml, null, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithCustomFromEmailAsync(string fromAddress, string fromName, string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens)
        {
            return await SendWithCustomFromEmailAsync(fromAddress, fromName, toAddress, ccAddressList, subject, bodyHtml, tokens, "");
        }

        /// <inheritdoc />
        public async Task<bool> SendWithCustomFromEmailAsync(string fromAddress, string fromName, string toAddress, IEnumerable<string> ccAddressList, string subject, string bodyHtml, List<KeyValuePair<string, string>> tokens, string templateName, string senderKeyName = "")
        {
            if (tokens != null)
            {
                foreach (var item in tokens)
                {
                    bodyHtml = bodyHtml.Replace(item.Key, item.Value);
                }
            }
            var toSend = _mimeMessageFactory.CreateFromMessage(fromAddress, fromName, toAddress, ccAddressList, subject, bodyHtml, templateName);
            await _mimeKitService.SendEmailAsync(toSend);
            return true;
        }


        /// <inheritdoc />
        public async Task<bool> SendWithCustomFromEmailAndAttachmentAsync(string fromAddress, string fromName, string toAddress, IEnumerable<string> ccAddressList, string subject,
        byte[] fileContent, string fileName, string bodyHtml, List<KeyValuePair<string, string>> tokens,
            string templateName = "", string senderKeyName = "")
        {
            if (tokens != null)
            {
                foreach (var item in tokens)
                {
                    bodyHtml = bodyHtml.Replace(item.Key, item.Value);
                }
            }
            var toSend = _mimeMessageFactory.CreateFromMessageWithAttachment(fromAddress, fromName, toAddress, ccAddressList, subject, fileContent, fileName, bodyHtml, templateName);
            await _mimeKitService.SendEmailAsync(toSend);
            return true;
        }
    }
}