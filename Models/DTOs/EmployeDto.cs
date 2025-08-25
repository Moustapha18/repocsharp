
// Models/DTOs/EmployeDtos.cs

using System.ComponentModel.DataAnnotations;

public class CreateEmployeDto
{
    [Required] public string NomComplet { get; set; } = null!;
    [Required] public int DepartementId { get; set; }
    [Required] public string Poste { get; set; } = null!;
    public int? UtilisateurId { get; set; }
}

public class UpdateEmployeDto : CreateEmployeDto
{
    [Required] public int Id { get; set; }
}


// DTO de sortie (lecture) — on peut exposer Email ici (projeté depuis Utilisateur)
public class EmployeDto
{
    public int Id { get; set; }
    public string NomComplet { get; set; } = null!;
    public int? DepartementId { get; set; }
    public string? DepartementNom { get; set; }
    public string Poste { get; set; } = null!;
    public int? UtilisateurId { get; set; }
    public string? Email { get; set; }      // ← projeté depuis Utilisateur.Email
}

