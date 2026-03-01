namespace Web_MS.Models
{
    public class PieceJointe
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public DateTime DateAjout { get; set; } = DateTime.Now;

        // Foreign key
        public int AnomalieId { get; set; }

        // Navigation property
        public virtual Anomalie Anomalie { get; set; } = null!;
    }
}
