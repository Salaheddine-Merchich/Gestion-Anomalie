namespace Web_MS.Models
{
    using System.ComponentModel.DataAnnotations;

    public class Projet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du projet est requis")]
        [StringLength(150, MinimumLength = 3, ErrorMessage = "Le nom doit avoir entre 3 et 150 caractères")]
        public string Nom { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La description ne doit pas dépasser 500 caractères")]
        public string Description { get; set; } = string.Empty;

        public DateTime DateCreation { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<Anomalie> Anomalies { get; set; } = new List<Anomalie>();
    }
}
