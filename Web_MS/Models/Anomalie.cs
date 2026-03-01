namespace Web_MS.Models
{
    using System.ComponentModel.DataAnnotations;

    public class Anomalie
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le titre est requis")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Le titre doit avoir entre 5 et 200 caractères")]
        public string Titre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La description est requise")]
        [StringLength(5000, MinimumLength = 10, ErrorMessage = "La description doit avoir entre 10 et 5000 caractères")]
        public string Description { get; set; } = string.Empty;

        public DateTime DateCreation { get; set; } = DateTime.Now;
        public DateTime? DateResolution { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un projet")]
        public int ProjetId { get; set; }

        [Range(1, 4, ErrorMessage = "Veuillez sélectionner une priorité")]
        public int PrioriteId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Veuillez sélectionner un type")]
        public int TypeId { get; set; }

        // StatutId peut être 0 au départ (sera défini automatiquement à 1)
        public int StatutId { get; set; } = 1;

        // CreePar sera défini automatiquement par le contrôleur
        public string CreePar { get; set; } = string.Empty;

        // AssigneA est optionnel - ne pas appliquer de validation
        public string? AssigneA { get; set; }

        // Navigation properties
        public virtual Projet Projet { get; set; } = null!;
        public virtual Priorite Priorite { get; set; } = null!;
        public virtual TypeAnomalie Type { get; set; } = null!;
        public virtual Statut Statut { get; set; } = null!;
        public virtual User UserCreateur { get; set; } = null!;
        public virtual User? UserAssigne { get; set; }
        public virtual ICollection<CommentaireAnomalie> Commentaires { get; set; } = new List<CommentaireAnomalie>();
        public virtual ICollection<PieceJointe> PiecesJointes { get; set; } = new List<PieceJointe>();
    }
}
