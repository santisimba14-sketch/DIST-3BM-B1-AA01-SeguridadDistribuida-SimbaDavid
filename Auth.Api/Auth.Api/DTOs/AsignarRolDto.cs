using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs
{
    public class AsignarRolDto
    {
        [Required(ErrorMessage = "El UsuarioId o Email es obligatorio.")]
        public string UsuarioIdOEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nuevo rol es obligatorio.")]
        public string NuevoRol { get; set; } = string.Empty; 
    }
}
