using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using RHWebApp1.Data;
using RHWebApp1.Models;
using RHWepApp1.Models.DTOs;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeController : ControllerBase
{
    private readonly AppDbContext _context;

    public EmployeController(AppDbContext context)
    {
        _context = context;
    }
    [HttpPost]
    public async Task<ActionResult<EmployeDto>> PostEmploye([FromBody] CreateEmployeDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        if (!await _context.Departements.AnyAsync(d => d.Id == dto.DepartementId))
            return BadRequest(new { message = "Département introuvable." });

        if (dto.UtilisateurId.HasValue)
        {
            // FK existe ?
            var existsUser = await _context.Utilisateurs.AnyAsync(u => u.Id == dto.UtilisateurId.Value);
            if (!existsUser) return BadRequest(new { message = "Utilisateur introuvable." });

            // Unicité (si ton index unique IX_Employes_UtilisateurId est en place)
            var dejaPris = await _context.Employes.AnyAsync(e => e.UtilisateurId == dto.UtilisateurId.Value);
            if (dejaPris) return BadRequest(new { message = "Cet utilisateur est déjà lié à un employé." });
        }

        var e = new Employe
        {
            NomComplet = dto.NomComplet.Trim(),
            DepartementId = dto.DepartementId,
            Poste = dto.Poste.Trim(),
            UtilisateurId = dto.UtilisateurId
        };

        _context.Employes.Add(e);
        await _context.SaveChangesAsync();

        var created = await _context.Employes
            .Include(x => x.Departement)
            .Include(x => x.Utilisateur)
            .AsNoTracking()
            .FirstAsync(x => x.Id == e.Id);

        return CreatedAtAction(nameof(GetEmployeById), new { id = created.Id }, new EmployeDto
        {
            Id = created.Id,
            NomComplet = created.NomComplet,
            DepartementId = created.DepartementId,
            DepartementNom = created.Departement?.Nom,
            Poste = created.Poste,
            UtilisateurId = created.UtilisateurId,
          //  Email = created.Utilisateur?.Email  // ← projeté
        });
    }


    [HttpPut("{id:int}")]
    public async Task<IActionResult> PutEmploye(int id, [FromBody] UpdateEmployeDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        var e = await _context.Employes.FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return NotFound();

        if (!await _context.Departements.AnyAsync(d => d.Id == dto.DepartementId))
            return BadRequest(new { message = "Département introuvable." });

        if (dto.UtilisateurId.HasValue)
        {
            var existsUser = await _context.Utilisateurs.AnyAsync(u => u.Id == dto.UtilisateurId.Value);
            if (!existsUser) return BadRequest(new { message = "Utilisateur introuvable." });

            var dejaPris = await _context.Employes.AnyAsync(x => x.UtilisateurId == dto.UtilisateurId.Value && x.Id != id);
            if (dejaPris) return BadRequest(new { message = "Cet utilisateur est déjà lié à un autre employé." });
        }

        e.NomComplet = dto.NomComplet.Trim();
        e.DepartementId = dto.DepartementId;
        e.Poste = dto.Poste.Trim();
        e.UtilisateurId = dto.UtilisateurId;

        await _context.SaveChangesAsync();
        return NoContent();
    }
    // EmployeController
    // Liste complète (avec filtrage par rôle)
    [HttpGet("")]                               // 👈 important : route "" explicite
    public async Task<ActionResult<IEnumerable<EmployeDto>>> GetAll()
    {
        var isAdmin = User.IsInRole("ADMIN");
        var isManager = User.IsInRole("MANAGER");
        var isEmploye = User.IsInRole("EMPLOYE");
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId);

        IQueryable<Employe> q = _context.Employes
            .AsNoTracking()
            .Include(e => e.Departement)
            .Include(e => e.Utilisateur);

        if (isAdmin)
        {
            // tout
        }
        else if (isManager)
        {
            var deptIds = await _context.Departements
                .Where(d => d.ResponsableId == userId)
                .Select(d => d.Id)
                .ToListAsync();

            if (deptIds.Count == 0) return Ok(Enumerable.Empty<EmployeDto>());
            q = q.Where(e => deptIds.Contains(e.DepartementId));

        }
        else if (isEmploye)
        {
            var myEmployeId = await _context.Employes
                .Where(e => e.UtilisateurId == userId)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();

            if (myEmployeId == null) return Ok(Enumerable.Empty<EmployeDto>());
            q = q.Where(e => e.Id == myEmployeId.Value);
        }
        else return Forbid();

        var data = await q
            .OrderBy(e => e.NomComplet)
            .Select(e => new EmployeDto
            {
                Id = e.Id,
                NomComplet = e.NomComplet,
                DepartementId = e.DepartementId,
                DepartementNom = e.Departement != null ? e.Departement.Nom : null,
                Poste = e.Poste,
                UtilisateurId = e.UtilisateurId,
                Email = e.Utilisateur != null ? e.Utilisateur.Email : null
            })
            .ToListAsync();

        return Ok(data);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeDto>> GetEmployeById(int id)
    {
        var e = await _context.Employes
            .Include(x => x.Departement)
            .Include(x => x.Utilisateur)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (e == null) return NotFound();

        return Ok(new EmployeDto
        {
            Id = e.Id,
            NomComplet = e.NomComplet,
            DepartementId = e.DepartementId,
            DepartementNom = e.Departement?.Nom,
            Poste = e.Poste,
            UtilisateurId = e.UtilisateurId,
            Email = e.Utilisateur?.Email
        });
    }

    //[HttpPut("{id:int}")]
    //public async Task<IActionResult> PutEmploye(int id, UpdateEmployeDto dto)
    //{
    //    if (!ModelState.IsValid) return ValidationProblem(ModelState);

    //    var e = await _context.Employes.FirstOrDefaultAsync(x => x.Id == id);
    //    if (e == null) return NotFound();

    //    if (!await _context.Departements.AnyAsync(d => d.Id == dto.DepartementId))
    //        return BadRequest(new { message = "Département introuvable." });

    //    // ✅ verif unicité sauf pour l'enregistrement courant
    //    if (dto.UtilisateurId.HasValue)
    //    {
    //        var dejaPris = await _context.Employes
    //            .AnyAsync(x => x.UtilisateurId == dto.UtilisateurId.Value && x.Id != id);
    //        if (dejaPris)
    //            return BadRequest(new { message = "Cet utilisateur est déjà lié à un autre employé." });
    //    }

    //    e.NomComplet = dto.NomComplet;
    //    e.DepartementId = dto.DepartementId;
    //    e.Poste = dto.Poste;
    //    e.Email = dto.Email;                 // si tu stockes l’email
    //    e.UtilisateurId = (int)dto.UtilisateurId;

    //    await _context.SaveChangesAsync();
    //    return NoContent();
    //}


    private EmployeDto GetEmploye(Employe e)
    {
        return new EmployeDto
        {
            Id = e.Id,
            NomComplet = e.NomComplet,                      // 👈 affichera bien l’email
            DepartementId = e.DepartementId,
            DepartementNom = e.Departement != null ? e.Departement.Nom : null,
            Poste = e.Poste,
            UtilisateurId = e.UtilisateurId
        };
    }



    //// 🔹 Modifier un employé
    //[HttpPut("{id}")]
    //[Authorize(Roles = "ADMIN,MANAGER")]
    //public async Task<IActionResult> PutEmploye(int id, UpdateEmployeDto dto)
    //{
    //    var employe = await _context.Employes.FindAsync(id);
    //    if (employe == null) return NotFound();

    //    var role = User.FindFirstValue(ClaimTypes.Role);
    //    var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

    //    if (role == "MANAGER" && employe.DepartementId != (await _context.Utilisateurs.FindAsync(userId))?.DepartementId)
    //        return Forbid("Vous ne pouvez modifier que les employés de votre département.");

    //    employe.NomComplet = dto.NomComplet;
    //    employe.Email = dto.Email;
    //    employe.Poste = dto.Poste;
    //    employe.DateEmbauche = dto.DateEmbauche;
    //    employe.Salaire = dto.Salaire;
    //    employe.DepartementId = dto.DepartementId;
    //    employe.UtilisateurId = (int)dto.UtilisateurId;


    //    await _context.SaveChangesAsync();
    //    return NoContent();
    //}

    // 🔹 Supprimer un employé
    [HttpDelete("{id}")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> DeleteEmploye(int id)
    {
        var employe = await _context.Employes.FindAsync(id);
        if (employe == null) return NotFound();

        var role = User.FindFirstValue(ClaimTypes.Role);
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        if (role == "MANAGER" && employe.DepartementId != (await _context.Utilisateurs.FindAsync(userId))?.DepartementId)
            return Forbid("Vous ne pouvez supprimer que les employés de votre département.");

        _context.Employes.Remove(employe);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
