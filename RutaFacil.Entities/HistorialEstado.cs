using RutaFacil.Entities.Enums;

namespace RutaFacil.Entities
{
    /// <summary>
    /// Un movimiento en la vida de una entrega: su registro, un cambio de estado,
    /// una anulación (la nota guarda el motivo) o una edición de datos.
    /// </summary>
    public class HistorialEstado
    {
        public int Id { get; set; }

        public int EntregaId { get; set; }
        public Entrega? Entrega { get; set; }

        public EstadoEntrega? EstadoAnterior { get; set; }
        public EstadoEntrega EstadoNuevo { get; set; }

        public DateTime Fecha { get; set; } = DateTime.Now;
        public string? Nota { get; set; }

        // Solo lectura: no se guardan en la base de datos
        public bool EsRegistro => EstadoAnterior == null;
        public bool EsEdicion => EstadoAnterior.HasValue && EstadoAnterior.Value == EstadoNuevo;
    }
}
