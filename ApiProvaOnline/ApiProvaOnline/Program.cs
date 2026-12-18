using ApiProvaOnline.Application.Interfaces;
using ApiProvaOnline.Application.Services;
using ApiProvaOnline.Infrastructure.Data;
using ApiProvaOnline.Infrastructure.Repositories;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ApiProvaOnline.Infrastructure.Middleware;
using Serilog;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

// Só console: o disco do container é apagado a cada deploy, e a hospedagem
// já guarda o que sai no console.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    Log.Information("Iniciando a API...");
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

// 1. Configurar CORS por ambiente
// Em desenvolvimento, usa localhost. Em produção, configura AllowedOrigins no appsettings.
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirLocalhost",
        policy =>
        {
            if (allowedOrigins.Length > 0)
            {
                policy.WithOrigins(allowedOrigins)
                      .AllowAnyHeader()
                      .AllowAnyMethod()
                      .AllowCredentials();
            }
            else if (builder.Environment.IsDevelopment())
            {
                // Fallback para desenvolvimento local apenas
                policy.SetIsOriginAllowed(origin =>
                {
                    var uri = new Uri(origin);
                    return uri.Host == "localhost" || uri.Host == "127.0.0.1";
                })
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
            }
            // Em produção sem AllowedOrigins configurado: nenhuma origem é permitida.
        });
});

// 2. Configurar Entity Framework Core com PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection não configurada. Use variáveis de ambiente ou User Secrets.");

builder.Services.AddDbContext<ProvaOnDbContext>(options =>
    options.UseNpgsql(connectionString));

// 3. Registrar Repositories e Unit of Work
builder.Services.AddScoped<IProvaRepository, ProvaRepository>();
builder.Services.AddScoped<IAlunoRepository, AlunoRepository>();
builder.Services.AddScoped<IProfessorRepository, ProfessorRepository>();
builder.Services.AddScoped<IAdministrativoRepository, AdministrativoRepository>();
builder.Services.AddScoped<IPerguntaObjetivaRepository, PerguntaObjetivaRepository>();
builder.Services.AddScoped<IPerguntaRepository, PerguntaRepository>();
builder.Services.AddScoped<IAlunoRespostaObjetivaRepository, AlunoRespostaObjetivaRepository>();
builder.Services.AddScoped<IAlunoRespostaRepository, AlunoRespostaRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// 4. Registrar Services
builder.Services.AddScoped<ProvaService>();
builder.Services.AddScoped<AlunoService>();
builder.Services.AddScoped<ProfessorService>();
builder.Services.AddScoped<AdministrativoService>();
builder.Services.AddScoped<PerguntaObjetivaService>();
builder.Services.AddScoped<PerguntaService>();
builder.Services.AddScoped<AlunoRespostaObjetivaService>();
builder.Services.AddScoped<AlunoRespostaService>();
builder.Services.AddScoped<ICorrecaoService, CorrecaoService>();

// 5. Registrar Segurança e JWT
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException(
        "Jwt:Key não configurada. Use variáveis de ambiente ou User Secrets. Mínimo 32 caracteres.");

var key = System.Text.Encoding.ASCII.GetBytes(jwtKey);
builder.Services.AddAuthentication(x =>
{
    x.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    x.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    x.SaveToken = true;
    x.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = true,
        ValidAudience = builder.Configuration["Jwt:Audience"],
        ValidateLifetime = true
    };
});
builder.Services.AddScoped<ApiProvaOnline.Infrastructure.Security.TokenService>();

// 5.0 IP real do cliente atrás do proxy da hospedagem (Render, Railway).
// ForwardLimit = 1 usa só a última entrada do X-Forwarded-For, a que o proxy
// acrescenta; o que o cliente mandar antes dela é ignorado.
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
        | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// 5.1 Rate limiting nos endpoints sensíveis (login e entrada na prova)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Particionado por IP de origem: cada IP tem sua própria janela/contador.
    // Alunos atrás do mesmo IP da escola (NAT) dividem o contador.
    static string GetClientIp(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetClientIp(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // Por IP, e não por código de prova + IP: com o código na chave, cada código
    // chutado ganharia um contador novo e a força bruta de códigos ficaria sem limite.
    // O limite comporta uma turma inteira entrando pelo mesmo IP da escola.
    options.AddPolicy("entrar-prova", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetClientIp(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// 6. Validadores do FluentValidation, executados pelo ValidacaoFilter antes de cada action
builder.Services.AddValidatorsFromAssemblyContaining<Program>();


builder.Services.AddControllers(options =>
    {
        options.Filters.Add<ApiProvaOnline.Infrastructure.Validation.ValidacaoFilter>();
        // A API só fala JSON; assim o OpenAPI não lista text/plain e text/json.
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.ProducesAttribute("application/json"));
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Prova-On API",
        Version = "v1",
        Description = "API para Sistema de Provas Online - Prova-On",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact { Name = "Prova-On Team" }
    });
    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header usando o esquema Bearer. Exemplo: 'Bearer {token}'",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Contrato com o frontend: campos que não aceitam nulo saem como obrigatórios,
    // e os anuláveis saem com "nullable". O frontend gera os tipos a partir daqui
    // (ApiProvaOnline/openapi.json → frontend-next/src/lib/api/schema.d.ts).
    c.SupportNonNullableReferenceTypes();
    c.SchemaFilter<ApiProvaOnline.Infrastructure.OpenApi.CamposObrigatoriosSchemaFilter>();
});

var app = builder.Build();

// Primeiro do pipeline: o rate limit e o redirecionamento HTTPS dependem do IP e do esquema reais.
app.UseForwardedHeaders();

// Em Development: aplica as migrations e cria o primeiro administrador.
DevelopmentSeeder.Executar(app);

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HTTPS obrigatório em produção
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("PermitirLocalhost");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
}
// HostAbortedException é o encerramento normal do host pelo "dotnet ef" e não é falha.
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Falha crítica ao iniciar a API.");
    // Sem isso o processo saía com código 0 e a hospedagem não percebia a falha.
    Environment.ExitCode = 1;
}
finally
{
    Log.CloseAndFlush();
}

// Teste do hook pre-push do QA (branch de teste, será apagada).
