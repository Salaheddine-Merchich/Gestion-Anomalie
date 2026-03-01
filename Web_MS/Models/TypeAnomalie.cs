namespace Web_MS.Models
{
    using System.ComponentModel.DataAnnotations;

    public class TypeAnomalie
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le libellé est requis")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Le libellé doit avoir entre 3 et 100 caractères")]
        public string Libelle { get; set; } = string.Empty;

        // Navigation properties
        public virtual ICollection<Anomalie> Anomalies { get; set; } = new List<Anomalie>();
    }
}
