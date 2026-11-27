
namespace Auth.Api.DTOs
{
    public class AuthRespuestaDto
    {
        public string Token { get; set; } = string.Empty;

        public DateTime Expira { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Correo { get; set; } = string.Empty;

        public List<string> Roles { get; set; } = new();
    }
}
