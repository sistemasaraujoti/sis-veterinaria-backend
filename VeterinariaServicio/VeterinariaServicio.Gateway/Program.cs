var builder = WebApplication.CreateBuilder(args);

// YARP: reverse proxy configurado desde appsettings.json ("ReverseProxy").
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddHealthChecks();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontAngular", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("FrontAngular");

app.MapHealthChecks("/health");
app.MapReverseProxy();

app.Run();
