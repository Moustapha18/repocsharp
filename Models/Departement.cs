using System.Text.Json.Serialization;

namespace RHWebApp1.Models
{
    public class Departement
    {
        public int Id { get; set; }
        public string Nom { get; set; } = null!;
        public int? ResponsableId { get; set; }
        public Utilisateur? Responsable { get; set; }

        [JsonIgnore] // 🔴 coupe la boucle Dep -> Employes -> Dep -> ...
        public ICollection<Employe>? Employes { get; set; }
    }
}
