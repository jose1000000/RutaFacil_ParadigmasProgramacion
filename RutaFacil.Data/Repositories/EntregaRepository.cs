using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RutaFacil.Entities;

namespace RutaFacil.Data.Repositories
{
    public class EntregaRepository : IEntregaRepository
    {
        private readonly RutaFacilDbContext _contexto;

        public EntregaRepository(RutaFacilDbContext contexto)
        {
            _contexto = contexto;
        }

        public async Task<List<Entrega>> ObtenerAsync(Expression<Func<Entrega, bool>>? filtro = null)
        {
            IQueryable<Entrega> consulta = _contexto.Entregas
                .AsNoTracking()
                .Include(e => e.Cliente);

            if (filtro != null)
            {
                consulta = consulta.Where(filtro);
            }

            return await consulta.ToListAsync();
        }

        /// <summary>
        /// Devuelve la entrega con su cliente y su historial (con seguimiento de cambios,
        /// para poder modificarla y guardar).
        /// </summary>
        public async Task<Entrega?> ObtenerPorIdAsync(int id)
        {
            return await _contexto.Entregas
                .Include(e => e.Cliente)
                .Include(e => e.Historial)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Cliente?> BuscarClienteAsync(string nombre, string telefono)
        {
            return await _contexto.Clientes
                .FirstOrDefaultAsync(c => c.Nombre == nombre && c.Telefono == telefono);
        }

        public async Task AgregarAsync(Entrega entrega)
        {
            await _contexto.Entregas.AddAsync(entrega);
            await _contexto.SaveChangesAsync();
        }

        public async Task ActualizarAsync(Entrega entrega)
        {
            // Si la entrega viene de ObtenerPorIdAsync ya está en seguimiento: basta con guardar.
            if (_contexto.Entry(entrega).State == EntityState.Detached)
            {
                _contexto.Entregas.Update(entrega);
            }

            await _contexto.SaveChangesAsync();
        }
    }
}
