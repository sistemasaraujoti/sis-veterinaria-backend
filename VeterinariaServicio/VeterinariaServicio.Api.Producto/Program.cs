using VeterinariaServicio.Producto.Aplicacion;
using VeterinariaServicio.Producto.Aplicacion.Interfaces;
using VeterinariaServicio.Producto.Infraestructura;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblyContaining<ConsultaCategoria>());

var cadenaConexion = builder.Configuration.GetConnectionString("ConexionDatabase")
    ?? throw new InvalidOperationException("Falta 'ConexionDatabase' en appsettings.json");

builder.Services.AddSingleton(new ConexionFactory(cadenaConexion));
builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
builder.Services.AddScoped<ITallaRepository, TallaRepository>();
builder.Services.AddScoped<IMaterialRepository, MaterialRepository>();
builder.Services.AddScoped<IColorRepository, ColorRepository>();
builder.Services.AddScoped<IProductoRepository, ProductoRepository>();
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IProveedorRepository, ProveedorRepository>();
builder.Services.AddScoped<IEmpresaRepository, EmpresaRepository>();
builder.Services.AddScoped<IComprobanteRepository, ComprobanteRepository>();
builder.Services.AddScoped<IComprobanteSerieRepository, ComprobanteSerieRepository>();
builder.Services.AddScoped<ITipoPagoRepository, TipoPagoRepository>();
builder.Services.AddScoped<IVentaRepository, VentaRepository>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<ISunatRepository, SunatRepository>();
builder.Services.AddScoped<ICajaRepository, CajaRepository>();
builder.Services.AddScoped<ICambioRepository, CambioRepository>();
builder.Services.AddScoped<IReporteRepository, ReporteRepository>();

var opcionesSunat = builder.Configuration.GetSection("Sunat").Get<SunatOpciones>() ?? new SunatOpciones();
builder.Services.AddSingleton(opcionesSunat);
builder.Services.AddSingleton<FirmadorXml>();
builder.Services.AddHttpClient<ISunatServicio, SunatServicio>(c => c.Timeout = TimeSpan.FromSeconds(60));

var app = builder.Build();

app.UseAuthorization();

app.MapControllers();

app.Run();