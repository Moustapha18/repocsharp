using Microsoft.EntityFrameworkCore;
using RHWebApp1.Models;

namespace RHWebApp1.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<Utilisateur> Utilisateurs { get; set; }
        public DbSet<Departement> Departements { get; set; }
        public DbSet<Employe> Employes { get; set; }
        public DbSet<Tache> Taches { get; set; }
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Departement - Responsable (Utilisateur)
            modelBuilder.Entity<Departement>()
                .HasOne(d => d.Responsable)
                .WithMany() // Pas de collection de départements dans Utilisateur
                .HasForeignKey(d => d.ResponsableId)
                .OnDelete(DeleteBehavior.SetNull); // Met ResponsableId à null si utilisateur supprimé

            // Unicité Email utilisateur
            modelBuilder.Entity<Utilisateur>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Employe - Utilisateur : relation 1:1
            modelBuilder.Entity<Employe>()
                .HasOne(e => e.Utilisateur)
                .WithOne(u => u.Employe) // Doit être une propriété dans Utilisateur (à créer)
                .HasForeignKey<Employe>(e => e.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict); // Pas de suppression en cascade

            // Employe - Departement : relation N:1
            modelBuilder.Entity<Employe>()
                .HasOne(e => e.Departement)
                .WithMany(d => d.Employes)
                .HasForeignKey(e => e.DepartementId)
                .OnDelete(DeleteBehavior.Cascade); // Supprime les employés si departement supprimé

            // Configuration explicite pour Tache - Employe
            modelBuilder.Entity<Tache>()
                .HasOne(t => t.Employe)
                .WithMany(e => e.Taches)  // Maintenant que Employe.Taches est correctement défini
                .HasForeignKey(t => t.EmployeId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configuration pour Tache - Departement
            modelBuilder.Entity<Tache>()
                .HasOne(t => t.Departement)
                .WithMany()  // Pas de collection de tâches dans Departement
                .HasForeignKey(t => t.DepartementId)
                .OnDelete(DeleteBehavior.SetNull);

            // Configuration de la précision pour la propriété Salaire
            modelBuilder.Entity<Employe>()
                .Property(e => e.Salaire)
                .HasPrecision(18, 2); // 18 chiffres au total, 2 après la virgule

            // Configuration pour User - Departement (si nécessaire)
            modelBuilder.Entity<User>()
                .HasOne<Departement>()
                .WithMany()
                .HasForeignKey(u => u.DepartementId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unicité nom département
            modelBuilder.Entity<Departement>()
                .HasIndex(d => d.Nom)
                .IsUnique();

            base.OnModelCreating(modelBuilder);
        }
    }

    // Déplacez la classe User à l'extérieur du contexte
    public class User
    {
        public int Id { get; set; }
        public int DepartementId { get; set; }
        // Ajoutez d'autres propriétés si nécessaire
    }
}