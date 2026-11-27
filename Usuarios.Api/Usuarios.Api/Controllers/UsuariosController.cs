using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data;
using Usuarios.Api.DTOs;
using Usuarios.Api.Models;

namespace Usuarios.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly UsuariosDBContext _context;
        private readonly IConfiguration _configuration;

        public UsuariosController(UsuariosDBContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost]
        public async Task<IActionResult> CrearPerfil([FromBody] CrearPerfilDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var internalKeyConfig = _configuration["InternalSecurity:ApiKey"] ?? string.Empty;
            var headerKey = Request.Headers["X-Internal-Key"].FirstOrDefault();

            bool esLlamadaInternaValida = !string.IsNullOrEmpty(headerKey) && headerKey == internalKeyConfig;
            bool esAdmin = User.IsInRole("Administrador");

            if (!esLlamadaInternaValida && !esAdmin)
            {
                return Unauthorized(new { mensaje = "Acceso no autorizado. Se requiere cabecera interna válida o rol Administrador." });
            }

            var existe = await _context.PerfilesUsuario
                .AnyAsync(p => p.UsuarioId == dto.UsuarioId);

            if (existe)
            {
                return Conflict(new { mensaje = $"Ya existe un perfil asociado al UsuarioId '{dto.UsuarioId}'." });
            }

            var perfil = new PerfilUsuario
            {
                UsuarioId = dto.UsuarioId,
                Email = dto.Email,
                Nombres = dto.Nombres,
                Apellidos = dto.Apellidos,
                Telefono = dto.Telefono,
                Direccion = dto.Direccion,
                Activo = true,
                FechaRegistro = DateTime.Now
            };

            _context.PerfilesUsuario.Add(perfil);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUsuarioPorId), new { id = perfil.IdPerfil }, perfil);
        }

        [HttpGet("mi-perfil")]
        [Authorize]
        public async Task<IActionResult> GetMiPerfil()
        {
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(usuarioId))
            {
                return Unauthorized(new { mensaje = "Token no contiene identificador de usuario válido." });
            }

            var perfil = await _context.PerfilesUsuario
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
            {
                return NotFound(new { mensaje = "Perfil de usuario no encontrado." });
            }

            return Ok(perfil);
        }

        [HttpPut("mi-perfil")]
        [Authorize]
        public async Task<IActionResult> ActualizarMiPerfil([FromBody] ActualizarPerfilDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? User.FindFirstValue("sub");

            if (string.IsNullOrEmpty(usuarioId))
            {
                return Unauthorized(new { mensaje = "Token no contiene identificador de usuario válido." });
            }

            var perfil = await _context.PerfilesUsuario
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
            {
                return NotFound(new { mensaje = "Perfil de usuario no encontrado." });
            }

            perfil.Nombres = dto.Nombres;
            perfil.Apellidos = dto.Apellidos;
            perfil.Telefono = dto.Telefono;
            perfil.Direccion = dto.Direccion;

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Perfil actualizado exitosamente.", perfil });
        }

        [HttpGet]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> GetUsuarios()
        {
            var perfiles = await _context.PerfilesUsuario
                .AsNoTracking()
                .ToListAsync();

            return Ok(perfiles);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> GetUsuarioPorId(int id)
        {
            var perfil = await _context.PerfilesUsuario
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdPerfil == id);

            if (perfil == null)
            {
                return NotFound(new { mensaje = $"No se encontró el perfil con Id {id}." });
            }

            return Ok(perfil);
        }

        [HttpGet("por-usuario/{usuarioId}")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> GetUsuarioPorUsuarioId(string usuarioId)
        {
            var perfil = await _context.PerfilesUsuario
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

            if (perfil == null)
            {
                return NotFound(new { mensaje = $"No se encontró el perfil para el UsuarioId '{usuarioId}'." });
            }

            return Ok(perfil);
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> ActualizarPerfil(int id, [FromBody] ActualizarPerfilAdminDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var perfil = await _context.PerfilesUsuario
                .FirstOrDefaultAsync(p => p.IdPerfil == id);

            if (perfil == null)
            {
                return NotFound(new { mensaje = $"No se encontró el perfil con Id {id}." });
            }

            perfil.Nombres = dto.Nombres;
            perfil.Apellidos = dto.Apellidos;
            perfil.Telefono = dto.Telefono;
            perfil.Direccion = dto.Direccion;
            perfil.Activo = dto.Activo;

            await _context.SaveChangesAsync();

            return Ok(new { mensaje = "Perfil actualizado por el administrador exitosamente.", perfil });
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> EliminarPerfil(int id)
        {
            var perfil = await _context.PerfilesUsuario
                .FirstOrDefaultAsync(p => p.IdPerfil == id);

            if (perfil == null)
            {
                return NotFound(new { mensaje = $"No se encontró el perfil con Id {id}." });
            }

            _context.PerfilesUsuario.Remove(perfil);
            await _context.SaveChangesAsync();

            return Ok(new { mensaje = $"Perfil con Id {id} eliminado exitosamente." });
        }
    }
}
