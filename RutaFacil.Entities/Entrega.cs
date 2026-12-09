using RutaFacil.Entities.Enums;

namespace RutaFacil.Entities
{
    /// <summary>
    /// Clase central del dominio: representa una entrega que RutaFácil debe realizar.
    /// </summary>
    public class Entrega
    {
        public int Id { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public string DireccionEntrega { get; set; } = string.Empty;
        public DateTime FechaRegistro { get; set; } = DateTime.Now;
        public DateTime? FechaEstimada { get; set; }
        public DateTime? FechaCompletada { get; set; }
        public EstadoEntrega Estado { get; set; } = EstadoEntrega.Pendiente;
        public PrioridadEntrega Prioridad { get; set; } = PrioridadEntrega.Media;

        public int ClienteId { get; set; }
        public Cliente? Cliente { get; set; }

        public List<HistorialEstado> Historial { get; set; } = new();

        // Comportamiento del objeto (propiedades de solo lectura: no se guardan en la base de datos)
        public string Codigo => $"ENT-{Id:0000}";

        public bool EstaCompletada => Estado == EstadoEntrega.Completada;

        public bool EstaAnulada => Estado == EstadoEntrega.Anulada;

        /// <summary>Una entrega activa aún puede editarse, avanzar de estado o anularse.</summary>
        public bool EstaActiva => Estado == EstadoEntrega.Pendiente || Estado == EstadoEntrega.EnProceso;

        public bool EstaAtrasada =>
            EstaActiva && FechaEstimada.HasValue && FechaEstimada.Value.Date < DateTime.Today;
    }
}
