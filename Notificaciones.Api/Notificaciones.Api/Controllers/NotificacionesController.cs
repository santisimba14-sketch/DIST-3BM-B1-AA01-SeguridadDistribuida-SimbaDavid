using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MimeKit;
using Notificaciones.Api.Data;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Models;

namespace Notificaciones.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificacionesController : ControllerBase
    {
        private readonly NotificacionesDBContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificacionesController> _logger;

        public NotificacionesController(
            NotificacionesDBContext context,
            IConfiguration configuration,
            ILogger<NotificacionesController> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
        }

        [HttpPost("enviar")]
        public async Task<IActionResult> EnviarNotificacion([FromBody] EnviarNotificacionDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var apiKeyConfig = _configuration["InternalSecurity:ApiKey"] ?? string.Empty;
            var headerKey = Request.Headers["X-Api-Key"].FirstOrDefault();

            if (string.IsNullOrEmpty(headerKey) || headerKey != apiKeyConfig)
            {
                return Unauthorized(new { mensaje = "Acceso no autorizado. Se requiere cabecera 'X-Api-Key' válida." });
            }

            var log = new NotificacionLog
            {
                Destinatario = dto.Destinatario,
                Asunto = dto.Asunto,
                Tipo = dto.Tipo,
                Contenido = dto.Contenido,
                EstadoEnvio = "Pendiente",
                FechaEnvio = DateTime.Now
            };

            var smtpHost = _configuration["Smtp:Host"] ?? "smtp.gmail.com";
            var smtpPortStr = _configuration["Smtp:Port"] ?? "587";
            int.TryParse(smtpPortStr, out int smtpPort);
            if (smtpPort == 0) smtpPort = 587;

            var smtpEmail = _configuration["Smtp:Email"] ?? string.Empty;
            var smtpPassword = _configuration["Smtp:Password"] ?? string.Empty;

            try
            {
                if (string.IsNullOrWhiteSpace(smtpEmail) || string.IsNullOrWhiteSpace(smtpPassword))
                {
                    throw new InvalidOperationException("Las credenciales SMTP (Smtp:Email o Smtp:Password) no han sido configuradas.");
                }

                var emailMessage = new MimeMessage();
                emailMessage.From.Add(new MailboxAddress("Sistema Autenticación Distribuido", smtpEmail));
                emailMessage.To.Add(new MailboxAddress(dto.Destinatario, dto.Destinatario));
                emailMessage.Subject = dto.Asunto;

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = dto.Contenido
                };
                emailMessage.Body = bodyBuilder.ToMessageBody();

                using (var client = new SmtpClient())
                {
                    await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.StartTls);
                    await client.AuthenticateAsync(smtpEmail, smtpPassword);
                    await client.SendAsync(emailMessage);
                    await client.DisconnectAsync(true);
                }

                log.EstadoEnvio = "Enviado";
                log.DetalleError = null;

                _context.NotificacionesLog.Add(log);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    mensaje = "Notificación enviada exitosamente.",
                    idNotificacion = log.IdNotificacion,
                    destinatario = log.Destinatario,
                    estado = log.EstadoEnvio
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al enviar correo SMTP a {Destinatario}", dto.Destinatario);

                log.EstadoEnvio = "Fallido";
                var mensajeSanitizado = ex.Message.Length > 490 ? ex.Message.Substring(0, 490) : ex.Message;
                log.DetalleError = mensajeSanitizado;

                _context.NotificacionesLog.Add(log);
                await _context.SaveChangesAsync();

                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    mensaje = "No fue posible realizar el envío del correo electrónico en este momento.",
                    detalle = "Servicio SMTP temporalmente no disponible o credenciales no configuradas.",
                    estado = "Fallido"
                });
            }
        }

        [HttpGet("historial")]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> GetHistorial()
        {
            var historial = await _context.NotificacionesLog
                .AsNoTracking()
                .OrderByDescending(n => n.FechaEnvio)
                .ToListAsync();

            return Ok(historial);
        }
    }
}
