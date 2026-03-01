using Microsoft.AspNetCore.Identity;

namespace Web_MS.Models
{
    public class User : IdentityUser
    {
        public string Nom { get; set; } = string.Empty;
        public int Role { get; set; }
        public DateTime DateCreation { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<Anomalie> AnomaliesCreees { get; set; } = new List<Anomalie>();
        public virtual ICollection<Anomalie> AnomaliesAssignees { get; set; } = new List<Anomalie>();
        public virtual ICollection<CommentaireAnomalie> Commentaires { get; set; } = new List<CommentaireAnomalie>();
    }
}
