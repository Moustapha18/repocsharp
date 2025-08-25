using System.Security.Claims;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RHWebApp1.Data;
using RHWebApp1.Models;
using RHWebApp1.Models.DTOs;
using RHWepApp1.Models.DTOs;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DepartementsController : ControllerBase
{

    private readonly AppDbContext _context;
    public DepartementsController(AppDbContext context) { _context = context; }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var d = await _context.Departements
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (d == null) return NotFound();

        return Ok(new
        {
            id = d.Id,
            nom = d.Nom,
            responsableId = d.ResponsableId
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var data = await _context.Departements
            .Select(d => new {
                id = d.Id,
                nom = d.Nom,
                responsableId = d.ResponsableId,
                responsableNom = _context.Utilisateurs
                    .Where(u => u.Id == d.ResponsableId)
                    .Select(u => u.NomComplet)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return Ok(data);
    }
    // Dans DepartementsController
    [HttpPost("backfill-manager-dept")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> BackfillManagerDept()
    {
        var deps = await _context.Departements.AsNoTracking().ToListAsync();
        foreach (var d in deps)
        {
            if (d.ResponsableId.HasValue)
            {
                var m = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Id == d.ResponsableId.Value);
                if (m != null && m.Role == Role.MANAGER && m.DepartementId != d.Id)
                {
                    m.DepartementId = d.Id;
                }
            }
        }
        await _context.SaveChangesAsync();
        return Ok(new { done = true });
    }


    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Create([FromBody] CreateDepartementDto dto)
    {
        if (dto.ResponsableId.HasValue)
        {
            var resp = await _context.Utilisateurs.FindAsync(dto.ResponsableId.Value);
            if (resp == null) return BadRequest("Responsable introuvable.");
            if (resp.Role != Role.MANAGER) return BadRequest("Le responsable doit être un MANAGER.");
        }

        var dept = new Departement { Nom = dto.Nom, ResponsableId = dto.ResponsableId };
        _context.Departements.Add(dept);
        await _context.SaveChangesAsync();

        // 👇 Synchroniser le rattachement du manager
        if (dto.ResponsableId.HasValue)
        {
            var resp = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Id == dto.ResponsableId.Value);
            if (resp != null)
            {
                resp.DepartementId = dept.Id;
                await _context.SaveChangesAsync();
            }
        }

        var result = new DepartementDto
        {
            Id = dept.Id,
            Nom = dept.Nom,
            ResponsableId = dept.ResponsableId,
            ResponsableNom = dto.ResponsableId.HasValue
                ? await _context.Utilisateurs.Where(u => u.Id == dto.ResponsableId.Value)
                      .Select(u => u.NomComplet).FirstOrDefaultAsync()
                : null
        };
        return Ok(result);
    }

    // 🔹 Modifier un département (ADMIN uniquement)
    [HttpPut("{id}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateDepartementDto dto)
    {
        var dep = await _context.Departements.FindAsync(id);
        if (dep == null) return NotFound();

        // Si on renseigne un responsable
        if (dto.ResponsableId.HasValue)
        {
            var resp = await _context.Utilisateurs.FindAsync(dto.ResponsableId.Value);
            if (resp == null) return BadRequest("Responsable introuvable.");
            if (resp.Role != Role.MANAGER) return BadRequest("Le responsable doit être un MANAGER.");

            dep.ResponsableId = dto.ResponsableId.Value;

            // 👇 Synchroniser le rattachement du manager au département
            resp.DepartementId = id;
        }
        else
        {
            // On autorise d'enlever le responsable
            dep.ResponsableId = null;
        }

        dep.Nom = dto.Nom;
        await _context.SaveChangesAsync();
        return NoContent();
    }


    // 🔹 Supprimer un département (ADMIN uniquement)
    [HttpDelete("{id}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(int id)
    {
        var dep = await _context.Departements.FindAsync(id);
        if (dep == null) return NotFound();

        // Vérifier si des employés y sont rattachés
        var anyEmploye = await _context.Utilisateurs.AnyAsync(u => u.DepartementId == id);
        if (anyEmploye)
            return BadRequest("Impossible de supprimer : des employés sont encore rattachés à ce département.");

        _context.Departements.Remove(dep);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
