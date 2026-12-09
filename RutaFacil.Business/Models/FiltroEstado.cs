namespace RutaFacil.Business.Models
{
    public enum FiltroEstado
    {
        Todas = 0,        // entregas activas y completadas (las anuladas se ven en su propia pestaña)
        Pendientes = 1,   // todo lo que aún no está completado ni anulado (Pendiente + En proceso)
        Completadas = 2,
        Anuladas = 3
    }
}
