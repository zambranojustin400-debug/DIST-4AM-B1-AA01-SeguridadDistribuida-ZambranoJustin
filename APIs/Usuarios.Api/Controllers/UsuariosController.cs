
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Usuarios.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly UsuariosDbContext _context;
        private readonly IConfiguration _configuration;

        public UsuariosController(
            UsuariosDbContext context,
            IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private bool ServicioAutorizado()
        {
            string? claveCorrecta =
                _configuration["InternalApi:Key"];

            string? claveRecibida =
                Request.Headers["X-Service-Key"].FirstOrDefault();

            if (string.IsNullOrEmpty(claveCorrecta) ||
                string.IsNullOrEmpty(claveRecibida))
                return false;

            byte[] correcta = Encoding.UTF8.GetBytes(claveCorrecta);
            byte[] recibida = Encoding.UTF8.GetBytes(claveRecibida);

            return correcta.Length == recibida.Length &&
                CryptographicOperations.FixedTimeEquals(
                    correcta, recibida);
        }

        // Crear perfil mediante Auth.Api
        [HttpPost("crear-interno")]
        public async Task<IActionResult> CrearPerfil(CrearPerfilDto dto)
        {
            if (!ServicioAutorizado())
                return Unauthorized(new { mensaje = "Servicio no autorizado." });

            bool existe = await _context.Perfiles
                .AnyAsync(p => p.UsuarioId == dto.UsuarioId);

            if (existe)
                return Conflict(new { mensaje = "El perfil ya existe." });

            var perfil = new Perfil
            {
                UsuarioId = dto.UsuarioId,
                Nombre = dto.Nombre.Trim(),
                FechaCreacion = DateTime.UtcNow
            };

            _context.Perfiles.Add(perfil);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Perfil creado correctamente.",
                perfil.Id,
                perfil.UsuarioId
            });
        }

        // Consultar perfil propio
        [Authorize]
        [HttpGet("mi-perfil")]
        public async Task<IActionResult> MiPerfil()
        {
            string? usuarioId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return Unauthorized();

            var perfil = await _context.Perfiles
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
                return NotFound(new { mensaje = "Perfil no encontrado." });

            return Ok(perfil);
        }

        // Actualizar perfil propio
        [Authorize]
        [HttpPut("mi-perfil")]
        public async Task<IActionResult> ActualizarPerfil(
            ActualizarPerfilDto dto)
        {
            string? usuarioId =
                User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(usuarioId))
                return Unauthorized();

            var perfil = await _context.Perfiles
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
                return NotFound(new { mensaje = "Perfil no encontrado." });

            perfil.Nombre = dto.Nombre.Trim();
            perfil.Apellido = dto.Apellido;
            perfil.Telefono = dto.Telefono;
            perfil.Direccion = dto.Direccion;
            perfil.FechaActualizacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "Perfil actualizado correctamente.",
                perfil
            });
        }

        // Listar perfiles: solo administrador
        [Authorize(Roles = "Administrador")]
        [HttpGet("listar")]
        public async Task<IActionResult> Listar()
        {
            var perfiles = await _context.Perfiles
                .AsNoTracking()
                .ToListAsync();

            return Ok(perfiles);
        }
    }
}
