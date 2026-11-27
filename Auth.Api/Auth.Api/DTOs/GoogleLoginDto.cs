using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs
{
    public class GoogleLoginDto
    {
        [Required(ErrorMessage = "El IdToken de Google es obligatorio.")]
        public string IdToken { get; set; } = string.Empty;
    }
}
