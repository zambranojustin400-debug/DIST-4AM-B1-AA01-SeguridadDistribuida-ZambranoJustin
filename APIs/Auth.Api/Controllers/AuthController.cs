using Auth.Api.DTOs;
using Auth.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Net.Http.Json;
using System.Text;

namespace Auth.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
        }

        // REGISTRO
        [HttpPost("registro")]
        public async Task<IActionResult> Registrar(RegistroDto dto)
        {
            string correo = dto.Correo.Trim().ToLowerInvariant();

            var existente = await _userManager.FindByEmailAsync(correo);

            if (existente != null)
                return Conflict(new { mensaje = "El correo ya está registrado." });

            var usuario = new ApplicationUser
            {
                Nombre = dto.Nombre.Trim(),
                UserName = correo,
                Email = correo,
                Activo = false,
                FechaRegistro = DateTime.UtcNow
            };

            var resultado = await _userManager.CreateAsync(
                usuario, dto.Password);

            if (!resultado.Succeeded)
            {
                return BadRequest(new
                {
                    errores = resultado.Errors.Select(e => e.Description)
                });
            }

            var rol = await _userManager.AddToRoleAsync(usuario, "Cliente");

            if (!rol.Succeeded)
            {
                await _userManager.DeleteAsync(usuario);
                return StatusCode(500, new
                {
                    mensaje = "No se pudo asignar el rol."
                });
            }

            string? claveInterna = _configuration["InternalApi:Key"];

            if (string.IsNullOrEmpty(claveInterna))
            {
                await _userManager.DeleteAsync(usuario);
                return StatusCode(500, new
                {
                    mensaje = "Falta configurar la seguridad interna."
                });
            }

            // Crear perfil en Usuarios.Api
            try
            {
                var clienteUsuarios =
                    _httpClientFactory.CreateClient("UsuariosApi");

                using var solicitudPerfil = new HttpRequestMessage(
                    HttpMethod.Post,
                    "api/usuarios/crear-interno"
                );

                solicitudPerfil.Headers.Add(
                    "X-Service-Key", claveInterna);

                solicitudPerfil.Content = JsonContent.Create(new
                {
                    UsuarioId = usuario.Id,
                    Nombre = usuario.Nombre
                });

                using var respuestaPerfil =
                    await clienteUsuarios.SendAsync(solicitudPerfil);

                if (!respuestaPerfil.IsSuccessStatusCode)
                {
                    await _userManager.DeleteAsync(usuario);

                    return StatusCode(503, new
                    {
                        mensaje = "No se pudo crear el perfil. Registro cancelado."
                    });
                }
            }
            catch (Exception)
            {
                await _userManager.DeleteAsync(usuario);

                return StatusCode(503, new
                {
                    mensaje = "Usuarios.Api no está disponible. Registro cancelado."
                });
            }

            // Activar cuenta
            usuario.Activo = true;

            var activacion = await _userManager.UpdateAsync(usuario);

            if (!activacion.Succeeded)
            {
                return StatusCode(500, new
                {
                    mensaje = "El perfil fue creado, pero la cuenta quedó pendiente de activación."
                });
            }

            // Correo de bienvenida
            bool correoEnviado = false;

            try
            {
                var clienteNotificaciones =
                    _httpClientFactory.CreateClient("NotificacionesApi");

                using var solicitudCorreo = new HttpRequestMessage(
                    HttpMethod.Post,
                    "api/notificaciones/enviar"
                );

                solicitudCorreo.Headers.Add(
                    "X-Service-Key", claveInterna);

                solicitudCorreo.Content = JsonContent.Create(new
                {
                    Destinatario = correo,
                    Asunto = "Bienvenido a nuestro sistema",
                    Mensaje = $"Hola {usuario.Nombre}, tu cuenta ha sido creada correctamente.",
                    Tipo = "Bienvenida"
                });

                using var respuestaCorreo =
                    await clienteNotificaciones.SendAsync(solicitudCorreo);

                correoEnviado = respuestaCorreo.IsSuccessStatusCode;
            }
            catch (Exception)
            {
                correoEnviado = false;
            }

            return Ok(new
            {
                mensaje = "Usuario y perfil registrados correctamente.",
                correoEnviado,
                usuarioId = usuario.Id
            });
        }

        // RECUPERAR CONTRASEÑA
        [HttpPost("recuperar-password")]
        public async Task<IActionResult> RecuperarPassword(
            RecuperarPasswordDto dto)
        {
            string correo = dto.Correo.Trim().ToLowerInvariant();

            var usuario = await _userManager.FindByEmailAsync(correo);

            string mensajeGeneral =
                "Si el correo está registrado, recibirás instrucciones para recuperar tu contraseña.";

            if (usuario == null || !usuario.Activo)
            {
                return Ok(new { mensaje = mensajeGeneral });
            }

            string? claveInterna = _configuration["InternalApi:Key"];

            if (string.IsNullOrEmpty(claveInterna))
            {
                return StatusCode(500, new
                {
                    mensaje = "Falta configurar la seguridad interna."
                });
            }

            try
            {
                // Generar token de recuperación
                string token =
                    await _userManager.GeneratePasswordResetTokenAsync(usuario);

                // Codificar token para enviarlo de forma segura
                string tokenSeguro =
                    WebEncoders.Base64UrlEncode(
                        Encoding.UTF8.GetBytes(token));

                // Enviar correo mediante Notificaciones.Api
                var clienteNotificaciones =
                    _httpClientFactory.CreateClient("NotificacionesApi");

                using var solicitudCorreo = new HttpRequestMessage(
                    HttpMethod.Post,
                    "api/notificaciones/enviar"
                );

                solicitudCorreo.Headers.Add(
                    "X-Service-Key", claveInterna);

                solicitudCorreo.Content = JsonContent.Create(new
                {
                    Destinatario = correo,
                    Asunto = "Recuperación de contraseña",
                    Mensaje =
                        $"Hola {usuario.Nombre},\n\n" +
                        "Has solicitado recuperar tu contraseña.\n\n" +
                        "Tu código de recuperación es:\n\n" +
                        tokenSeguro +
                        "\n\nUtiliza este código en el sistema para establecer una nueva contraseña.",
                    Tipo = "RecuperacionPassword"
                });

                using var respuestaCorreo =
                    await clienteNotificaciones.SendAsync(solicitudCorreo);

                if (!respuestaCorreo.IsSuccessStatusCode)
                {
                    return StatusCode(503, new
                    {
                        mensaje = "No se pudo enviar el correo de recuperación."
                    });
                }

                return Ok(new { mensaje = mensajeGeneral });
            }
            catch (Exception)
            {
                return StatusCode(503, new
                {
                    mensaje = "No se pudo procesar la recuperación de contraseña."
                });
            }
        }

        // RESTABLECER CONTRASEÑA
        [HttpPost("restablecer-password")]
        public async Task<IActionResult> RestablecerPassword(
            RestablecerPasswordDto dto)
        {
            string correo = dto.Correo.Trim().ToLowerInvariant();

            var usuario = await _userManager.FindByEmailAsync(correo);

            if (usuario == null || !usuario.Activo)
            {
                return BadRequest(new
                {
                    mensaje = "El código no es válido o ha expirado."
                });
            }

            string tokenOriginal;

            try
            {
                tokenOriginal = Encoding.UTF8.GetString(
                    WebEncoders.Base64UrlDecode(dto.Token));
            }
            catch (FormatException)
            {
                return BadRequest(new
                {
                    mensaje = "El código de recuperación no es válido."
                });
            }

            var resultado = await _userManager.ResetPasswordAsync(
                usuario,
                tokenOriginal,
                dto.NuevaPassword
            );

            if (!resultado.Succeeded)
            {
                return BadRequest(new
                {
                    mensaje = "No se pudo restablecer la contraseña.",
                    errores = resultado.Errors.Select(e => e.Description)
                });
            }

            return Ok(new
            {
                mensaje = "Contraseña restablecida correctamente."
            });
        }

        // LOGIN
        [HttpPost("login")]
        public async Task<ActionResult<AuthRespuestaDto>> Login(LoginDto dto)
        {
            string correo = dto.Correo.Trim().ToLowerInvariant();

            var usuario = await _userManager.FindByEmailAsync(correo);

            if (usuario == null || !usuario.Activo)
            {
                return Unauthorized(new
                {
                    mensaje = "Correo o contraseña incorrectos."
                });
            }

            var resultado = await _signInManager.CheckPasswordSignInAsync(
                usuario,
                dto.Password,
                lockoutOnFailure: true
            );

            if (!resultado.Succeeded)
            {
                return Unauthorized(new
                {
                    mensaje = "Correo o contraseña incorrectos."
                });
            }

            var roles = await _userManager.GetRolesAsync(usuario);

            var expiracion = DateTime.UtcNow.AddMinutes(60);

            string token = CrearToken(usuario, roles, expiracion);

            return Ok(new AuthRespuestaDto
            {
                Token = token,
                Expira = expiracion,
                Nombre = usuario.Nombre,
                Correo = usuario.Email!,
                Roles = roles.ToList()
            });
        }

        // INICIAR AUTENTICACIÓN CON GOOGLE
        [HttpGet("google-login")]
        [AllowAnonymous]
        public IActionResult GoogleLogin()
        {
            var propiedades = new AuthenticationProperties
            {
                RedirectUri = Url.Action(
                    nameof(GoogleCallback),
                    "Auth",
                    values: null,
                    protocol: Request.Scheme
                )!
            };

            return Challenge(propiedades, "Google");
        }

        // CALLBACK DE GOOGLE: VINCULA/CREA USUARIO Y EMITE JWT PROPIO
        [HttpGet("google-callback")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleCallback()
        {
            var resultadoExterno =
                await HttpContext.AuthenticateAsync("GoogleExternal");

            if (!resultadoExterno.Succeeded ||
                resultadoExterno.Principal == null)
            {
                await HttpContext.SignOutAsync("GoogleExternal");
                return Unauthorized(new
                {
                    mensaje = "No se pudo validar la autenticación con Google."
                });
            }

            try
            {
                var principal = resultadoExterno.Principal;

                string? googleId =
                    principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? principal.FindFirst("sub")?.Value;

                string? correo =
                    principal.FindFirst(ClaimTypes.Email)?.Value
                    ?? principal.FindFirst("email")?.Value;

                string nombre =
                    principal.FindFirst(ClaimTypes.Name)?.Value
                    ?? principal.FindFirst("name")?.Value
                    ?? "Usuario Google";

                if (string.IsNullOrWhiteSpace(googleId) ||
                    string.IsNullOrWhiteSpace(correo))
                {
                    return Unauthorized(new
                    {
                        mensaje = "Google no proporcionó un identificador o correo válido."
                    });
                }

                correo = correo.Trim().ToLowerInvariant();

                // Primero buscar si esta cuenta Google ya está vinculada.
                var usuario = await _userManager.FindByLoginAsync("Google", googleId);

                if (usuario == null)
                {
                    // Si no está vinculada, buscar una cuenta local con ese correo.
                    usuario = await _userManager.FindByEmailAsync(correo);

                    if (usuario != null && !usuario.Activo)
                    {
                        return Unauthorized(new
                        {
                            mensaje = "La cuenta está desactivada."
                        });
                    }

                    bool usuarioNuevo = usuario == null;

                    if (usuarioNuevo)
                    {
                        usuario = new ApplicationUser
                        {
                            Nombre = nombre.Trim(),
                            UserName = correo,
                            Email = correo,
                            EmailConfirmed = true,
                            Activo = false,
                            FechaRegistro = DateTime.UtcNow
                        };

                        var creacion = await _userManager.CreateAsync(usuario);

                        if (!creacion.Succeeded)
                        {
                            return BadRequest(new
                            {
                                mensaje = "No se pudo crear el usuario de Google.",
                                errores = creacion.Errors.Select(e => e.Description)
                            });
                        }

                        var asignacionRol =
                            await _userManager.AddToRoleAsync(usuario, "Cliente");

                        if (!asignacionRol.Succeeded)
                        {
                            await _userManager.DeleteAsync(usuario);
                            return StatusCode(500, new
                            {
                                mensaje = "No se pudo asignar el rol Cliente."
                            });
                        }
                    }

                    // Vincular el identificador de Google con la cuenta local.
                    var vinculacion = await _userManager.AddLoginAsync(
                        usuario,
                        new UserLoginInfo("Google", googleId, "Google")
                    );

                    if (!vinculacion.Succeeded)
                    {
                        if (usuarioNuevo)
                            await _userManager.DeleteAsync(usuario);

                        return Conflict(new
                        {
                            mensaje = "No se pudo vincular esta cuenta de Google.",
                            errores = vinculacion.Errors.Select(e => e.Description)
                        });
                    }

                    // Para usuarios nuevos, crear también su perfil en Usuarios.Api.
                    if (usuarioNuevo)
                    {
                        string? claveInterna = _configuration["InternalApi:Key"];

                        if (string.IsNullOrWhiteSpace(claveInterna))
                        {
                            await _userManager.DeleteAsync(usuario);
                            return StatusCode(500, new
                            {
                                mensaje = "Falta configurar la seguridad interna."
                            });
                        }

                        bool perfilCreado =
                            await CrearPerfilGoogleAsync(usuario, claveInterna);

                        if (!perfilCreado)
                        {
                            await _userManager.DeleteAsync(usuario);
                            return StatusCode(503, new
                            {
                                mensaje = "No se pudo crear el perfil. Inicio con Google cancelado."
                            });
                        }

                        usuario.Activo = true;
                        var activacion = await _userManager.UpdateAsync(usuario);

                        if (!activacion.Succeeded)
                        {
                            return StatusCode(500, new
                            {
                                mensaje = "El perfil fue creado, pero la cuenta quedó pendiente de activación."
                            });
                        }
                    }
                }

                if (usuario == null || !usuario.Activo)
                {
                    return Unauthorized(new
                    {
                        mensaje = "La cuenta no está disponible."
                    });
                }

                var roles = await _userManager.GetRolesAsync(usuario);

                // Nunca asignar Administrador automáticamente.
                if (roles.Count == 0)
                {
                    var rolCliente =
                        await _userManager.AddToRoleAsync(usuario, "Cliente");

                    if (!rolCliente.Succeeded)
                    {
                        return StatusCode(500, new
                        {
                            mensaje = "No se pudo asignar un rol a la cuenta."
                        });
                    }

                    roles = await _userManager.GetRolesAsync(usuario);
                }

                var expiracion = DateTime.UtcNow.AddMinutes(60);
                string token = CrearToken(usuario, roles, expiracion);

                return Ok(new AuthRespuestaDto
                {
                    Token = token,
                    Expira = expiracion,
                    Nombre = usuario.Nombre,
                    Correo = usuario.Email!,
                    Roles = roles.ToList()
                });
            }
            catch (Exception)
            {
                return StatusCode(503, new
                {
                    mensaje = "No se pudo completar el inicio de sesión con Google."
                });
            }
            finally
            {
                // Eliminar la cookie temporal externa después de procesar Google.
                await HttpContext.SignOutAsync("GoogleExternal");
            }
        }

        // CREAR PERFIL EN USUARIOS.API PARA UNA CUENTA GOOGLE NUEVA
        private async Task<bool> CrearPerfilGoogleAsync(
            ApplicationUser usuario,
            string claveInterna)
        {
            try
            {
                var clienteUsuarios =
                    _httpClientFactory.CreateClient("UsuariosApi");

                using var solicitudPerfil = new HttpRequestMessage(
                    HttpMethod.Post,
                    "api/usuarios/crear-interno"
                );

                solicitudPerfil.Headers.Add("X-Service-Key", claveInterna);
                solicitudPerfil.Content = JsonContent.Create(new
                {
                    UsuarioId = usuario.Id,
                    Nombre = usuario.Nombre
                });

                using var respuestaPerfil =
                    await clienteUsuarios.SendAsync(solicitudPerfil);

                return respuestaPerfil.IsSuccessStatusCode;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // CREAR JWT
        private string CrearToken(
            ApplicationUser usuario,
            IList<string> roles,
            DateTime expiracion)
        {
            var clave = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Falta Jwt:Key");

            var credenciales = new SigningCredentials(
                new SymmetricSecurityKey(
                    Convert.FromBase64String(clave)
                ),
                SecurityAlgorithms.HmacSha256
            );

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, usuario.Id),
                new(ClaimTypes.NameIdentifier, usuario.Id),
                new(ClaimTypes.Name, usuario.Nombre),
                new(ClaimTypes.Email, usuario.Email ?? "")
            };

            foreach (var rol in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiracion,
                signingCredentials: credenciales
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
