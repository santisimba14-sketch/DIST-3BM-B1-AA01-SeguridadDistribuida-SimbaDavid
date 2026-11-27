using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs
{
    public class EnviarNotificacionDto
    {
        [Required(ErrorMessage = "El destinatario es obligatorio.")]
        [EmailAddress(ErrorMessage = "Formato de correo electrónico inválido.")]
        [StringLength(150)]
        public string Destinatario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El asunto es obligatorio.")]
        [StringLength(200)]
        public string Asunto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de notificación es obligatorio.")]
        [StringLength(50)]
        public string Tipo { get; set; } = string.Empty; 

        [Required(ErrorMessage = "El contenido es obligatorio.")]
        public string Contenido { get; set; } = string.Empty;
    }
}
