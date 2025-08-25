using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using RHWebApp1.Data;
using RHWebApp1.Models;
using RHWepApp1.Models.DTOs;

namespace RHWebApp1.Services
{
    public class TacheService : ITacheService
    {
        private readonly AppDbContext _context;
        public TacheService(AppDbContext context) { _context = context; }

        // ========= Helpers =========
        private static int? GetUserId(ClaimsPrincipal user)
        {
            var s = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(s, out var id) ? id : (int?)null;
        }

        private async Task<List<int>> GetManagerDepartementIdsAsync(int managerUserId)
        {
            return await _context.Departements
                .Where(d => d.ResponsableId == managerUserId)
                .Select(d => d.Id)
                .ToListAsync();
        }

        private async Task<bool> IsEmployeInManagerScopeAsync(int employeId, int managerUserId)
        {
            var deptIds = await GetManagerDepartementIdsAsync(managerUserId);
            if (deptIds.Count == 0) return false;

            var empDeptId = await _context.Employes
                .Where(e => e.Id == employeId)
                .Select(e => (int?)e.DepartementId)
                .FirstOrDefaultAsync();

            return empDeptId.HasValue && deptIds.Contains(empDeptId.Value);
        }

        // ========= Statuts =========
        private static readonly HashSet<string> StatutsValides = new(StringComparer.OrdinalIgnoreCase)
        { "A_FAIRE", "EN_COURS", "TERMINEE", "A_FAIRE3" };

        private static string NormalizeStatut(string? s)
        {
            var v = (s ?? "EN_COURS").Trim().ToUpperInvariant();
            return StatutsValides.Contains(v) ? v : "EN_COURS";
        }

        // ========= Lecture protégée =========
        public async Task<IReadOnlyList<Tache>> GetAllAsync(ClaimsPrincipal user)
        {
            var isAdmin = user.IsInRole("ADMIN");
            var isManager = user.IsInRole("MANAGER");
            var isEmploye = user.IsInRole("EMPLOYE");
            var uid = GetUserId(user);

            var q = _context.Taches
                .AsNoTracking()
                .Include(t => t.Employe)
                .Include(t => t.Departement)
                .OrderByDescending(t => t.DateCreation);

            if (isAdmin) return await q.ToListAsync();

            if (isManager && uid.HasValue)
            {
                var deptIds = await GetManagerDepartementIdsAsync(uid.Value);
                if (deptIds.Count == 0) return Array.Empty<Tache>();

                return await q.Where(t =>
                    (t.DepartementId != null && deptIds.Contains(t.DepartementId.Value))
                    || (t.Employe.DepartementId != null && deptIds.Contains(t.Employe.DepartementId))
                ).ToListAsync();
            }

            if (isEmploye && uid.HasValue)
            {
                var myEmployeId = await _context.Employes
                    .Where(e => e.UtilisateurId == uid.Value)
                    .Select(e => (int?)e.Id)
                    .FirstOrDefaultAsync();

                if (myEmployeId == null) return Array.Empty<Tache>();
                return await q.Where(t => t.EmployeId == myEmployeId.Value).ToListAsync();
            }

            return Array.Empty<Tache>();
        }

        public async Task<Tache?> GetByIdAsync(int id, ClaimsPrincipal user)
        {
            var isAdmin = user.IsInRole("ADMIN");
            var isManager = user.IsInRole("MANAGER");
            var isEmploye = user.IsInRole("EMPLOYE");
            var uid = GetUserId(user);

            var t = await _context.Taches
                .AsNoTracking()
                .Include(x => x.Employe)
                .Include(x => x.Departement)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (t == null) return null;
            if (isAdmin) return t;

            if (isManager && uid.HasValue)
            {
                var deptIds = await GetManagerDepartementIdsAsync(uid.Value);
                if (deptIds.Count == 0) throw new UnauthorizedAccessException("Aucun département géré.");

                var ok = (t.DepartementId != null && deptIds.Contains(t.DepartementId.Value))
                         || (t.Employe?.DepartementId != null && deptIds.Contains(t.Employe.DepartementId));

                if (!ok) throw new UnauthorizedAccessException("Hors de votre périmètre.");
                return t;
            }

            if (isEmploye && uid.HasValue)
            {
                var myEmployeId = await _context.Employes
                    .Where(e => e.UtilisateurId == uid.Value)
                    .Select(e => (int?)e.Id)
                    .FirstOrDefaultAsync();

                if (myEmployeId != null && t.EmployeId == myEmployeId.Value) return t;
                throw new UnauthorizedAccessException("Hors de votre périmètre.");
            }

            throw new UnauthorizedAccessException("Accès non autorisé.");
        }

        // ========= Création / Mise à jour / Suppression =========
        public async Task<Tache> CreateAsync(CreateTacheDto dto, ClaimsPrincipal user)
        {
            var isManager = user.IsInRole("MANAGER");
            var uid = GetUserId(user);

            if (string.IsNullOrWhiteSpace(dto.Titre))
                throw new ArgumentException("Le titre est requis.");
            if (dto.DateLimite == default)
                throw new ArgumentException("La date limite est requise.");

            var employe = await _context.Employes.FirstOrDefaultAsync(e => e.Id == dto.EmployeId);
            if (employe == null) throw new ArgumentException("Employé introuvable.");

            var departementId = dto.DepartementId ?? employe.DepartementId;
            if (departementId == null) throw new ArgumentException("Département requis.");

            if (isManager && uid.HasValue)
            {
                if (!await IsEmployeInManagerScopeAsync(dto.EmployeId, uid.Value))
                    throw new UnauthorizedAccessException("Vous ne pouvez créer que pour vos employés.");
            }

            var t = new Tache
            {
                Titre = dto.Titre.Trim(),
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                DateLimite = dto.DateLimite,
                Statut = NormalizeStatut(dto.Statut),
                EmployeId = dto.EmployeId,
                DepartementId = departementId
            };

            _context.Taches.Add(t);
            await _context.SaveChangesAsync();
            return t;
        }

        public async Task<bool> UpdateAsync(int id, CreateTacheDto dto, ClaimsPrincipal user)
        {
            var isManager = user.IsInRole("MANAGER");
            var uid = GetUserId(user);

            var t = await _context.Taches.FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return false;

            if (isManager && uid.HasValue)
            {
                if (!await IsEmployeInManagerScopeAsync(t.EmployeId, uid.Value))
                    throw new UnauthorizedAccessException("Hors de votre périmètre.");
            }

            var employe = await _context.Employes.FirstOrDefaultAsync(e => e.Id == dto.EmployeId);
            if (employe == null) throw new ArgumentException("Employé introuvable.");

            var departementId = dto.DepartementId ?? employe.DepartementId;
            if (departementId == null) throw new ArgumentException("Département requis.");

            t.Titre = dto.Titre.Trim();
            t.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            t.DateLimite = dto.DateLimite;
            t.Statut = NormalizeStatut(dto.Statut);
            t.EmployeId = dto.EmployeId;
            t.DepartementId = departementId;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id, ClaimsPrincipal user)
        {
            var isManager = user.IsInRole("MANAGER");
            var uid = GetUserId(user);

            var t = await _context.Taches.FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return false;

            if (isManager && uid.HasValue)
            {
                if (!await IsEmployeInManagerScopeAsync(t.EmployeId, uid.Value))
                    throw new UnauthorizedAccessException("Hors de votre périmètre.");
            }

            _context.Taches.Remove(t);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> MarquerCommeTermineeAsync(int id, ClaimsPrincipal user)
        {
            return await UpdateStatutAsync(id, "TERMINEE", user);
        }

        // ========= Changement de statut dédié =========
        public async Task<bool> UpdateStatutAsync(int id, string statut, ClaimsPrincipal user)
        {
            var isManager = user.IsInRole("MANAGER");
            var isEmploye = user.IsInRole("EMPLOYE");
            var uidStr = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var t = await _context.Taches.FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return false;

            if (isEmploye && int.TryParse(uidStr, out var uidEmp))
            {
                var myEmployeId = await _context.Employes
                    .Where(e => e.UtilisateurId == uidEmp)
                    .Select(e => (int?)e.Id)
                    .FirstOrDefaultAsync();

                if (myEmployeId == null || t.EmployeId != myEmployeId.Value)
                    throw new UnauthorizedAccessException("Vous ne pouvez changer que vos propres tâches.");
            }
            else if (isManager && int.TryParse(uidStr, out var uidMgr))
            {
                if (!await IsEmployeInManagerScopeAsync(t.EmployeId, uidMgr))
                    throw new UnauthorizedAccessException("Hors de votre périmètre.");
            }

            t.Statut = NormalizeStatut(statut);
            await _context.SaveChangesAsync();
            return true;
        }

        // ========= Endpoints "ouverts" réutilisables =========
        public async Task<IReadOnlyList<Tache>> GetByUserIdAsync(int userId)
        {
            var employeId = await _context.Employes
                .Where(e => e.UtilisateurId == userId)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();

            if (employeId == null) return Array.Empty<Tache>();

            return await _context.Taches
                .AsNoTracking()
                .Include(t => t.Employe)
                .Include(t => t.Departement)
                .Where(t => t.EmployeId == employeId.Value)
                .OrderByDescending(t => t.DateCreation)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<Tache>> GetByDepartementIdAsync(int deptId)
        {
            return await _context.Taches
                .AsNoTracking()
                .Include(t => t.Employe)
                .Include(t => t.Departement)
                .Where(t => t.DepartementId == deptId)
                .OrderByDescending(t => t.DateCreation)
                .ToListAsync();
        }
    }
}
