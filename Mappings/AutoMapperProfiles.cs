using AutoMapper;
using RHWebApp1.Models;
using RHWebApp1.Models.DTOs;
using RHWepApp1.Models.DTOs;

namespace RHWebApp1.Mappings
{
    public class AutoMapperProfiles : Profile
    {
        public AutoMapperProfiles()
        {
            // Departement
            CreateMap<Departement, DepartementDto>()
                .ForMember(d => d.ResponsableNom, o => o.MapFrom(s => s.Responsable != null ? s.Responsable.NomComplet : null));
            CreateMap<CreateDepartementDto, Departement>();
            CreateMap<UpdateDepartementDto, Departement>()
                .ForAllMembers(o => o.Condition((src, dest, v) => v != null));

            // Employe
            CreateMap<Employe, EmployeDto>()
                .ForMember(d => d.DepartementNom, o => o.MapFrom(s => s.Departement != null ? s.Departement.Nom : null));
              //  .ForMember(d => d.EmailUtilisateur, o => o.MapFrom(s => s.Utilisateur != null ? s.Utilisateur.Email : null));
            CreateMap<CreateEmployeDto, Employe>();
            CreateMap<UpdateEmployeDto, Employe>();

            // Tache
            CreateMap<Tache, TacheDto>()
                .ForMember(d => d.EmployeNom, o => o.MapFrom(s => s.Employe.NomComplet));

            // Utilisateur
            CreateMap<Utilisateur, UtilisateurDto>()
                .ForMember(d => d.Role, o => o.MapFrom(s => s.Role.ToString()))
                .ForMember(d => d.EmployeId, o => o.MapFrom(s => s.Employe != null ? (int?)s.Employe.Id : null));
        }
    }
}
