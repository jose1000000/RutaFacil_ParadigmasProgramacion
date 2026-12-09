using Microsoft.AspNetCore.Mvc;
using RutaFacil.Business.Exceptions;
using RutaFacil.Business.Interfaces;
using RutaFacil.Business.Models;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;
using RutaFacil.Web.Helpers;
using RutaFacil.Web.ViewModels;

namespace RutaFacil.Web.Controllers
{
    public class EntregasController : Controller
    {
        private const int TamanoPagina = 8;

        private readonly IEntregaService _servicio;

        public EntregasController(IEntregaService servicio)
        {
            _servicio = servicio;
        }

        // GET /Entregas?estado=Pendientes&prioridad=Alta&q=pinos&pagina=2
        public async Task<IActionResult> Index(
            FiltroEstado estado = FiltroEstado.Todas,
            PrioridadEntrega? prioridad = null,
            string? q = null,
            int pagina = 1)
        {
            var resumen = await _servicio.ObtenerResumenAsync();
            var resultado = await _servicio.ListarPaginadoAsync(estado, prioridad, q, pagina, TamanoPagina);

            var modelo = new ListaEntregasViewModel
            {
                Entregas = resultado.Items.ToList(),
                Estado = estado,
                Prioridad = prioridad,
                Busqueda = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
                Pagina = resultado.Pagina,
                TotalPaginas = resultado.TotalPaginas,
                TotalElementos = resultado.TotalElementos,
                TamanoPagina = resultado.TamanoPagina,
                TotalTodas = resumen.Total,
                TotalPendientes = resumen.Pendientes + resumen.EnProceso,
                TotalCompletadas = resumen.Completadas,
                TotalAnuladas = resumen.Anuladas
            };

            return View(modelo);
        }

        // GET /Entregas/Detalle/5
        public async Task<IActionResult> Detalle(int id)
        {
            var entrega = await _servicio.ObtenerPorIdAsync(id);

            if (entrega == null)
            {
                TempData["Error"] = "La entrega indicada no existe.";
                return RedirectToAction(nameof(Index));
            }

            return View(entrega);
        }

        [HttpGet]
        public IActionResult Crear()
        {
            return View(new EntregaFormViewModel { FechaEstimada = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(EntregaFormViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            try
            {
                var creada = await _servicio.RegistrarAsync(ConvertirAEntrega(modelo));
                TempData["Ok"] = $"Entrega {creada.Codigo} registrada correctamente.";
                return RedirectToAction(nameof(Index), new { estado = FiltroEstado.Pendientes });
            }
            catch (ReglaNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(modelo);
            }
        }

        // GET /Entregas/Editar/5
        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var entrega = await _servicio.ObtenerPorIdAsync(id);

            if (entrega == null)
            {
                TempData["Error"] = "La entrega indicada no existe.";
                return RedirectToAction(nameof(Index));
            }

            if (!entrega.EstaActiva)
            {
                TempData["Error"] = $"La entrega {entrega.Codigo} está {entrega.Estado.Nombre()} y ya no puede editarse.";
                return RedirectToAction(nameof(Detalle), new { id });
            }

            var modelo = new EditarEntregaViewModel
            {
                Id = entrega.Id,
                ClienteNombre = entrega.Cliente?.Nombre ?? string.Empty,
                ClienteTelefono = entrega.Cliente?.Telefono ?? string.Empty,
                Descripcion = entrega.Descripcion,
                DireccionEntrega = entrega.DireccionEntrega,
                FechaEstimada = entrega.FechaEstimada,
                Prioridad = entrega.Prioridad
            };

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, EditarEntregaViewModel modelo)
        {
            modelo.Id = id;

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            try
            {
                var entrega = await _servicio.EditarAsync(id, ConvertirAEntrega(modelo));
                TempData["Ok"] = $"Entrega {entrega.Codigo} actualizada correctamente.";
                return RedirectToAction(nameof(Detalle), new { id });
            }
            catch (ReglaNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(modelo);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, EstadoEntrega nuevoEstado, string? retorno)
        {
            try
            {
                await _servicio.CambiarEstadoAsync(id, nuevoEstado);

                var entrega = await _servicio.ObtenerPorIdAsync(id);
                var codigo = entrega?.Codigo ?? "La entrega";
                TempData["Ok"] = nuevoEstado == EstadoEntrega.Completada
                    ? $"{codigo} marcada como entregada."
                    : $"{codigo} salió a ruta.";
            }
            catch (ReglaNegocioException ex)
            {
                TempData["Error"] = ex.Message;
            }

            if (!string.IsNullOrEmpty(retorno) && Url.IsLocalUrl(retorno))
            {
                return LocalRedirect(retorno);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Anular(int id, string? motivo)
        {
            try
            {
                await _servicio.AnularAsync(id, motivo);
                TempData["Ok"] = $"Entrega ENT-{id:0000} anulada. Quedó registrada en el historial.";
            }
            catch (ReglaNegocioException ex)
            {
                TempData["Error"] = ex.Message;
            }

            return RedirectToAction(nameof(Detalle), new { id });
        }

        private static Entrega ConvertirAEntrega(EntregaFormViewModel modelo)
        {
            return new Entrega
            {
                Descripcion = modelo.Descripcion,
                DireccionEntrega = modelo.DireccionEntrega,
                FechaEstimada = modelo.FechaEstimada,
                Prioridad = modelo.Prioridad,
                Cliente = new Cliente
                {
                    Nombre = modelo.ClienteNombre,
                    Telefono = modelo.ClienteTelefono
                }
            };
        }
    }
}
