
using Auth.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Administrador")]
    public class AdminController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // LISTAR USUARIOS
        [HttpGet("usuarios")]
        public async Task<IActionResult> ListarUsuarios()
        {
            var usuarios = _userManager.Users.ToList();
            var resultado = new List<object>();

            foreach (var usuario in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(usuario);

                resultado.Add(new
                {
                    usuario.Id,
                    usuario.Nombre,
                    usuario.Email,
                    usuario.Activo,
                    Roles = roles
                });
            }

            return Ok(resultado);
        }

        // CAMBIAR ROL
        [HttpPut("usuarios/{id}/rol")]
        public async Task<IActionResult> CambiarRol(
            string id,
            CambiarRolRequest request)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
                return NotFound(new { mensaje = "Usuario no encontrado." });

            string nuevoRol = request.Rol.Trim();

            if (nuevoRol != "Cliente" &&
                nuevoRol != "Administrador")
            {
                return BadRequest(new
                {
                    mensaje = "Solo se permite Cliente o Administrador."
                });
            }

            if (!await _roleManager.RoleExistsAsync(nuevoRol))
            {
                return BadRequest(new
                {
                    mensaje = "El rol solicitado no existe."
                });
            }

            var rolesActuales =
                await _userManager.GetRolesAsync(usuario);

            // Proteger al último administrador activo
            if (usuario.Activo &&
                rolesActuales.Contains("Administrador") &&
                nuevoRol != "Administrador")
            {
                var administradores =
                    await _userManager.GetUsersInRoleAsync("Administrador");

                if (administradores.Count(u => u.Activo) <= 1)
                {
                    return Conflict(new
                    {
                        mensaje = "No se puede quitar el rol al último administrador activo."
                    });
                }
            }

            var quitarRoles = await _userManager.RemoveFromRolesAsync(
                usuario, rolesActuales);

            if (!quitarRoles.Succeeded)
            {
                return BadRequest(new
                {
                    errores = quitarRoles.Errors.Select(e => e.Description)
                });
            }

            var agregarRol = await _userManager.AddToRoleAsync(
                usuario, nuevoRol);

            if (!agregarRol.Succeeded)
            {
                // Restaurar roles anteriores si falla la asignación
                if (rolesActuales.Any())
                    await _userManager.AddToRolesAsync(usuario, rolesActuales);

                return StatusCode(500, new
                {
                    mensaje = "No se pudo cambiar el rol."
                });
            }

            return Ok(new
            {
                mensaje = "Rol actualizado correctamente.",
                usuario.Email,
                Rol = nuevoRol
            });
        }

        // ACTIVAR O DESACTIVAR CUENTA
        [HttpPut("usuarios/{id}/estado")]
        public async Task<IActionResult> CambiarEstado(
            string id,
            CambiarEstadoRequest request)
        {
            var usuario = await _userManager.FindByIdAsync(id);

            if (usuario == null)
                return NotFound(new { mensaje = "Usuario no encontrado." });

            bool esAdministrador =
                await _userManager.IsInRoleAsync(usuario, "Administrador");

            if (usuario.Activo &&
                !request.Activo &&
                esAdministrador)
            {
                var administradores =
                    await _userManager.GetUsersInRoleAsync("Administrador");

                if (administradores.Count(u => u.Activo) <= 1)
                {
                    return Conflict(new
                    {
                        mensaje = "No se puede desactivar al último administrador activo."
                    });
                }
            }

            usuario.Activo = request.Activo;

            var resultado = await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                return BadRequest(new
                {
                    errores = resultado.Errors.Select(e => e.Description)
                });
            }

            return Ok(new
            {
                mensaje = request.Activo
                    ? "Cuenta activada correctamente."
                    : "Cuenta desactivada correctamente.",
                usuario.Email,
                usuario.Activo
            });
        }
    }

    public class CambiarRolRequest
    {
        public string Rol { get; set; } = string.Empty;
    }

    public class CambiarEstadoRequest
    {
        public bool Activo { get; set; }
    }
}
