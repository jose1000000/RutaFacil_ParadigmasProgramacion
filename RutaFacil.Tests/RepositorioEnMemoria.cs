using System.Linq.Expressions;
using RutaFacil.Data.Repositories;
using RutaFacil.Entities;

namespace RutaFacil.Tests
{
    /// <summary>
    /// Repositorio falso que guarda todo en una lista. Permite probar las reglas del negocio
    /// sin necesitar SQL Server.
    /// </summary>
    public class RepositorioEnMemoria : IEntregaRepository
    {
        private readonly List<Entrega> _entregas = new();
        private readonly List<Cliente> _clientes = new();

        public IReadOnlyList<Entrega> Entregas => _entregas;
        public IReadOnlyList<Cliente> Clientes => _clientes;

        public Task<List<Entrega>> ObtenerAsync(Expression<Func<Entrega, bool>>? filtro = null)
        {
            IQueryable<Entrega> consulta = _entregas.AsQueryable();

            if (filtro != null)
            {
                consulta = consulta.Where(filtro);
            }

            return Task.FromResult(consulta.ToList());
        }

        public Task<Entrega?> ObtenerPorIdAsync(int id)
        {
            return Task.FromResult(_entregas.FirstOrDefault(e => e.Id == id));
        }

        public Task<Cliente?> BuscarClienteAsync(string nombre, string telefono)
        {
            var cliente = _clientes.FirstOrDefault(c =>
                string.Equals(c.Nombre, nombre, StringComparison.OrdinalIgnoreCase) && c.Telefono == telefono);
            return Task.FromResult(cliente);
        }

        public Task AgregarAsync(Entrega entrega)
        {
            entrega.Id = _entregas.Count + 1;

            if (entrega.Cliente != null && !_clientes.Contains(entrega.Cliente))
            {
                entrega.Cliente.Id = _clientes.Count + 1;
                _clientes.Add(entrega.Cliente);
            }

            _entregas.Add(entrega);
            return Task.CompletedTask;
        }

        public Task ActualizarAsync(Entrega entrega)
        {
            if (entrega.Cliente != null && !_clientes.Contains(entrega.Cliente))
            {
                entrega.Cliente.Id = _clientes.Count + 1;
                _clientes.Add(entrega.Cliente);
            }

            return Task.CompletedTask;
        }
    }
}
