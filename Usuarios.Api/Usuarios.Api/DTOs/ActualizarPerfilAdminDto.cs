using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs
{
    public class ActualizarPerfilAdminDto
    {
        [Required(ErrorMessage = "Los nombres son obligatorios.")]
        [StringLength(100)]
        public string Nombres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [StringLength(100)]
        public string Apellidos { get; set; } = string.Empty;

        [StringLength(20)]
        public string Telefono { get; set; } = string.Empty;

        [StringLength(250)]
        public string Direccion { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;
    }
}
