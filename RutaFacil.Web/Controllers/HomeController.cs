using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RutaFacil.Business.Interfaces;
using RutaFacil.Business.Models;
using RutaFacil.Entities.Enums;
using RutaFacil.Web.Models;
using RutaFacil.Web.ViewModels;

namespace RutaFacil.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IEntregaService _servicio;

        public HomeController(IEntregaService servicio)
        {
            _servicio = servicio;
        }

        public async Task<IActionResult> Index()
        {
            var urgentes = await _servicio.ListarAsync(FiltroEstado.Pendientes, PrioridadEntrega.Alta);

            var modelo = new DashboardViewModel
            {
                Resumen = await _servicio.ObtenerResumenAsync(),
                DelDia = await _servicio.ObtenerDelDiaAsync(),
                Urgentes = urgentes.Take(4).ToList()
            };

            return View(modelo);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
