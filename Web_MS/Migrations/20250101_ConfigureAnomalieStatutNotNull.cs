using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Web_MS.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureAnomalieStatutNotNull : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Vérifier que Anomalies.StatutId ne peut pas être NULL
            migrationBuilder.AlterColumn<int>(
                name: "StatutId",
                table: "Anomalies",
                type: "int",
                nullable: false,  // ? NOT NULL
                defaultValue: 1,   // ? Default à "Nouvelle"
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 2. Ajouter une contrainte CHECK
            migrationBuilder.Sql(@"
                ALTER TABLE Anomalies 
                ADD CONSTRAINT CK_Anomalies_StatutId_NotNull 
                CHECK (StatutId > 0);
            ");

            // 3. Vérifier l'unicité des Statuts (pas de doublons)
            migrationBuilder.Sql(@"
                DELETE FROM Statuts 
                WHERE Id NOT IN (
                    SELECT MIN(Id) 
                    FROM Statuts 
                    WHERE Libelle IS NOT NULL 
                    GROUP BY Libelle
                );
            ");

            // 4. Index pour les requêtes de statut
            migrationBuilder.CreateIndex(
                name: "IX_Anomalies_StatutId",
                table: "Anomalies",
                column: "StatutId");

            migrationBuilder.CreateIndex(
                name: "IX_Statuts_Libelle",
                table: "Statuts",
                column: "Libelle",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Anomalies_StatutId",
                table: "Anomalies");

            migrationBuilder.DropIndex(
                name: "IX_Statuts_Libelle",
                table: "Statuts");

            migrationBuilder.Sql(@"
                ALTER TABLE Anomalies 
                DROP CONSTRAINT CK_Anomalies_StatutId_NotNull;
            ");

            migrationBuilder.AlterColumn<int>(
                name: "StatutId",
                table: "Anomalies",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: false,
                oldDefaultValue: 1);
        }
    }
}
