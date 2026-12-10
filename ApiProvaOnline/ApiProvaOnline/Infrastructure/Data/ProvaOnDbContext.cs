using ApiProvaOnline.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ApiProvaOnline.Infrastructure.Data
{
    public class ProvaOnDbContext : DbContext
    {
        public ProvaOnDbContext(DbContextOptions<ProvaOnDbContext> options) : base(options) { }

        public DbSet<Prova> Provas { get; set; }
        public DbSet<Aluno> Alunos { get; set; }
        public DbSet<Professor> Professores { get; set; }
        public DbSet<Administrativo> Administrativos { get; set; }
        public DbSet<Pergunta> Perguntas { get; set; }
        public DbSet<PerguntaObjetiva> PerguntasObjetivas { get; set; }
        public DbSet<AlunoResposta> AlunoRespostas { get; set; }
        public DbSet<AlunoRespostaObjetiva> AlunoRespostasObjetivas { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProvaOnDbContext).Assembly);

            // Horários são gravados em UTC. Na leitura, marca o DateTime como UTC para
            // o JSON sair com "Z" e o navegador converter para o fuso do usuário.
            // DataNascimento fica de fora: é uma data, não um instante.
            var utc = new ValueConverter<DateTime, DateTime>(
                v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
            var utcNullable = new ValueConverter<DateTime?, DateTime?>(
                v => v.HasValue && v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.Name == nameof(Aluno.DataNascimento)) continue;

                    if (property.ClrType == typeof(DateTime))
                        property.SetValueConverter(utc);
                    else if (property.ClrType == typeof(DateTime?))
                        property.SetValueConverter(utcNullable);
                }
            }
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = DateTime.UtcNow;
                        entry.Entity.IsDeleted = false;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                        break;
                }
            }
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
