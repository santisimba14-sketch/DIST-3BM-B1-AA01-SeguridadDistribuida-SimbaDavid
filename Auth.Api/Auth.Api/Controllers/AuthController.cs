using System.Net.Http.Json;
using Auth.Api.DTOs;
using Auth.Api.Services;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IJwtService _jwtService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IJwtService jwtService,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _jwtService = jwtService;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("registro")]
        [AllowAnonymous]
        public async Task<IActionResult> Registrar([FromBody] RegistroDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = new IdentityUser
            {
                UserName = dto.Email,
                Email = dto.Email
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                return BadRequest(new
                {
                    mensaje = "Error al crear el usuario en el servicio de autenticación.",
                    errores = createResult.Errors.Select(e => e.Description)
                });
            }

            await _userManager.AddToRoleAsync(user, "Cliente");

            var usuariosClient = _httpClientFactory.CreateClient("UsuariosApi");
            var internalKey = _configuration["InternalSecurity:ApiKey"] ?? string.Empty;

            var perfilRequest = new
            {
                usuarioId = user.Id,
                email = dto.Email,
                nombres = dto.Nombres,
                apellidos = dto.Apellidos,
                telefono = dto.Telefono,
                direccion = dto.Direccion
            };

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/usuarios");
            httpRequest.Headers.Add("X-Internal-Key", internalKey);
            httpRequest.Content = JsonContent.Create(perfilRequest);

            try
            {
                var usuariosResponse = await usuariosClient.SendAsync(httpRequest);

                if (!usuariosResponse.IsSuccessStatusCode)
                {
                    var errorBody = await usuariosResponse.Content.ReadAsStringAsync();
                    _logger.LogWarning("Usuarios.Api respondió {StatusCode}. Revertiendo usuario {UserId}", usuariosResponse.StatusCode, user.Id);

                    await _userManager.DeleteAsync(user);

                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        mensaje = "Registro cancelado y revertido: El servicio Usuarios.Api no pudo registrar el perfil.",
                        detalle = errorBody
                    });
                }
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout al conectar con Usuarios.Api. Revertiendo usuario {UserId}", user.Id);

                await _userManager.DeleteAsync(user);

                return StatusCode(StatusCodes.Status408RequestTimeout, new
                {
                    mensaje = "Registro cancelado y revertido: El servicio Usuarios.Api agotó el tiempo de espera (Timeout).",
                    error = "Timeout en Usuarios.Api"
                });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Servicio Usuarios.Api caído o inaccesible. Revertiendo usuario {UserId}", user.Id);

                await _userManager.DeleteAsync(user);

                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    mensaje = "Registro cancelado y revertido: El servicio Usuarios.Api no se encuentra disponible.",
                    error = "Fallo de conexión con Usuarios.Api"
                });
            }

            string advertenciaNotificacion = string.Empty;
            try
            {
                var notificacionesClient = _httpClientFactory.CreateClient("NotificacionesApi");
                var notifRequest = new
                {
                    destinatario = dto.Email,
                    asunto = "¡Bienvenido a nuestro Sistema de Autenticación!",
                    tipo = "Bienvenida",
                    contenido = $"<h3>¡Hola {dto.Nombres} {dto.Apellidos}!</h3><p>Tu cuenta ha sido creada exitosamente en nuestro sistema.</p>"
                };

                using var httpNotifRequest = new HttpRequestMessage(HttpMethod.Post, "api/notificaciones/enviar");
                httpNotifRequest.Headers.Add("X-Api-Key", internalKey);
                httpNotifRequest.Content = JsonContent.Create(notifRequest);

                var notifResponse = await notificacionesClient.SendAsync(httpNotifRequest);
                if (!notifResponse.IsSuccessStatusCode)
                {
                    advertenciaNotificacion = "El usuario fue registrado con éxito, pero no se pudo enviar el correo de bienvenida.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo enviar notificación de bienvenida para {Email}", dto.Email);
                advertenciaNotificacion = "El usuario fue registrado con éxito, pero el servicio de notificaciones no respondió.";
            }

            return Ok(new
            {
                mensaje = "Usuario y perfil registrados exitosamente.",
                usuarioId = user.Id,
                email = user.Email,
                rol = "Cliente",
                advertencia = string.IsNullOrEmpty(advertenciaNotificacion) ? null : advertenciaNotificacion
            });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                return Unauthorized(new { mensaje = "Credenciales incorrectas." });
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                return StatusCode(StatusCodes.Status423Locked, new
                {
                    mensaje = "La cuenta ha sido bloqueada temporalmente por 5 minutos debido a múltiples intentos fallidos."
                });
            }

            if (!result.Succeeded)
            {
                return Unauthorized(new { mensaje = "Credenciales incorrectas." });
            }

            var roles = await _userManager.GetRolesAsync(user);
            var rolPrincipal = roles.FirstOrDefault() ?? "Cliente";

            var tokenString = _jwtService.GenerarToken(user, rolPrincipal, out DateTime expiracion);

            return Ok(new AuthRespuestaDto
            {
                Token = tokenString,
                Expiracion = expiracion,
                UsuarioId = user.Id,
                Email = user.Email ?? string.Empty,
                Rol = rolPrincipal
            });
        }

        [HttpPost("google")]
        [AllowAnonymous]
        public async Task<IActionResult> LoginGoogle([FromBody] GoogleLoginDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var googleClientId = _configuration["Google:ClientId"]
                ?? throw new InvalidOperationException("Falta configurar Google:ClientId");

            GoogleJsonWebSignature.Payload payload;
            try
            {
                var settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { googleClientId }
                };
                payload = await GoogleJsonWebSignature.ValidateAsync(dto.IdToken, settings);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Validación de Google ID Token fallida.");
                return Unauthorized(new { mensaje = "Token de Google inválido, expirado o manipulado." });
            }

            if (payload == null || string.IsNullOrEmpty(payload.Email))
            {
                return Unauthorized(new { mensaje = "Token de Google no contiene información de correo válida." });
            }

            var user = await _userManager.FindByEmailAsync(payload.Email);

            if (user == null)
            {
                user = new IdentityUser
                {
                    UserName = payload.Email,
                    Email = payload.Email,
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    return BadRequest(new
                    {
                        mensaje = "Error al registrar el usuario proveniente de Google.",
                        errores = createResult.Errors.Select(e => e.Description)
                    });
                }

                await _userManager.AddToRoleAsync(user, "Cliente");

                var usuariosClient = _httpClientFactory.CreateClient("UsuariosApi");
                var internalKey = _configuration["InternalSecurity:ApiKey"] ?? string.Empty;

                var perfilRequest = new
                {
                    usuarioId = user.Id,
                    email = payload.Email,
                    nombres = string.IsNullOrWhiteSpace(payload.GivenName) ? (payload.Name ?? "Usuario") : payload.GivenName,
                    apellidos = string.IsNullOrWhiteSpace(payload.FamilyName) ? "" : payload.FamilyName,
                    telefono = "",
                    direccion = ""
                };

                using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/usuarios");
                httpRequest.Headers.Add("X-Internal-Key", internalKey);
                httpRequest.Content = JsonContent.Create(perfilRequest);

                try
                {
                    var usuariosResponse = await usuariosClient.SendAsync(httpRequest);
                    if (!usuariosResponse.IsSuccessStatusCode)
                    {
                        var errorBody = await usuariosResponse.Content.ReadAsStringAsync();
                        await _userManager.DeleteAsync(user);
                        return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                        {
                            mensaje = "Registro por Google cancelado y revertido: El servicio Usuarios.Api no pudo registrar el perfil.",
                            detalle = errorBody
                        });
                    }
                }
                catch (TaskCanceledException)
                {
                    await _userManager.DeleteAsync(user);
                    return StatusCode(StatusCodes.Status408RequestTimeout, new
                    {
                        mensaje = "Registro cancelado y revertido: Timeout al comunicarse con Usuarios.Api."
                    });
                }
                catch (HttpRequestException)
                {
                    await _userManager.DeleteAsync(user);
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        mensaje = "Registro cancelado y revertido: Usuarios.Api inaccesible."
                    });
                }

                await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
            }
            else
            {
                var logins = await _userManager.GetLoginsAsync(user);
                if (!logins.Any(l => l.LoginProvider == "Google"))
                {
                    await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
                }
            }

            var roles = await _userManager.GetRolesAsync(user);
            var rolPrincipal = roles.FirstOrDefault() ?? "Cliente";

            var tokenString = _jwtService.GenerarToken(user, rolPrincipal, out DateTime expiracion);

            return Ok(new AuthRespuestaDto
            {
                Token = tokenString,
                Expiracion = expiracion,
                UsuarioId = user.Id,
                Email = user.Email ?? string.Empty,
                Rol = rolPrincipal
            });
        }

        [HttpPost("olvide-contrasena")]
        [AllowAnonymous]
        public async Task<IActionResult> OlvideContrasena([FromBody] OlvideContrasenaDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                return Ok(new
                {
                    mensaje = "Si el correo electrónico se encuentra registrado, recibirá un correo con las instrucciones para restablecer su contraseña."
                });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            try
            {
                var notificacionesClient = _httpClientFactory.CreateClient("NotificacionesApi");
                var internalKey = _configuration["InternalSecurity:ApiKey"] ?? string.Empty;

                var notifRequest = new
                {
                    destinatario = user.Email,
                    asunto = "Recuperación de Contraseña - Sistema Autenticación",
                    tipo = "RecuperacionContrasena",
                    contenido = $"<p>Has solicitado restablecer tu contraseña.</p><p>Tu token de restablecimiento es:</p><pre style='background:#f4f4f4;padding:10px;'>{token}</pre><p>Este token es de un solo uso.</p>"
                };

                using var httpNotifRequest = new HttpRequestMessage(HttpMethod.Post, "api/notificaciones/enviar");
                httpNotifRequest.Headers.Add("X-Api-Key", internalKey);
                httpNotifRequest.Content = JsonContent.Create(notifRequest);

                var notifResponse = await notificacionesClient.SendAsync(httpNotifRequest);
                if (!notifResponse.IsSuccessStatusCode)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        mensaje = "No se pudo enviar el correo de recuperación en este momento. Intente más tarde."
                    });
                }
            }
            catch (TaskCanceledException)
            {
                return StatusCode(StatusCodes.Status408RequestTimeout, new
                {
                    mensaje = "Tiempo de espera agotado al conectar con el servicio de notificaciones."
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    mensaje = "El servicio de notificaciones no se encuentra disponible en este momento."
                });
            }

            return Ok(new
            {
                mensaje = "Si el correo electrónico se encuentra registrado, recibirá un correo con las instrucciones para restablecer su contraseña."
            });
        }

        [HttpPost("restablecer-contrasena")]
        [AllowAnonymous]
        public async Task<IActionResult> RestablecerContrasena([FromBody] RestablecerContrasenaDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                return BadRequest(new { mensaje = "No se pudo restablecer la contraseña. Verifique los datos ingresados." });
            }

            var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NuevaPassword);
            if (!result.Succeeded)
            {
                return BadRequest(new
                {
                    mensaje = "Token inválido, expirado o reutilizado, o la nueva contraseña no cumple los requisitos de seguridad.",
                    errores = result.Errors.Select(e => e.Description)
                });
            }

            return Ok(new { mensaje = "Contraseña restablecida exitosamente. Ya puede iniciar sesión con su nueva contraseña." });
        }

        [HttpPut("asignar-rol")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> AsignarRol([FromBody] AsignarRolDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (dto.NuevoRol != "Cliente" && dto.NuevoRol != "Administrador")
            {
                return BadRequest(new { mensaje = "El rol especificado no es válido. Los roles admitidos son 'Cliente' o 'Administrador'." });
            }

            var user = await _userManager.FindByIdAsync(dto.UsuarioIdOEmail)
                       ?? await _userManager.FindByEmailAsync(dto.UsuarioIdOEmail);

            if (user == null)
            {
                return NotFound(new { mensaje = $"No se encontró ningún usuario con el identificador o email '{dto.UsuarioIdOEmail}'." });
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, dto.NuevoRol);

            return Ok(new
            {
                mensaje = $"Rol '{dto.NuevoRol}' asignado exitosamente al usuario '{user.Email}'.",
                usuarioId = user.Id,
                email = user.Email,
                nuevoRol = dto.NuevoRol
            });
        }

        [HttpGet("usuarios-roles")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> GetUsuariosRoles()
        {
            var users = await _userManager.Users.ToListAsync();
            var resultado = new List<UsuarioRolDetalleDto>();

            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                var isLockedOut = await _userManager.IsLockedOutAsync(user);

                resultado.Add(new UsuarioRolDetalleDto
                {
                    UsuarioId = user.Id,
                    Email = user.Email ?? string.Empty,
                    Roles = roles,
                    EstaBloqueado = isLockedOut,
                    FinBloqueoUtc = user.LockoutEnd,
                    IntentosFallidos = user.AccessFailedCount
                });
            }

            return Ok(resultado);
        }
    }
}
