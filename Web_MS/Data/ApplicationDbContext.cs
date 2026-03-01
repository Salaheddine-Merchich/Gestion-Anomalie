using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Web_MS.Models;

namespace Web_MS.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Anomalie> Anomalies { get; set; }
        public DbSet<Projet> Projets { get; set; }
        public DbSet<Priorite> Priorites { get; set; }
        public DbSet<TypeAnomalie> TypesAnomalie { get; set; }
        public DbSet<Statut> Statuts { get; set; }
        public DbSet<CommentaireAnomalie> CommentaireAnomalies { get; set; }
        public DbSet<PieceJointe> PiecesJointes { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.ConfigureWarnings(warnings => 
                warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration des relations
            modelBuilder.Entity<Anomalie>()
                .HasOne(a => a.UserCreateur)
                .WithMany(u => u.AnomaliesCreees)
                .HasForeignKey(a => a.CreePar)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Anomalie>()
                .HasOne(a => a.UserAssigne)
                .WithMany(u => u.AnomaliesAssignees)
                .HasForeignKey(a => a.AssigneA)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Anomalie>()
                .HasOne(a => a.Projet)
                .WithMany(p => p.Anomalies)
                .HasForeignKey(a => a.ProjetId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Anomalie>()
                .HasOne(a => a.Priorite)
                .WithMany(p => p.Anomalies)
                .HasForeignKey(a => a.PrioriteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Anomalie>()
                .HasOne(a => a.Type)
                .WithMany(t => t.Anomalies)
                .HasForeignKey(a => a.TypeId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Anomalie>()
                .HasOne(a => a.Statut)
                .WithMany(s => s.Anomalies)
                .HasForeignKey(a => a.StatutId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CommentaireAnomalie>()
                .HasOne(c => c.Anomalie)
                .WithMany(a => a.Commentaires)
                .HasForeignKey(c => c.AnomalieId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CommentaireAnomalie>()
                .HasOne(c => c.User)
                .WithMany(u => u.Commentaires)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PieceJointe>()
                .HasOne(p => p.Anomalie)
                .WithMany(a => a.PiecesJointes)
                .HasForeignKey(p => p.AnomalieId)
                .OnDelete(DeleteBehavior.Cascade);

            // Index pour optimiser les requêtes fréquentes
            modelBuilder.Entity<Anomalie>()
                .HasIndex(a => a.StatutId);
            
            modelBuilder.Entity<Anomalie>()
                .HasIndex(a => a.ProjetId);
            
            modelBuilder.Entity<Anomalie>()
                .HasIndex(a => a.DateCreation);
            
            modelBuilder.Entity<Anomalie>()
                .HasIndex(a => a.PrioriteId);
            
            modelBuilder.Entity<Anomalie>()
                .HasIndex(a => a.CreePar);
            
            modelBuilder.Entity<Anomalie>()
                .HasIndex(a => a.AssigneA);

            modelBuilder.Entity<CommentaireAnomalie>()
                .HasIndex(c => c.AnomalieId);

            // Données initiales
            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            // Statuts
            modelBuilder.Entity<Statut>().HasData(
                new Statut { Id = 1, Libelle = "Nouvelle" },
                new Statut { Id = 2, Libelle = "En cours" },
                new Statut { Id = 3, Libelle = "En attente" },
                new Statut { Id = 4, Libelle = "Résolue" },
                new Statut { Id = 5, Libelle = "Fermée" },
                new Statut { Id = 6, Libelle = "Rejetée" }
            );

            // Priorités
            modelBuilder.Entity<Priorite>().HasData(
                new Priorite { Id = 1, Libelle = "Basse" },
                new Priorite { Id = 2, Libelle = "Moyenne" },
                new Priorite { Id = 3, Libelle = "Haute" },
                new Priorite { Id = 4, Libelle = "Critique" }
            );

            // Types d'anomalies
            modelBuilder.Entity<TypeAnomalie>().HasData(
                new TypeAnomalie { Id = 1, Libelle = "Bug" },
                new TypeAnomalie { Id = 2, Libelle = "Amélioration" },
                new TypeAnomalie { Id = 3, Libelle = "Évolution" },
                new TypeAnomalie { Id = 4, Libelle = "Sécurité" },
                new TypeAnomalie { Id = 5, Libelle = "Performance" }
            );

            // Projets par défaut
            modelBuilder.Entity<Projet>().HasData(
                new Projet { Id = 1, Nom = "Projet A", Description = "Description du projet A" },
                new Projet { Id = 2, Nom = "Projet B", Description = "Description du projet B" }
            );
        }
    }
}
