
using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs
{
    public class CrearPerfilDto
    {
        [Required]
        public string UsuarioId { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;
    }
}
