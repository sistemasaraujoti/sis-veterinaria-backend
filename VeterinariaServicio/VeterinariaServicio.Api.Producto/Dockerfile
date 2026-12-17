# Fase base: runtime para producción / ejecución final
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

# Fase de compilación: incluye el SDK completo
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copiamos primero solo los .csproj de los 4 proyectos (mejor cache de capas Docker)
COPY ["VeterinariaServicio.Api.Producto/VeterinariaServicio.Api.Producto.csproj", "VeterinariaServicio.Api.Producto/"]
COPY ["VeterinariaServicio.Producto.Aplicacion/VeterinariaServicio.Producto.Aplicacion.csproj", "VeterinariaServicio.Producto.Aplicacion/"]
COPY ["VeterinariaServicio.Producto.Infraestructura/VeterinariaServicio.Producto.Infraestructura.csproj", "VeterinariaServicio.Producto.Infraestructura/"]
COPY ["VeterinariaServicio.Producto.Dominio/VeterinariaServicio.Producto.Dominio.csproj", "VeterinariaServicio.Producto.Dominio/"]
RUN dotnet restore "./VeterinariaServicio.Api.Producto/VeterinariaServicio.Api.Producto.csproj"

# Recién ahora copiamos el resto del código fuente
COPY . .
WORKDIR "/src/VeterinariaServicio.Api.Producto"
RUN dotnet build "./VeterinariaServicio.Api.Producto.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Fase de publicación
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./VeterinariaServicio.Api.Producto.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Fase final: imagen liviana de runtime + binarios publicados
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "VeterinariaServicio.Api.Producto.dll"]
