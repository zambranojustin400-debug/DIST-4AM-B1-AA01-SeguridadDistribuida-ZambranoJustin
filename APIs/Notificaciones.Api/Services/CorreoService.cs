
using Notificaciones.Api.Data;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Models;
using System.Net;
using System.Net.Mail;

namespace Notificaciones.Api.Services
{
    public class CorreoService
    {
        private readonly IConfiguration _configuration;
        private readonly NotificacionesDbContext _context;

        public CorreoService(
            IConfiguration configuration,
            NotificacionesDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        public async Task<bool> EnviarAsync(EnviarCorreoDto dto)
        {
            var registro = new EnvioCorreo
            {
                Destinatario = dto.Destinatario,
                Asunto = dto.Asunto,
                Tipo = dto.Tipo,
                Estado = "Pendiente",
                FechaSolicitud = DateTime.UtcNow
            };

            try
            {
                string host = _configuration["Smtp:Host"]!;
                int port = int.Parse(_configuration["Smtp:Port"]!);
                string usuario = _configuration["Smtp:User"]!;
                string remitente = _configuration["Smtp:From"]!;
                string password = _configuration["Smtp:Password"]!;

                using var mensaje = new MailMessage();

                mensaje.From = new MailAddress(remitente);
                mensaje.To.Add(dto.Destinatario);
                mensaje.Subject = dto.Asunto;
                mensaje.Body = dto.Mensaje;
                mensaje.IsBodyHtml = false;

                using var smtp = new SmtpClient(host, port);

                smtp.Credentials = new NetworkCredential(
                    usuario, password);

                smtp.EnableSsl = true;
                smtp.Timeout = 20000;

                await smtp.SendMailAsync(mensaje);

                registro.Estado = "Enviado";
                registro.FechaEnvio = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                registro.Estado = "Fallido";
                registro.DetalleError = ex.Message.Length > 1000
                    ? ex.Message.Substring(0, 1000)
                    : ex.Message;
            }

            _context.EnviosCorreo.Add(registro);
            await _context.SaveChangesAsync();

            return registro.Estado == "Enviado";
        }
    }
}
