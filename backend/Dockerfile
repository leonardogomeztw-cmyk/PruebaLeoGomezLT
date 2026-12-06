# syntax=docker/dockerfile:1
# Contexto de build: la carpeta /backend  (docker build -t provider-api ./backend)

# ---------- Etapa 1: compilar y publicar ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Se copian primero SOLO los .csproj y se restaura: mientras no cambien las dependencias,
# Docker reutiliza esta capa en caché y los builds posteriores son mucho más rápidos.
# (COPY con comodines aplanaría las carpetas, por eso cada archivo se copia explícitamente.)
COPY src/ProviderOptimizer.Domain/ProviderOptimizer.Domain.csproj                   src/ProviderOptimizer.Domain/
COPY src/ProviderOptimizer.Application/ProviderOptimizer.Application.csproj         src/ProviderOptimizer.Application/
COPY src/ProviderOptimizer.Infrastructure/ProviderOptimizer.Infrastructure.csproj   src/ProviderOptimizer.Infrastructure/
COPY src/ProviderOptimizer.Api/ProviderOptimizer.Api.csproj                         src/ProviderOptimizer.Api/
RUN dotnet restore src/ProviderOptimizer.Api/ProviderOptimizer.Api.csproj

# Ahora sí el código fuente (bin/ y obj/ se excluyen en .dockerignore).
COPY src/ src/
RUN dotnet publish src/ProviderOptimizer.Api/ProviderOptimizer.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Etapa 2: imagen final (solo runtime, mucho más liviana) ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# Las imágenes de .NET 8 incluyen el usuario no-root 'app' ($APP_UID): no se ejecuta como root.
USER $APP_UID
ENTRYPOINT ["dotnet", "ProviderOptimizer.Api.dll"]
