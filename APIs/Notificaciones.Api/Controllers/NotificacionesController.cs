
using Microsoft.AspNetCore.Mvc;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Services;
using System.Security.Cryptography;
using System.Text;

namespace Notificaciones.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificacionesController : ControllerBase
    {
        private readonly CorreoService _correoService;
        private readonly IConfiguration _configuration;

        public NotificacionesController(
            CorreoService correoService,
            IConfiguration configuration)
        {
            _correoService = correoService;
            _configuration = configuration;
        }

        [HttpPost("enviar")]
        public async Task<IActionResult> Enviar(EnviarCorreoDto dto)
        {
            string? claveCorrecta =
                _configuration["InternalApi:Key"];

            string? claveRecibida =
                Request.Headers["X-Service-Key"].FirstOrDefault();

            if (string.IsNullOrEmpty(claveCorrecta) ||
                string.IsNullOrEmpty(claveRecibida))
            {
                return Unauthorized();
            }

            byte[] correcta = Encoding.UTF8.GetBytes(claveCorrecta);
            byte[] recibida = Encoding.UTF8.GetBytes(claveRecibida);

            if (correcta.Length != recibida.Length ||
                !CryptographicOperations.FixedTimeEquals(
                    correcta, recibida))
            {
                return Unauthorized();
            }

            bool enviado = await _correoService.EnviarAsync(dto);

            if (!enviado)
            {
                return StatusCode(502, new
                {
                    mensaje = "No se pudo enviar el correo."
                });
            }

            return Ok(new
            {
                mensaje = "Correo enviado correctamente."
            });
        }
    }
}
