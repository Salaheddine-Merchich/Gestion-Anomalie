using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Web_MS.Models;

namespace Web_MS.Data
{
    public static class SeedData
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            using var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>());

            // S'assurer que la base de données est créée
            await context.Database.EnsureCreatedAsync();

            var userManager = serviceProvider.GetRequiredService<UserManager<User>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            // Créer les rôles
            await CreateRoles(roleManager);

            // Créer l'utilisateur administrateur par défaut
            await CreateDefaultAdmin(userManager);

            // Créer les données de base pour les anomalies
            await CreateBasicData(context);
        }

        private static async Task CreateRoles(RoleManager<IdentityRole> roleManager)
        {
            string[] roleNames = { "Administrateur", "Responsable", "Technicien", "Utilisateur" };

            foreach (var roleName in roleNames)
            {
                var roleExist = await roleManager.RoleExistsAsync(roleName);
                if (!roleExist)
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
        }

        private static async Task CreateDefaultAdmin(UserManager<User> userManager)
        {
            var defaultUser = new User
            {
                UserName = "admin@gestionanomalie.com",
                Email = "admin@gestionanomalie.com",
                Nom = "Administrateur",
                Role = 1 // Administrateur
            };

            var user = await userManager.FindByEmailAsync(defaultUser.Email);

            if (user == null)
            {
                await userManager.CreateAsync(defaultUser, "Admin123!");
                await userManager.AddToRoleAsync(defaultUser, "Administrateur");
            }
        }

        private static async Task CreateBasicData(ApplicationDbContext context)
        {
            // Vérifier si les données existent déjà
            if (context.Projets.Any() || context.Priorites.Any() || context.Statuts.Any())
            {
                return; // Les données existent déjà
            }

            // Créer les projets
            var projets = new[]
            {
                new Projet { Nom = "Site Web E-commerce", Description = "Développement du site e-commerce principal", DateCreation = DateTime.Now.AddDays(-30) },
                new Projet { Nom = "Application Mobile", Description = "Application iOS/Android pour les clients", DateCreation = DateTime.Now.AddDays(-20) },
                new Projet { Nom = "Système ERP", Description = "Migration du système ERP vers le cloud", DateCreation = DateTime.Now.AddDays(-10) }
            };
            context.Projets.AddRange(projets);

            // Créer les priorités
            var priorites = new[]
            {
                new Priorite { Libelle = "Critique" },
                new Priorite { Libelle = "Haute" },
                new Priorite { Libelle = "Moyenne" },
                new Priorite { Libelle = "Basse" }
            };
            context.Priorites.AddRange(priorites);

            // Créer les statuts
            var statuts = new[]
            {
                new Statut { Libelle = "Nouveau" },
                new Statut { Libelle = "En cours" },
                new Statut { Libelle = "En attente" },
                new Statut { Libelle = "Résolu" },
                new Statut { Libelle = "Fermé" }
            };
            context.Statuts.AddRange(statuts);

            // Créer les types d'anomalies
            var types = new[]
            {
                new TypeAnomalie { Libelle = "Bug" },
                new TypeAnomalie { Libelle = "Amélioration" },
                new TypeAnomalie { Libelle = "Évolution" },
                new TypeAnomalie { Libelle = "Documentation" },
                new TypeAnomalie { Libelle = "Performance" }
            };
            context.TypesAnomalie.AddRange(types);

            // Créer des utilisateurs de test
            var users = new[]
            {
                new User { UserName = "tech1@gestionanomalie.com", Email = "tech1@gestionanomalie.com", Nom = "Technicien 1", Role = 3 },
                new User { UserName = "tech2@gestionanomalie.com", Email = "tech2@gestionanomalie.com", Nom = "Technicien 2", Role = 3 },
                new User { UserName = "resp1@gestionanomalie.com", Email = "resp1@gestionanomalie.com", Nom = "Responsable 1", Role = 2 }
            };
            context.Users.AddRange(users);

            await context.SaveChangesAsync();

            // Créer des anomalies de test
            var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == "admin@gestionanomalie.com");
            var techUser1 = await context.Users.FirstOrDefaultAsync(u => u.Email == "tech1@gestionanomalie.com");
            
            if (adminUser != null)
            {
                var anomalies = new[]
                {
                    new Anomalie 
                    { 
                        Titre = "Bug de connexion sur la page d'accueil", 
                        Description = "Les utilisateurs ne peuvent pas se connecter depuis la mise à jour", 
                        DateCreation = DateTime.Now.AddDays(-5),
                        ProjetId = 1,
                        PrioriteId = 1, // Critique
                        StatutId = 2, // En cours
                        TypeId = 1, // Bug
                        CreePar = adminUser.Id,
                        AssigneA = techUser1?.Id
                    },
                    new Anomalie 
                    { 
                        Titre = "Amélioration du panier d'achat", 
                        Description = "Ajouter la fonctionnalité de sauvegarde du panier", 
                        DateCreation = DateTime.Now.AddDays(-3),
                        ProjetId = 1,
                        PrioriteId = 2, // Haute
                        StatutId = 1, // Nouveau
                        TypeId = 2, // Amélioration
                        CreePar = adminUser.Id
                    },
                    new Anomalie 
                    { 
                        Titre = "Optimisation des temps de chargement", 
                        Description = "La page produit met plus de 5 secondes à charger", 
                        DateCreation = DateTime.Now.AddDays(-7),
                        DateResolution = DateTime.Now.AddDays(-2),
                        ProjetId = 1,
                        PrioriteId = 3, // Moyenne
                        StatutId = 4, // Résolu
                        TypeId = 5, // Performance
                        CreePar = adminUser.Id,
                        AssigneA = techUser1?.Id
                    },
                    new Anomalie 
                    { 
                        Titre = "Bug sur l'application mobile iOS", 
                        Description = "L'application crash au démarrage sur iOS 17", 
                        DateCreation = DateTime.Now.AddDays(-2),
                        ProjetId = 2,
                        PrioriteId = 1, // Critique
                        StatutId = 1, // Nouveau
                        TypeId = 1, // Bug
                        CreePar = adminUser.Id
                    },
                    new Anomalie 
                    { 
                        Titre = "Documentation API manquante", 
                        Description = "Il manque la documentation pour les endpoints de paiement", 
                        DateCreation = DateTime.Now.AddDays(-1),
                        DateResolution = DateTime.Now.AddHours(-6),
                        ProjetId = 1,
                        PrioriteId = 4, // Basse
                        StatutId = 4, // Résolu
                        TypeId = 4, // Documentation
                        CreePar = adminUser.Id
                    }
                };
                context.Anomalies.AddRange(anomalies);
            }

            await context.SaveChangesAsync();
        }
    }
}
