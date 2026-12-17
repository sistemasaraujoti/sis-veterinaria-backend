# Fase base: runtime para producción / ejecución final
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

# Fase de compilación: incluye el SDK completo
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copiamos primero solo los .csproj de los 4 proyectos (mejor cache de capas Docker)
COPY ["VeterinariaServicio.Api.Usuario/VeterinariaServicio.Api.Usuario.csproj", "VeterinariaServicio.Api.Usuario/"]
COPY ["VeterinariaServicio.Usuario.Aplicacion/VeterinariaServicio.Usuario.Aplicacion.csproj", "VeterinariaServicio.Usuario.Aplicacion/"]
COPY ["VeterinariaServicio.Usuario.Infraestructura/VeterinariaServicio.Usuario.Infraestructura.csproj", "VeterinariaServicio.Usuario.Infraestructura/"]
COPY ["VeterinariaServicio.Usuario.Dominio/VeterinariaServicio.Usuario.Dominio.csproj", "VeterinariaServicio.Usuario.Dominio/"]
RUN dotnet restore "./VeterinariaServicio.Api.Usuario/VeterinariaServicio.Api.Usuario.csproj"

# Recién ahora copiamos el resto del código fuente
COPY . .
WORKDIR "/src/VeterinariaServicio.Api.Usuario"
RUN dotnet build "./VeterinariaServicio.Api.Usuario.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Fase de publicación
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./VeterinariaServicio.Api.Usuario.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Fase final: imagen liviana de runtime + binarios publicados
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "VeterinariaServicio.Api.Usuario.dll"]
