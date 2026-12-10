using ApiProvaOnline.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiProvaOnline.Infrastructure.Data
{
    /// <summary>
    /// Prepara o banco local ao subir a API em Development:
    /// aplica as migrations pendentes e cria o primeiro administrador.
    /// Sem esse administrador não há como entrar num banco vazio, porque
    /// o cadastro de administrador exige estar logado como administrador.
    /// Nunca roda fora de Development.
    /// </summary>
    public static class DevelopmentSeeder
    {
        public static void Executar(WebApplication app)
        {
            if (!app.Environment.IsDevelopment())
                return;

            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ProvaOnDbContext>();

            db.Database.Migrate();

            if (db.Administrativos.Any())
                return;

            var email = app.Configuration["Seed:AdminEmail"];
            var senha = app.Configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            {
                app.Logger.LogWarning(
                    "Nenhum administrador no banco e Seed:AdminEmail/Seed:AdminPassword não configurados. " +
                    "Defina-os com dotnet user-secrets para criar o primeiro administrador.");
                return;
            }

            db.Administrativos.Add(new Administrativo
            {
                Nome = "Administrador Local",
                Email = email,
                Senha = BCrypt.Net.BCrypt.HashPassword(senha),
                DataHoraRegistro = DateTime.UtcNow
            });
            db.SaveChanges();

            app.Logger.LogInformation("Administrador local {Email} criado.", email);
        }
    }
}
