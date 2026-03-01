using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Web_MS.Data;
using Web_MS.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Ajouter la compression des réponses
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<GzipCompressionProvider>();
    options.Providers.Add<BrotliCompressionProvider>();
});

// Configuration de Gzip
builder.Services.Configure<GzipCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Optimal;
});

// Configuration de Brotli
builder.Services.Configure<BrotliCompressionProviderOptions>(options =>
{
    options.Level = System.IO.Compression.CompressionLevel.Optimal;
});

// Entity Framework
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Identity
builder.Services.AddIdentity<User, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 1;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Configuration des cookies
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/Login";
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.SlidingExpiration = true;
    options.Cookie.Name = "AspNetCore.Identity.Application";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
});

// Désactiver l'authentification pour le développement
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 1;
    options.SignIn.RequireConfirmedEmail = false;
    options.SignIn.RequireConfirmedPhoneNumber = false;
});

// IMPORTANT: Ajouter HttpContextAccessor pour les contrôleurs
builder.Services.AddHttpContextAccessor();

builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Activer la compression des réponses
app.UseResponseCompression();

app.UseHttpsRedirection();

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // Cache les fichiers statiques pendant 30 jours
        ctx.Context.Response.Headers.Append("Cache-Control", "public, max-age=2592000");
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "debug",
    pattern: "debug/{action=Index}/{id?}",
    defaults: new { controller = "Debug", action = "Index" });

app.MapRazorPages();

// Seed data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();
    context.Database.Migrate();
    
    var userManager = services.GetRequiredService<UserManager<User>>();
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var logger = services.GetRequiredService<ILogger<Program>>();
    
    await SeedData.Initialize(services);
    
    // ✅ Validation et nettoyage des données au démarrage (intégré)
    await ValidateAndCleanDataAsync(context, logger);
}

app.Run();

/// <summary>
/// Valide et nettoie les données de la base au démarrage
/// </summary>
async Task ValidateAndCleanDataAsync(ApplicationDbContext context, ILogger<Program> logger)
{
    logger.LogInformation("Début de la validation et du nettoyage des données");

    try
    {
        // 1. Vérifier et nettoyer les statuts NULL
        var nullStatuses = await context.Statuts
            .Where(s => string.IsNullOrEmpty(s.Libelle))
            .ToListAsync();

        if (nullStatuses.Any())
        {
            context.Statuts.RemoveRange(nullStatuses);
            await context.SaveChangesAsync();
            logger.LogInformation("Statuts NULL supprimés: {Count}", nullStatuses.Count);
        }

        // 2. Vérifier que les statuts standards existent
        var requiredStatuses = new[]
        {
            new Statut { Id = 1, Libelle = "Nouvelle" },
            new Statut { Id = 2, Libelle = "En cours" },
            new Statut { Id = 3, Libelle = "En attente" },
            new Statut { Id = 4, Libelle = "Résolue" },
            new Statut { Id = 5, Libelle = "Fermée" },
            new Statut { Id = 6, Libelle = "Rejetée" }
        };

        foreach (var status in requiredStatuses)
        {
            var existing = await context.Statuts.FirstOrDefaultAsync(s => s.Id == status.Id);
            if (existing == null)
            {
                context.Statuts.Add(status);
            }
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Statuts standards vérifiés");

        // 3. Garantir que StatutId n'est jamais NULL
        var anomaliesWithoutStatut = await context.Anomalies
            .Where(a => a.StatutId == null || a.StatutId <= 0)
            .ToListAsync();

        if (anomaliesWithoutStatut.Any())
        {
            foreach (var anomalie in anomaliesWithoutStatut)
            {
                anomalie.StatutId = 1;
            }
            await context.SaveChangesAsync();
            logger.LogInformation("Anomalies sans StatutId corrigées: {Count}", anomaliesWithoutStatut.Count);
        }

        logger.LogInformation("Validation et nettoyage des données réussis");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Erreur lors du nettoyage des données");
    }
}
