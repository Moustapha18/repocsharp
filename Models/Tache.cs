using System.ComponentModel.DataAnnotations.Schema;
using RHWebApp1.Models;

public class Tache
{
   
        public int Id { get; set; }

        [Column("Nom")]                 // ✅ mappe la propriété sur la colonne SQL "Nom"
        public string Titre { get; set; } = null!;

        public string? Description { get; set; }
        public DateTime DateLimite { get; set; }
        public string Statut { get; set; } = "EN_COURS";

        public int EmployeId { get; set; }
        public Employe Employe { get; set; } = null!;

        public int? DepartementId { get; set; }
        public Departement? Departement { get; set; }

        public DateTime DateCreation { get; set; } = DateTime.UtcNow;

    

}
