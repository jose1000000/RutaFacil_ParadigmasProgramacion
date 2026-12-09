namespace RutaFacil.Business.Models
{
    /// <summary>
    /// Cifras que se muestran en el resumen del día. Las entregas anuladas no cuentan en el total.
    /// </summary>
    public class ResumenEntregas
    {
        public int Total { get; init; }
        public int Pendientes { get; init; }
        public int EnProceso { get; init; }
        public int Completadas { get; init; }
        public int Anuladas { get; init; }
        public int CompletadasHoy { get; init; }
        public int Atrasadas { get; init; }
        public int AltaPrioridadSinCompletar { get; init; }
        public int ProgramadasHoy { get; init; }
        public int ProgramadasHoyCompletadas { get; init; }

        public int PorcentajeAvanceHoy =>
            ProgramadasHoy == 0
                ? 0
                : (int)Math.Round(ProgramadasHoyCompletadas * 100.0 / ProgramadasHoy);
    }
}
