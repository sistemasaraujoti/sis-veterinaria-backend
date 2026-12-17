using VeterinariaServicio.Usuario.Aplicacion;
using VeterinariaServicio.Usuario.Aplicacion.Interfaces;
using VeterinariaServicio.Usuario.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<Login>());

var cadenaConexion = builder.Configuration.GetConnectionString("ConexionDatabase")
    ?? throw new InvalidOperationException("Falta 'ConexionDatabase' en appsettings.json");

builder.Services.AddSingleton(new ConexionFactory(cadenaConexion));
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IMenuRepository, MenuRepository>();
builder.Services.AddScoped<IPermisosRepository, PermisosRepository>();

var app = builder.Build();

app.UseAuthorization();

app.MapControllers();

app.Run();