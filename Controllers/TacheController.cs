using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RHWebApp1.Data;
using RHWebApp1.Services;
using RHWepApp1.Models.DTOs;
using RHWebApp1.Models;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TacheController : ControllerBase
{
    private readonly ITacheService _tacheService;
    private readonly AppDbContext _db;

    public TacheController(ITacheService tacheService, AppDbContext db)
    {
        _tacheService = tacheService;
        _db = db;
    }

    // ---------------- Helpers statut ----------------
    private static readonly HashSet<string> StatutsValides = new(StringComparer.OrdinalIgnoreCase)
    { "A_FAIRE", "EN_COURS", "TERMINEE", "A_FAIRE3" };

    private static string NormalizeStatut(string? s)
    {
        var v = (s ?? "").Trim().ToUpperInvariant();
        return StatutsValides.Contains(v) ? v : "";
    }

    private static int? GetUserId(ClaimsPrincipal user)
    {
        var s = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(s, out var id) ? id : (int?)null;
    }

    // ---------------- Périmètre : construit la requête selon le rôle ----------------
    private async Task<IQueryable<Tache>> ScopedQueryAsync(ClaimsPrincipal user, bool asNoTracking = true, bool mineOnly = false)
    {
        var isAdmin = user.IsInRole("ADMIN");
        var isManager = user.IsInRole("MANAGER");
        var isEmploye = user.IsInRole("EMPLOYE");
        var uid = GetUserId(user);

        IQueryable<Tache> baseQ = _db.Taches;
        if (asNoTracking) baseQ = baseQ.AsNoTracking();

        if (isAdmin && !mineOnly) return baseQ;

        if (isManager && uid.HasValue && !mineOnly)
        {
            // ids des départements gérés
            var deptIds = await _db.Departements
                .Where(d => d.ResponsableId == uid.Value)
                .Select(d => d.Id)
                .ToListAsync();

            if (deptIds.Count == 0) return Enumerable.Empty<Tache>().AsQueryable();

            // tâches du département OU des employés rattachés à ces départements
            var q = baseQ.Where(t =>
                (t.DepartementId != null && deptIds.Contains(t.DepartementId.Value))
                || _db.Employes.Any(e => e.Id == t.EmployeId && e.DepartementId != null && deptIds.Contains(e.DepartementId))
            );
            return q;
        }

        // employé : uniquement mes tâches
        if (uid.HasValue)
        {
            var myEmployeId = await _db.Employes
                .Where(e => e.UtilisateurId == uid.Value)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync();

            if (myEmployeId == null) return Enumerable.Empty<Tache>().AsQueryable();
            return baseQ.Where(t => t.EmployeId == myEmployeId.Value);
        }

        return Enumerable.Empty<Tache>().AsQueryable();
    }

    // ---------------- Projection DTO avec noms (join) ----------------
    private static IQueryable<TacheDto> ProjectToDto(IQueryable<Tache> scoped)
    {
        // join pour exposer employeNom / departementNom
        var q =
            from t in scoped
            join e in scoped.Provider.CreateQuery<Employe>(
                (System.Linq.Expressions.Expression)((IQueryable)scoped).Provider.CreateQuery<Employe>(((IQueryable)scoped).Expression)) on 1 equals 0 // no-op placeholder
            select (TacheDto)null;

        // Comme on ne peut pas réutiliser le provider de "scoped" pour d'autres DbSets,
        // on repart de _db mais on intersecte par Id. On crée un wrapper local dans le contrôleur :
        throw new NotImplementedException();
    }

    // Pour éviter la complexité ci-dessus, on fait la projection avec _db et on filtre par Ids du scoped.
    private async Task<IQueryable<TacheDto>> ProjectToDtoAsync(IQueryable<Tache> scoped)
    {
        var ids = await scoped.Select(t => t.Id).ToListAsync(); // Ids autorisés dans le périmètre
        var q =
            from t in _db.Taches.AsNoTracking().Where(x => ids.Contains(x.Id))
            join e in _db.Employes.AsNoTracking() on t.EmployeId equals e.Id
            join dTask in _db.Departements.AsNoTracking() on t.DepartementId equals dTask.Id into dTaskJoin
            from dT in dTaskJoin.DefaultIfEmpty()
            join dEmp in _db.Departements.AsNoTracking() on e.DepartementId equals dEmp.Id into dEmpJoin
            from dE in dEmpJoin.DefaultIfEmpty()
            let depChoisi = dT ?? dE
            select new TacheDto
            {
                Id = t.Id,
                Titre = t.Titre,
                Description = t.Description,
                DateLimite = t.DateLimite,
                Statut = t.Statut,
                EmployeId = t.EmployeId,
                EmployeNom = e.NomComplet ?? "",
                DepartementId = (int?)(t.DepartementId ?? e.DepartementId),
                DepartementNom = depChoisi != null ? depChoisi.Nom : "",
                DateCreation = t.DateCreation
            };
        return q;
    }

    // ============================================================
    // ================    WRITE (inchangés)    ===================
    // ============================================================

    [HttpPost]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> Create([FromBody] CreateTacheDto dto)
    {
        try
        {
            var t = await _tacheService.CreateAsync(dto, User);
            return Ok(new
            {
                t.Id,
                t.Titre,
                t.Description,
                t.DateLimite,
                t.Statut,
                t.EmployeId,
                t.DepartementId,
                t.DateCreation
            });
        }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateTacheDto dto)
    {
        try
        {
            bool ok = await _tacheService.UpdateAsync(id, dto, User);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "ADMIN,MANAGER")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            bool ok = await _tacheService.DeleteAsync(id, User);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    [HttpPut("{id}/terminer")]
    [Authorize(Roles = "ADMIN,MANAGER,EMPLOYE")]
    public async Task<IActionResult> MarquerCommeTerminee(int id)
    {
        try
        {
            bool ok = await _tacheService.MarquerCommeTermineeAsync(id, User);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    public class UpdateStatutDto { public string Statut { get; set; } = "EN_COURS"; }

    [HttpPut("{id:int}/statut")]
    [Authorize(Roles = "ADMIN,MANAGER,EMPLOYE")]
    public async Task<IActionResult> UpdateStatut(int id, [FromBody] UpdateStatutDto dto)
    {
        try
        {
            var ok = await _tacheService.UpdateStatutAsync(id, dto.Statut, User);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException ex) { return StatusCode(403, new { message = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    // ============================================================
    // ================        READ + STATS       =================
    // ============================================================

    // Liste avec filtres query ?statut=&deptId=&mine=
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? statut, [FromQuery] int? deptId, [FromQuery] bool? mine)
    {
        try
        {
            var scoped = await ScopedQueryAsync(User, asNoTracking: true, mineOnly: mine == true);

            if (deptId.HasValue)
            {
                // t.DepartementId ou dep de l'employé
                scoped = scoped.Where(t =>
                    (t.DepartementId != null && t.DepartementId == deptId.Value) ||
                    _db.Employes.Any(e => e.Id == t.EmployeId && e.DepartementId == deptId.Value)
                );
            }

            var s = NormalizeStatut(statut);
            if (!string.IsNullOrEmpty(s))
                scoped = scoped.Where(t => t.Statut == s);

            var dtoQ = await ProjectToDtoAsync(scoped);
            var data = await dtoQ.OrderByDescending(x => x.Id).ToListAsync();
            return Ok(data);
        }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var scoped = await ScopedQueryAsync(User);
            var allowed = await scoped.AnyAsync(t => t.Id == id);
            if (!allowed) return NotFound();

            var dto = await (await ProjectToDtoAsync(scoped))
                .FirstOrDefaultAsync(x => x.Id == id);

            return dto is null ? NotFound() : Ok(dto);
        }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    // Compteur : /api/Tache/count?statut=EN_COURS&deptId=1&mine=true
    [HttpGet("count")]
    public async Task<IActionResult> Count([FromQuery] string? statut, [FromQuery] int? deptId, [FromQuery] bool? mine)
    {
        try
        {
            var scoped = await ScopedQueryAsync(User, asNoTracking: true, mineOnly: mine == true);

            if (deptId.HasValue)
            {
                scoped = scoped.Where(t =>
                    (t.DepartementId != null && t.DepartementId == deptId.Value) ||
                    _db.Employes.Any(e => e.Id == t.EmployeId && e.DepartementId == deptId.Value)
                );
            }

            var s = NormalizeStatut(statut);
            if (!string.IsNullOrEmpty(s))
                scoped = scoped.Where(t => t.Statut == s);

            var count = await scoped.CountAsync();
            return Ok(new { statut = string.IsNullOrEmpty(s) ? null : s, count });
        }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }

    // Récap global : /api/Tache/stats
    [HttpGet("stats")]
    public async Task<IActionResult> Stats([FromQuery] int? deptId, [FromQuery] bool? mine)
    {
        try
        {
            var scoped = await ScopedQueryAsync(User, asNoTracking: true, mineOnly: mine == true);

            if (deptId.HasValue)
            {
                scoped = scoped.Where(t =>
                    (t.DepartementId != null && t.DepartementId == deptId.Value) ||
                    _db.Employes.Any(e => e.Id == t.EmployeId && e.DepartementId == deptId.Value)
                );
            }

            var a_faire = await scoped.Where(t => t.Statut == "A_FAIRE").CountAsync();
            var en_cours = await scoped.Where(t => t.Statut == "EN_COURS").CountAsync();
            var terminee = await scoped.Where(t => t.Statut == "TERMINEE").CountAsync();
            var a_faire3 = await scoped.Where(t => t.Statut == "A_FAIRE3").CountAsync();
            var total = a_faire + en_cours + terminee + a_faire3;

            return Ok(new
            {
                total,
                A_FAIRE = a_faire,
                EN_COURS = en_cours,
                TERMINEE = terminee,
                A_FAIRE3 = a_faire3
            });
        }
        catch (Exception ex) { return StatusCode(500, new { message = ex.GetBaseException().Message }); }
    }
}
