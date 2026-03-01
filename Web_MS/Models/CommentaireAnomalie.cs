namespace Web_MS.Models
{
    public class CommentaireAnomalie
    {
        public int Id { get; set; }
        public string Commentaire { get; set; } = string.Empty;
        public DateTime DateCommentaire { get; set; } = DateTime.Now;

        // Foreign keys
        public int AnomalieId { get; set; }
        public string UserId { get; set; } = string.Empty;

        // Navigation properties
        public virtual Anomalie Anomalie { get; set; } = null!;
        public virtual User User { get; set; } = null!;
    }
}
