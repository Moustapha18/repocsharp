public class UtilisateurDto
{
    public int Id { get; set; }                // 👈 int (comme ta DB)
    public string NomComplet { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Role { get; set; } = default!;
    public int? DepartementId { get; set; }
    public int EmployeId { get; set; }
}
