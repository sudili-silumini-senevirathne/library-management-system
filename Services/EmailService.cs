using MailKit.Net.Smtp;
using MimeKit;

namespace LibraryManagementEF.Services
{
    public class EmailService
    {
        private readonly IConfiguration _configuration;


        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }



        public async Task SendEmailAsync(
            string email,
            string subject,
            string body)
        {

            var settings =
                _configuration.GetSection("EmailSettings");



            var message = new MimeMessage();



            message.From.Add(
                new MailboxAddress(
                    "Library Management System",
                    settings["Email"]));



            message.To.Add(
                new MailboxAddress(
                    "",
                    email));



            message.Subject = subject;



            message.Body =
                new TextPart("html")
                {
                    Text = body
                };





            using (var smtp = new SmtpClient())
            {

                await smtp.ConnectAsync(
                    settings["Host"],
                    465,
                    MailKit.Security.SecureSocketOptions.SslOnConnect);



                await smtp.AuthenticateAsync(
                    settings["Email"],
                    settings["Password"]);



                await smtp.SendAsync(message);



                await smtp.DisconnectAsync(true);

            }

        }
    }
}