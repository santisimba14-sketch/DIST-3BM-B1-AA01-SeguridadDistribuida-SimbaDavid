using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs
{
    public class CrearPerfilDto
    {
        [Required(ErrorMessage = "El UsuarioId es obligatorio.")]
        [StringLength(450)]
        public string UsuarioId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [StringLength(150)]
        [EmailAddress(ErrorMessage = "Formato de correo electrónico inválido.")]
        public string Email { get; set; } = string.Empty;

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
    }
}
