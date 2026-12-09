namespace RutaFacil.Business.Models
{
    /// <summary>
    /// Una página de resultados junto con los datos necesarios para mostrar la paginación.
    /// </summary>
    public class ResultadoPaginado<T>
    {
        public IReadOnlyList<T> Items { get; init; } = new List<T>();
        public int Pagina { get; init; } = 1;
        public int TamanoPagina { get; init; } = 8;
        public int TotalElementos { get; init; }

        public int TotalPaginas =>
            TotalElementos == 0 ? 1 : (int)Math.Ceiling(TotalElementos / (double)TamanoPagina);

        public bool TienePrevia => Pagina > 1;
        public bool TieneSiguiente => Pagina < TotalPaginas;
    }
}
