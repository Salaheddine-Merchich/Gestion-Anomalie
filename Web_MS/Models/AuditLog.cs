namespace Web_MS.Models
{
    using System.ComponentModel.DataAnnotations;

    /// <summary>
    /// Modèle pour enregistrer l'historique de toutes les actions effectuées dans l'application
    /// Cahier des charges 2.1 : Historique des actions
    /// </summary>
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        /// <summary>Type d'entité modifiée (Anomalie, Projet, User, etc.)</summary>
        [Required]
        [StringLength(50)]
        public string EntityType { get; set; } = string.Empty;

        /// <summary>ID de l'entité modifiée</summary>
        public int EntityId { get; set; }

        /// <summary>Action effectuée (Create, Update, Delete)</summary>
        [Required]
        [StringLength(20)]
        public string Action { get; set; } = string.Empty;

        /// <summary>Propriété modifiée (ex: Statut, Description)</summary>
        [StringLength(100)]
        public string? ChangedProperty { get; set; }

        /// <summary>Ancienne valeur</summary>
        public string? OldValue { get; set; }

        /// <summary>Nouvelle valeur</summary>
        public string? NewValue { get; set; }

        /// <summary>Date et heure de l'action</summary>
        public DateTime Timestamp { get; set; } = DateTime.Now;

        /// <summary>ID de l'utilisateur qui a effectué l'action</summary>
        [Required]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Adresse IP (optionnel)</summary>
        [StringLength(50)]
        public string? IpAddress { get; set; }

        /// <summary>Description supplémentaire de l'action</summary>
        [StringLength(500)]
        public string? Description { get; set; }

        // Navigation properties
        public virtual User? User { get; set; }
    }
}
