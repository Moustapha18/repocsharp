using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RHWebApp1.Data;
using RHWebApp1.Models;

namespace RHWebApp1.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // /api/Utilisateur
    [Authorize(Roles = "ADMIN,MANAGER")]
    public class UtilisateurController : ControllerBase
    {
        private readonly AppDbContext _context;
        public UtilisateurController(AppDbContext context) { _context = context; }

        private int? CurrentUserId()
        {
            var s = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(s, out var id) ? id : (int?)null;
        }

        private async Task<int?> CurrentManagerDeptIdAsync()
        {
            var uid = CurrentUserId();
            if (!uid.HasValue) return null;
            var me = await _context.Utilisateurs.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == uid.Value);
            return me?.DepartementId;
        }

        // GET /api/Utilisateur?role=MANAGER (optionnel)
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? role = null)
        {
            var isAdmin = User.IsInRole("ADMIN");
            var isManager = User.IsInRole("MANAGER");

            var q = _context.Utilisateurs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(role))
            {
                if (Enum.TryParse<Role>(role, true, out var r))
                    q = q.Where(u => u.Role == r);
            }

            if (isAdmin)
            {
                var dataAdmin = await q
                    .Select(u => new {
                        u.Id,
                        u.NomComplet,
                        u.Email,
                        Role = u.Role.ToString(),
                        u.DepartementId,
                        DepartementNom = _context.Departements
                            .Where(d => d.Id == u.DepartementId)
                            .Select(d => d.Nom)
                            .FirstOrDefault()
                    })
                    .ToListAsync();
                return Ok(dataAdmin);
            }

            // MANAGER → filtre par son département
            if (isManager)
            {
                var myDeptId = await CurrentManagerDeptIdAsync();
                if (myDeptId == null) return Ok(Array.Empty<object>());

                var dataMgr = await q
                    .Where(u => u.DepartementId == myDeptId)
                    .Select(u => new {
                        u.Id,
                        u.NomComplet,
                        u.Email,
                        Role = u.Role.ToString(),
                        u.DepartementId,
                        DepartementNom = _context.Departements
                            .Where(d => d.Id == u.DepartementId)
                            .Select(d => d.Nom)
                            .FirstOrDefault()
                    })
                    .ToListAsync();

                return Ok(dataMgr);
            }

            return Forbid();
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var isAdmin = User.IsInRole("ADMIN");
            var isManager = User.IsInRole("MANAGER");

            var u = await _context.Utilisateurs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            if (isManager)
            {
                var myDeptId = await CurrentManagerDeptIdAsync();
                if (myDeptId == null || u.DepartementId != myDeptId) return Forbid();
            }

            var dto = new
            {
                u.Id,
                u.NomComplet,
                u.Email,
                Role = u.Role.ToString(),
                u.DepartementId,
                DepartementNom = await _context.Departements
                    .Where(d => d.Id == u.DepartementId)
                    .Select(d => d.Nom)
                    .FirstOrDefaultAsync()
            };

            return Ok(dto);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UtilisateurDto dto)
        {
            var isAdmin = User.IsInRole("ADMIN");
            var isManager = User.IsInRole("MANAGER");

            var u = await _context.Utilisateurs.FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            if (isManager)
            {
                var myDeptId = await CurrentManagerDeptIdAsync();
                if (myDeptId == null || u.DepartementId != myDeptId) return Forbid();

                // Un manager ne peut pas élever/éditer des ADMIN/MANAGER
                if (u.Role != Role.EMPLOYE) return Forbid();

                // Forcer la cohérence : rester sur son département
                u.DepartementId = myDeptId;
                // Et ne pas changer le rôle en autre chose qu'EMPLOYE
                u.Role = Role.EMPLOYE;
            }
            else
            {
                // ADMIN : libre
                if (Enum.TryParse<Role>(dto.Role, true, out var r)) u.Role = r;
                u.DepartementId = dto.DepartementId;
            }

            u.NomComplet = dto.NomComplet;
            u.Email = dto.Email;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var isAdmin = User.IsInRole("ADMIN");
            var isManager = User.IsInRole("MANAGER");

            var u = await _context.Utilisateurs.FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            if (isManager)
            {
                var myDeptId = await CurrentManagerDeptIdAsync();
                if (myDeptId == null || u.DepartementId != myDeptId) return Forbid();
                if (u.Role != Role.EMPLOYE) return Forbid();
            }

            _context.Utilisateurs.Remove(u);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
