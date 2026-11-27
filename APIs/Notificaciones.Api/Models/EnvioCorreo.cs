
using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.Models
{
    public class EnvioCorreo
    {
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(254)]
        public string Destinatario { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Asunto { get; set; } = string.Empty;

        [MaxLength(50)]
        public string Tipo { get; set; } = "General";

        [MaxLength(30)]
        public string Estado { get; set; } = "Pendiente";

        public DateTime FechaSolicitud { get; set; } = DateTime.UtcNow;

        public DateTime? FechaEnvio { get; set; }

        [MaxLength(1000)]
        public string? DetalleError { get; set; }
    }
}
