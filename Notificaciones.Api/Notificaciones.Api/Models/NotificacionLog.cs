using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Notificaciones.Api.Models
{
    [Table("NotificacionesLog")]
    public class NotificacionLog
    {
        [Key]
        [Column("IdNotificacion")]
        public int IdNotificacion { get; set; }

        [Required(ErrorMessage = "El destinatario es obligatorio.")]
        [StringLength(150, ErrorMessage = "El destinatario no puede superar los 150 caracteres.")]
        [EmailAddress(ErrorMessage = "Formato de correo electrónico inválido.")]
        [Column("Destinatario")]
        public string Destinatario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El asunto es obligatorio.")]
        [StringLength(200, ErrorMessage = "El asunto no puede superar los 200 caracteres.")]
        [Column("Asunto")]
        public string Asunto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de notificación es obligatorio.")]
        [StringLength(50, ErrorMessage = "El tipo no puede superar los 50 caracteres.")]
        [Column("Tipo")]
        public string Tipo { get; set; } = string.Empty; 

        [Required(ErrorMessage = "El contenido es obligatorio.")]
        [Column("Contenido")]
        public string Contenido { get; set; } = string.Empty;

        [Required(ErrorMessage = "El estado de envío es obligatorio.")]
        [StringLength(30, ErrorMessage = "El estado de envío no puede superar los 30 caracteres.")]
        [Column("EstadoEnvio")]
        public string EstadoEnvio { get; set; } = string.Empty; // "Enviado", "Fallido"

        [StringLength(500, ErrorMessage = "El detalle de error no puede superar los 500 caracteres.")]
        [Column("DetalleError")]
        public string? DetalleError { get; set; }

        [Column("FechaEnvio")]
        public DateTime FechaEnvio { get; set; } = DateTime.Now;
    }
}
