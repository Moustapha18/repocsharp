// DTOs/TacheDto.cs
using System.ComponentModel.DataAnnotations;

namespace RHWepApp1.Models.DTOs
{
    public class CreateTacheDto
    {
        [Required]
        public string Titre { get; set; } = null!;
        [Required]
        public string? Description { get; set; }

        [Required]
        public DateTime DateLimite { get; set; }

        [Required]
        public int EmployeId { get; set; }

        public int? DepartementId { get; set; } // facultatif, sera rempli par le manager
        public string? Statut { get; internal set; }
    }

    public class TacheDto
    {
        public int Id { get; set; }
        public string Titre { get; set; } = null!;
        public string? Description { get; set; }
        public DateTime DateLimite { get; set; }
        public string Statut { get; set; } = "EN_COURS";

        public int EmployeId { get; set; }
        public string EmployeNom { get; set; } = "";   // 👈

        public int? DepartementId { get; set; }
        public string DepartementNom { get; set; } = ""; // 👈

        public DateTime DateCreation { get; set; }
    }

    public class UpdateTacheDto
    {
        public int Id { get; set; }
        public string Titre { get; set; } = null!;
        public string Description { get; set; } = null!;
        public DateTime DateLimite { get; set; }
        public string Etat { get; set; } = null!;  // enum EtatTache en string
        public int EmployeId { get; set; }
    }
}
