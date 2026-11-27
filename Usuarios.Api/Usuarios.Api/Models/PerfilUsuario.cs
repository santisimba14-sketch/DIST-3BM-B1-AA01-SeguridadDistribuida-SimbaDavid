using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Usuarios.Api.Models
{
    [Table("PerfilesUsuario")]
    public class PerfilUsuario
    {
        [Key]
        [Column("IdPerfil")]
        public int IdPerfil { get; set; }

        [Required(ErrorMessage = "El UsuarioId es obligatorio.")]
        [StringLength(450, ErrorMessage = "El UsuarioId no puede superar los 450 caracteres.")]
        [Column("UsuarioId")]
        public string UsuarioId { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [StringLength(150, ErrorMessage = "El correo electrónico no puede superar los 150 caracteres.")]
        [EmailAddress(ErrorMessage = "El formato del correo electrónico es inválido.")]
        [Column("Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los nombres son obligatorios.")]
        [StringLength(100, ErrorMessage = "Los nombres no pueden superar los 100 caracteres.")]
        [Column("Nombres")]
        public string Nombres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Los apellidos son obligatorios.")]
        [StringLength(100, ErrorMessage = "Los apellidos no pueden superar los 100 caracteres.")]
        [Column("Apellidos")]
        public string Apellidos { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "El teléfono no puede superar los 20 caracteres.")]
        [Column("Telefono")]
        public string Telefono { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
        [Column("Direccion")]
        public string Direccion { get; set; } = string.Empty;

        [Column("Activo")]
        public bool Activo { get; set; } = true;

        [Column("FechaRegistro")]
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
    }
}
