
using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs
{
    public class RegistroDto
    {
        [Required]
        [MaxLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Correo { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(Password))]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
}
