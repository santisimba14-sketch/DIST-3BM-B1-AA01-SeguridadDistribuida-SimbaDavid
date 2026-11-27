using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs
{
    public class OlvideContrasenaDto
    {
        [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
        [EmailAddress(ErrorMessage = "Formato de correo electrónico inválido.")]
        public string Email { get; set; } = string.Empty;
    }
}
