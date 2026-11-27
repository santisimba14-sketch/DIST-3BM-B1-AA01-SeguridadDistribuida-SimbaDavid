namespace Auth.Api.DTOs
{
    public class UsuarioRolDetalleDto
    {
        public string UsuarioId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public IList<string> Roles { get; set; } = new List<string>();
        public bool EstaBloqueado { get; set; }
        public DateTimeOffset? FinBloqueoUtc { get; set; }
        public int IntentosFallidos { get; set; }
    }
}
