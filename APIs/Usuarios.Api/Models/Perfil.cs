
using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.Models
{
    public class Perfil
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(450)]
        public string UsuarioId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Apellido { get; set; }

        [MaxLength(20)]
        public string? Telefono { get; set; }

        [MaxLength(250)]
        public string? Direccion { get; set; }

        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        public DateTime? FechaActualizacion { get; set; }
    }
}
