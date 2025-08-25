namespace RHWebApp1.Models
{
    public enum Role
    {
        ADMIN,
        MANAGER,
        EMPLOYE
    }

    public class Utilisateur
    {
       
        public Employe? employe;


        public int Id { get; set; }  // clé primaire
        public string NomComplet { get; set; }
        public string Email { get; set; } = null;
        public string MotDePasse { get; set; }
        public Role Role { get; set; } = Role.EMPLOYE;

        public int? DepartementId { get; set; }
        public Departement? Departement { get; set; }
        public string? ResetToken { get; set; }
        public DateTime? ResetTokenExpiry { get; set; }
      //  public object Employe { get; internal set; }
        public Employe? Employe { get; set; }



        public Employe? GetEmploye()
        {
            return employe;
        }


        public void SetEmploye(Employe? value)
        {
            employe = value;
        }
    }
}
