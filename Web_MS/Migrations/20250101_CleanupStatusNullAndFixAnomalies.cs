using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Web_MS.Migrations
{
    /// <inheritdoc />
    public partial class CleanupStatusNullAndFixAnomalies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Supprimer les lignes NULL dans la table Statut
            migrationBuilder.Sql("DELETE FROM Statuts WHERE Id IS NULL OR Libelle IS NULL;");

            // 2. S'assurer que StatutId ne peut jamais être NULL
            // Mettre à jour les anomalies sans StatutId vers "Nouvelle" (Id = 1)
            migrationBuilder.Sql(@"
                UPDATE Anomalies 
                SET StatutId = 1 
                WHERE StatutId IS NULL;
            ");

            // 3. Ajouter une contrainte pour empêcher StatutId NULL dans le futur
            migrationBuilder.Sql(@"
                ALTER TABLE Anomalies 
                ADD CONSTRAINT CK_Anomalies_StatutId_NotNull 
                CHECK (StatutId IS NOT NULL);
            ");

            // 4. Vérifier l'intégrité des clés étrangères
            // S'assurer que tous les StatutId pointent vers un Statut valide
            migrationBuilder.Sql(@"
                DELETE FROM Anomalies 
                WHERE StatutId NOT IN (SELECT Id FROM Statuts);
            ");

            // 5. Vérifier l'intégrité des autres clés étrangères
            migrationBuilder.Sql(@"
                DELETE FROM Anomalies 
                WHERE ProjetId NOT IN (SELECT Id FROM Projets);
            ");

            migrationBuilder.Sql(@"
                DELETE FROM Anomalies 
                WHERE PrioriteId NOT IN (SELECT Id FROM Priorites);
            ");

            migrationBuilder.Sql(@"
                DELETE FROM Anomalies 
                WHERE TypeId NOT IN (SELECT Id FROM TypesAnomalie);
            ");

            // 6. Ajouter les statuts standards s'ils n'existent pas
            migrationBuilder.Sql(@"
                IF NOT EXISTS (SELECT 1 FROM Statuts WHERE Id = 1)
                    INSERT INTO Statuts (Id, Libelle) VALUES (1, 'Nouvelle');
                
                IF NOT EXISTS (SELECT 1 FROM Statuts WHERE Id = 2)
                    INSERT INTO Statuts (Id, Libelle) VALUES (2, 'En cours');
                
                IF NOT EXISTS (SELECT 1 FROM Statuts WHERE Id = 3)
                    INSERT INTO Statuts (Id, Libelle) VALUES (3, 'En attente');
                
                IF NOT EXISTS (SELECT 1 FROM Statuts WHERE Id = 4)
                    INSERT INTO Statuts (Id, Libelle) VALUES (4, 'Résolue');
                
                IF NOT EXISTS (SELECT 1 FROM Statuts WHERE Id = 5)
                    INSERT INTO Statuts (Id, Libelle) VALUES (5, 'Fermée');
                
                IF NOT EXISTS (SELECT 1 FROM Statuts WHERE Id = 6)
                    INSERT INTO Statuts (Id, Libelle) VALUES (6, 'Rejetée');
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback: Enlever la contrainte NOT NULL
            migrationBuilder.Sql(@"
                ALTER TABLE Anomalies 
                DROP CONSTRAINT CK_Anomalies_StatutId_NotNull;
            ");
        }
    }
}
