using RutaFacil.Business.Models;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;

namespace RutaFacil.Business.Interfaces
{
    public interface IEntregaService
    {
        // Consultas
        Task<List<Entrega>> ListarAsync(
            FiltroEstado estado = FiltroEstado.Todas,
            PrioridadEntrega? prioridad = null,
            string? busqueda = null);

        Task<ResultadoPaginado<Entrega>> ListarPaginadoAsync(
            FiltroEstado estado = FiltroEstado.Todas,
            PrioridadEntrega? prioridad = null,
            string? busqueda = null,
            int pagina = 1,
            int tamanoPagina = 8);

        Task<List<Entrega>> ObtenerDelDiaAsync();
        Task<Entrega?> ObtenerPorIdAsync(int id);
        Task<ResumenEntregas> ObtenerResumenAsync();

        // Operaciones
        Task<Entrega> RegistrarAsync(Entrega entrega);
        Task<Entrega> EditarAsync(int id, Entrega datos);
        Task CambiarEstadoAsync(int id, EstadoEntrega nuevoEstado);
        Task AnularAsync(int id, string? motivo);
    }
}
