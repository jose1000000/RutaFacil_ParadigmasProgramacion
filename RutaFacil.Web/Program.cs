using Microsoft.EntityFrameworkCore;
using RutaFacil.Business.Interfaces;
using RutaFacil.Business.Services;
using RutaFacil.Data;
using RutaFacil.Data.Repositories;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Base de datos (SQL Server)
builder.Services.AddDbContext<RutaFacilDbContext>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("RutaFacilDb")));

// Inyección de dependencias: cada capa recibe la interfaz de la capa inferior
builder.Services.AddScoped<IEntregaRepository, EntregaRepository>();
builder.Services.AddScoped<IEntregaService, EntregaService>();

var app = builder.Build();

// Crear la base de datos (si no existe) y cargar datos de ejemplo
using (var alcance = app.Services.CreateScope())
{
    try
    {
        var contexto = alcance.ServiceProvider.GetRequiredService<RutaFacilDbContext>();
        await DbInicializador.InicializarAsync(contexto);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex,
            "No se pudo conectar o crear la base de datos. Revise la cadena de conexión 'RutaFacilDb' en appsettings.json.");
        throw;
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
