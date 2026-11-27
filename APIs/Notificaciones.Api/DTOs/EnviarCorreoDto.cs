
using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs
{
    public class EnviarCorreoDto
    {
        [Required]
        [EmailAddress]
        public string Destinatario { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Asunto { get; set; } = string.Empty;

        [Required]
        public string Mensaje { get; set; } = string.Empty;

        public string Tipo { get; set; } = "General";
    }
}
