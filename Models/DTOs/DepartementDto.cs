


namespace RHWebApp1.Models.DTOs
{
    // DTO utilisé pour afficher un département
    public class DepartementDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = null!;
        public int? ResponsableId { get; set; }
        public string? ResponsableNom { get; set; }
    }

}

    // DTO pour création d'un département (POST)
    public class CreateDepartementDto
    {
        public string Nom { get; set; } = null!;
        public int? ResponsableId { get; set; }
    }

    // DTO pour mise à jour d'un département (PUT)
    public class UpdateDepartementDto
    {
        public int Id { get; set; }
        public string Nom { get; set; } = null!;
    //  public string? ResponsableId { get; set; }
      public int? ResponsableId { get; set; }
    }

