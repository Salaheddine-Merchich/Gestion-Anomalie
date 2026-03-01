namespace Web_MS.Helpers
{
    /// <summary>
    /// Classe centralisée pour la gestion cohérente des couleurs des statuts et priorités
    /// Assure l'uniformité de la charte graphique sur toute l'application
    /// </summary>
    public class ColorHelper
    {
        /// <summary>
        /// Classe de couleur Bootstrap pour le badge de statut (arrière-plan)
        /// </summary>
        public static string GetStatutBadgeClass(int statutId)
        {
            return statutId switch
            {
                1 => "primary",      // Nouvelle ? BLEU (info)
                2 => "warning",      // En cours ? ORANGE (warning)
                3 => "secondary",    // En attente ? GRIS (secondary)
                4 => "success",      // Résolue ? VERT (success)
                5 => "dark",         // Fermée ? VERT FONCÉ (dark)
                6 => "danger",       // Rejetée ? ROUGE (danger)
                _ => "secondary"
            };
        }

        /// <summary>
        /// Classe de couleur Bootstrap pour le texte du badge de statut
        /// </summary>
        public static string GetStatutTextColorClass(int statutId)
        {
            return statutId switch
            {
                1 => "primary",
                2 => "warning",
                3 => "secondary",
                4 => "success",
                5 => "dark",
                6 => "danger",
                _ => "secondary"
            };
        }

        /// <summary>
        /// Classe de couleur Bootstrap pour le badge de priorité (arrière-plan)
        /// </summary>
        public static string GetPrioriteBadgeClass(int prioriteId)
        {
            return prioriteId switch
            {
                1 => "secondary",    // Basse ? GRIS (secondary)
                2 => "warning",      // Moyenne ? JAUNE (warning)
                3 => "danger",       // Haute ? ROUGE (danger)
                4 => "dark",         // Critique ? ROUGE FONCÉ (dark)
                _ => "secondary"
            };
        }

        /// <summary>
        /// Classe de couleur Bootstrap pour le texte du badge de priorité
        /// </summary>
        public static string GetPrioriteTextColorClass(int prioriteId)
        {
            return prioriteId switch
            {
                1 => "secondary",
                2 => "warning",
                3 => "danger",
                4 => "dark",
                _ => "secondary"
            };
        }

        /// <summary>
        /// Classe de couleur Bootstrap pour l'indicateur visuel de priorité
        /// (ligne colorée, point, bande, etc.)
        /// </summary>
        public static string GetPrioriteColorClass(int prioriteId)
        {
            return GetPrioriteBadgeClass(prioriteId);
        }

        /// <summary>
        /// Classe de couleur Bootstrap pour le rôle utilisateur (badges)
        /// </summary>
        public static string GetRoleBadgeClass(int role)
        {
            return role switch
            {
                1 => "danger",      // Administrateur ? ROUGE
                2 => "warning",     // Responsable ? ORANGE
                3 => "info",        // Technicien ? BLEU CIEL
                4 => "secondary",   // Utilisateur ? GRIS
                _ => "light"
            };
        }

        /// <summary>
        /// Classe de couleur Bootstrap pour les statistiques du profil
        /// Statut d'une anomalie créée
        /// </summary>
        public static string GetStatutIconColor(int statutId)
        {
            return statutId switch
            {
                1 => "text-primary",      // Nouvelle
                2 => "text-warning",      // En cours
                3 => "text-secondary",    // En attente
                4 => "text-success",      // Résolue
                5 => "text-dark",         // Fermée
                6 => "text-danger",       // Rejetée
                _ => "text-secondary"
            };
        }

        /// <summary>
        /// Code couleur hexadécimal pour les graphiques (Chart.js)
        /// Basé sur les couleurs Bootstrap standard
        /// </summary>
        public static Dictionary<int, string> GetStatutChartColors()
        {
            return new Dictionary<int, string>
            {
                { 1, "#0d6efd" },    // primary - Nouvelle
                { 2, "#ffc107" },    // warning - En cours
                { 3, "#6c757d" },    // secondary - En attente
                { 4, "#198754" },    // success - Résolue
                { 5, "#212529" },    // dark - Fermée
                { 6, "#dc3545" }     // danger - Rejetée
            };
        }

        /// <summary>
        /// Code couleur hexadécimal pour les graphiques (Chart.js)
        /// Basé sur les couleurs Bootstrap standard
        /// </summary>
        public static Dictionary<int, string> GetPrioriteChartColors()
        {
            return new Dictionary<int, string>
            {
                { 1, "#6c757d" },    // secondary - Basse
                { 2, "#ffc107" },    // warning - Moyenne
                { 3, "#dc3545" },    // danger - Haute
                { 4, "#212529" }     // dark - Critique
            };
        }

        /// <summary>
        /// Récupère le libellé/description d'une couleur
        /// Utile pour les logs ou les descriptions
        /// </summary>
        public static string GetStatutColorName(int statutId)
        {
            return statutId switch
            {
                1 => "Bleu (Info)",
                2 => "Orange (Warning)",
                3 => "Gris (Secondary)",
                4 => "Vert (Success)",
                5 => "Noir (Dark)",
                6 => "Rouge (Danger)",
                _ => "Gris (Secondary)"
            };
        }

        /// <summary>
        /// Récupère le libellé/description d'une couleur de priorité
        /// </summary>
        public static string GetPrioriteColorName(int prioriteId)
        {
            return prioriteId switch
            {
                1 => "Gris (Secondary)",
                2 => "Orange (Warning)",
                3 => "Rouge (Danger)",
                4 => "Noir (Dark)",
                _ => "Gris (Secondary)"
            };
        }
    }
}
