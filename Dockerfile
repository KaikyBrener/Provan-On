# Imagem da API (ASP.NET Core 8). O frontend (frontend-next) é publicado à parte.
# Variáveis obrigatórias no ambiente de produção:
#   ConnectionStrings__DefaultConnection, Jwt__Key, AllowedOrigins__0
# A imagem escuta na porta 8080 (padrão das imagens .NET 8).

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restaura só o projeto da API: a solução também inclui o projeto de testes.
COPY ApiProvaOnline/nuget.config ApiProvaOnline/
COPY ApiProvaOnline/ApiProvaOnline/ApiProvaOnline.csproj ApiProvaOnline/ApiProvaOnline/
RUN dotnet restore ApiProvaOnline/ApiProvaOnline/ApiProvaOnline.csproj

COPY ApiProvaOnline/ApiProvaOnline/ ApiProvaOnline/ApiProvaOnline/
RUN dotnet publish ApiProvaOnline/ApiProvaOnline/ApiProvaOnline.csproj -c Release -o /app/out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/out .
EXPOSE 8080
ENTRYPOINT ["dotnet", "ApiProvaOnline.dll"]
