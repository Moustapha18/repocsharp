using System.Text.Json.Serialization;

namespace RHWebApp1.Models
{
    public class Employe
    {
        public int Id { get; set; }
        public string NomComplet { get; set; } = null!;
        public int DepartementId { get; set; }
        public string Poste { get; set; } = null!;
        public int? UtilisateurId { get; set; }
        // FK optionnelle
         public Departement? Departement { get; set; }
         public Utilisateur? Utilisateur { get; set; } // [JsonIgnore] // 🔴 évite un autre cycle par les tâches
        public ICollection<Tache>? Taches { get; set; } // public string Email { get; internal set; }
        public int Salaire { get; internal set; } // public string Email { get; set; }
    }
}
