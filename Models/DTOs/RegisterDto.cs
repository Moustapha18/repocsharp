namespace RHWebApp1.Models.DTOs
{
    public class RegisterDto
    {
        public string NomComplet { get; set; } = default!;
        public string Email { get; set; } = default!;
        public string MotDePasse { get; set; } = default!;
        public string Role { get; set; } = "EMPLOYE";  // ADMIN, MANAGER, EMPLOYE
        public int DepartementId { get; set; }         // requis
    }
}
