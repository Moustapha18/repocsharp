using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using BCrypt.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RHWebApp1.Data;
using RHWebApp1.Models;
using RHWebApp1.Services;
using System.Collections.Generic;


namespace RHWebApp1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IJwtService _jwtService;
        private readonly IEmailService _emailService;

        public AuthController(AppDbContext context, IJwtService jwtService, IEmailService emailService)
        {
            _context = context;
            _jwtService = jwtService;
            _emailService = emailService;
        }
        public class RegisterBody
        {
            [Required] public string NomComplet { get; set; } = null!;
            [Required, EmailAddress] public string Email { get; set; } = null!;
            [Required] public string MotDePasse { get; set; } = null!;
            public Role Role { get; set; } = Role.EMPLOYE;
            public int? DepartementId { get; set; }
        }

        // ================================
        // LIST USERS (optionnellement filtrés par rôle)
        // GET /api/Auth/users
        // GET /api/Auth/users?role=MANAGER
        // ================================
        [Authorize(Roles = "ADMIN")]
        [HttpGet("users")]
        public async Task<ActionResult<IEnumerable<UtilisateurDto>>> GetUsers([FromQuery] string? role = null)
        {
            // Point de départ : tous les utilisateurs (lecture seule)
            var query = _context.Utilisateurs.AsNoTracking();

            // Si un rôle est passé (?role=MANAGER), on tente de le parser sur l'enum Role
            if (!string.IsNullOrWhiteSpace(role))
            {
                if (Enum.TryParse<Role>(role, ignoreCase: true, out var roleEnum))
                {
                    query = query.Where(u => u.Role == roleEnum);
                }
                else
                {
                    // rôle inconnu → on renvoie 400
                    return BadRequest(new { message = $"Rôle invalide: {role}. Valeurs possibles: ADMIN, MANAGER, EMPLOYE." });
                }
            }

            // Projection DTO minimale vers le front
            var list = await query
                .Select(u => new UtilisateurDto
                {
                    Id = u.Id,              // si ton Id est int, ToString(); si c'est déjà string, enlève ToString()
                    NomComplet = u.NomComplet,
                    Email = u.Email,
                    Role = u.Role.ToString(),
                    DepartementId = u.DepartementId
                })
                .ToListAsync();

            return Ok(list);
        }





        // ================================
        // REGISTER
        // ================================
        [HttpPost("register")]
        [Authorize(Roles = "ADMIN,MANAGER")]
        public async Task<IActionResult> Register([FromBody] RegisterBody body)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            // Unicité email
            var exists = await _context.Utilisateurs.AnyAsync(u => u.Email == body.Email);
            if (exists) return BadRequest(new { message = "Email déjà utilisé." });

            // Règles selon le rôle du caller
            var isAdmin = User.IsInRole("ADMIN");
            var isManager = User.IsInRole("MANAGER");

            int? targetDeptId = body.DepartementId;
            Role targetRole = body.Role;

            if (isManager)
            {
                // Récupérer le manager connecté
                var managerIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(managerIdStr, out var managerId))
                    return Unauthorized();

                var manager = await _context.Utilisateurs.AsNoTracking()
                                   .FirstOrDefaultAsync(u => u.Id == managerId);
                if (manager == null) return Unauthorized();

                if (manager.DepartementId == null)
                    return BadRequest(new { message = "Votre profil n'est rattaché à aucun département." });

                // Forcer les règles MANAGER :
                // - rôle créé = EMPLOYE uniquement
                // - département = celui du manager
                targetRole = Role.EMPLOYE;
                targetDeptId = manager.DepartementId;
            }
            else if (isAdmin)
            {
                // ADMIN : tu peux exiger le département si tu le souhaites
                // Ici on le rend requis pour tous les comptes créés
                if (targetDeptId == null)
                    return BadRequest(new { message = "Département requis pour la création d'utilisateur." });
            }

            // Création
            var user = new Utilisateur
            {
                NomComplet = body.NomComplet.Trim(),
                Email = body.Email.Trim(),
                MotDePasse = BCrypt.Net.BCrypt.HashPassword(body.MotDePasse),
                Role = targetRole,
                DepartementId = targetDeptId
            };

            _context.Utilisateurs.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                id = user.Id,
                nomComplet = user.NomComplet,
                email = user.Email,
                role = user.Role.ToString(),
                departementId = user.DepartementId
            });
        }

        // ================================
        // LOGIN
        // ================================
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var user = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.MotDePasse, user.MotDePasse))
                return Unauthorized(new { message = "Identifiants invalides." });

            var token = _jwtService.GenerateToken(user);
            return Ok(new { token }); // le front attend { token }
        }

        // ================================
        // ME (profil courant depuis les claims)
        // ================================
        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idClaim, out var userId)) return Unauthorized();

            var u = await _context.Utilisateurs
                                  .Include(x => x.Employe)
                                  .FirstOrDefaultAsync(x => x.Id == userId);
            if (u == null) return NotFound();

            return Ok(new
            {
                id = u.Id,
                nomComplet = u.NomComplet,
                email = u.Email,
                role = u.Role.ToString(),
                employeId = u.Employe?.Id,
                departementId = u.DepartementId
            });
        }




        // ================================
        // FORGOT PASSWORD
        // ================================
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var user = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
                return NotFound(new { message = "Aucun compte trouvé avec cet email." });

            var token = Guid.NewGuid().ToString("N");
            user.ResetToken = token;
            user.ResetTokenExpiry = DateTime.UtcNow.AddHours(1);
            await _context.SaveChangesAsync();

            var resetLink = $"{dto.FrontBaseUrl?.TrimEnd('/') ?? "http://localhost:4200"}/reset-password?email={Uri.EscapeDataString(dto.Email)}&token={Uri.EscapeDataString(token)}";
            await _emailService.SendEmailAsync(dto.Email, "Réinitialisation de mot de passe",
                $"<p>Cliquez sur ce lien pour réinitialiser votre mot de passe :</p><a href='{resetLink}'>Réinitialiser</a>");

            return Ok(new { message = "Email de réinitialisation envoyé." });
        }

        // ================================
        // RESET PASSWORD
        // ================================
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);

            var user = await _context.Utilisateurs.FirstOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null) return NotFound(new { message = "Utilisateur introuvable." });

            if (string.IsNullOrWhiteSpace(user.ResetToken) ||
                user.ResetTokenExpiry == null ||
                user.ResetToken != dto.Token ||
                user.ResetTokenExpiry < DateTime.UtcNow)
            {
                return BadRequest(new { message = "Token invalide ou expiré." });
            }

            user.MotDePasse = BCrypt.Net.BCrypt.HashPassword(dto.NouveauMotDePasse);
            user.ResetToken = null;
            user.ResetTokenExpiry = null;

            await _context.SaveChangesAsync();
            return Ok(new { message = "Mot de passe réinitialisé avec succès." });
        }

        // ================================
        // DTOs
        // ================================
        public class LoginRequest
        {
            public string Email { get; set; } = null!;
            public string MotDePasse { get; set; } = null!;
        }

        public class RegisterRequest
        {
            public string NomComplet { get; set; } = null!;
            public string Email { get; set; } = null!;
            public string MotDePasse { get; set; } = null!;
            public Role? Role { get; set; } // par défaut EMPLOYE
            public int? DepartementId { get; set; }
        }

        public class ForgotPasswordRequest
        {
            public string Email { get; set; } = null!;
            // permet de personnaliser le lien (utile en prod)
            public string? FrontBaseUrl { get; set; }
        }

        public class ResetPasswordRequest
        {
            public string Email { get; set; } = null!;
            public string NouveauMotDePasse { get; set; } = null!;
            public string Token { get; set; } = null!;
        }
    }
}
