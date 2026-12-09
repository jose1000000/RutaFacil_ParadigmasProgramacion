using RutaFacil.Business.Models;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;

namespace RutaFacil.Web.ViewModels
{
    public class ListaEntregasViewModel
    {
        public List<Entrega> Entregas { get; set; } = new();

        // Filtros activos
        public FiltroEstado Estado { get; set; } = FiltroEstado.Todas;
        public PrioridadEntrega? Prioridad { get; set; }
        public string? Busqueda { get; set; }

        // Paginación
        public int Pagina { get; set; } = 1;
        public int TotalPaginas { get; set; } = 1;
        public int TotalElementos { get; set; }
        public int TamanoPagina { get; set; } = 8;

        // Contadores de las pestañas
        public int TotalTodas { get; set; }
        public int TotalPendientes { get; set; }
        public int TotalCompletadas { get; set; }
        public int TotalAnuladas { get; set; }
    }
}
