var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// 1. Configurar CORS com múltiplas origens
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy",
        policy =>
        {
            policy.WithOrigins(
                "http://127.0.0.1:5500", // Para seu ambiente de desenvolvimento
                "https://provan-on.vercel.app" // Para o seu frontend em produção
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
            // .AllowCredentials(); // Se não estiver usando cookies ou credenciais, pode ser removido
        });
});

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
// Swagger só em desenvolvimento: a API ainda não tem autenticação, e o Swagger
// público entrega o mapa de todos os endpoints. Para ligar em outro ambiente,
// defina a variável de ambiente Swagger__Habilitado=true.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Habilitado"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// 2. Ativar CORS com a política correta
app.UseCors("CorsPolicy");

app.UseAuthorization();

app.MapControllers();

app.Run();
