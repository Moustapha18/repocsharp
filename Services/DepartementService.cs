using Microsoft.EntityFrameworkCore;
using RHWebApp1.Data;
using RHWebApp1.Models;
using RHWebApp1.Models.DTOs;

namespace RHWebAPI.Services
{
    public class DepartementService : IDepartementService
    {
        private readonly AppDbContext _context;

        public DepartementService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Departement>> GetAllAsync()
        {
            return await _context.Departements
                .Include(d => d.Responsable)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Departement?> GetByIdAsync(int id)
        {
            return await _context.Departements
                .Include(d => d.Responsable)
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<Departement> CreateAsync(CreateDepartementDto dto)
        {
            // Vérifier si un responsable est spécifié
            if (dto.ResponsableId.HasValue)
            {
                var resp = await _context.Utilisateurs.FindAsync(dto.ResponsableId.Value);
                if (resp == null)
                    throw new ArgumentException("Le responsable indiqué est introuvable.");
                if (resp.Role != Role.MANAGER)
                    throw new ArgumentException("Le responsable doit avoir le rôle MANAGER.");
            }

            var dept = new Departement
            {
                Nom = dto.Nom,
                ResponsableId = dto.ResponsableId // nullable accepté si ton modèle l'autorise
            };

            _context.Departements.Add(dept);
            await _context.SaveChangesAsync();
            return dept;
        }

        public async Task<bool> UpdateAsync(int id, CreateDepartementDto dto)
        {
            var dept = await _context.Departements.FindAsync(id);
            if (dept == null) return false;

            if (dto.ResponsableId.HasValue)
            {
                var resp = await _context.Utilisateurs.FindAsync(dto.ResponsableId.Value);
                if (resp == null)
                    throw new ArgumentException("Le responsable indiqué est introuvable.");
                if (resp.Role != Role.MANAGER)
                    throw new ArgumentException("Le responsable doit avoir le rôle MANAGER.");
                dept.ResponsableId = dto.ResponsableId;
            }
            else
            {
                dept.ResponsableId = null; // Permet de retirer un responsable
            }

            dept.Nom = dto.Nom;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var dept = await _context.Departements.FindAsync(id);
            if (dept == null) return false;

            // Vérifier qu'aucun employé n'est rattaché
            var anyEmploye = await _context.Utilisateurs.AnyAsync(u => u.DepartementId == id);
            if (anyEmploye)
                throw new InvalidOperationException("Impossible de supprimer ce département : des employés y sont encore rattachés.");

            _context.Departements.Remove(dept);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int?> GetDepartementIdByManagerIdAsync(int managerId)
        {
            var dep = await _context.Departements
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.ResponsableId == managerId);

            return dep?.Id;
        }
    }
}
