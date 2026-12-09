using System.Linq.Expressions;
using RutaFacil.Entities;

namespace RutaFacil.Data.Repositories
{
    /// <summary>
    /// Contrato de acceso a datos. La capa de negocio solo conoce esta interfaz,
    /// nunca a Entity Framework ni a SQL Server directamente.
    /// </summary>
    public interface IEntregaRepository
    {
        Task<List<Entrega>> ObtenerAsync(Expression<Func<Entrega, bool>>? filtro = null);
        Task<Entrega?> ObtenerPorIdAsync(int id);
        Task<Cliente?> BuscarClienteAsync(string nombre, string telefono);
        Task AgregarAsync(Entrega entrega);
        Task ActualizarAsync(Entrega entrega);
    }
}
