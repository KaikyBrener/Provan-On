namespace ApiProvaOnline.Application.DTOs.Responses
{
    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public UsuarioLogadoDTO Usuario { get; set; } = new();
    }
}
