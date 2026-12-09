using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using RutaFacil.Business.Exceptions;
using RutaFacil.Business.Interfaces;
using RutaFacil.Business.Models;
using RutaFacil.Data.Repositories;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;

namespace RutaFacil.Business.Services
{
    /// <summary>
    /// Aquí viven las reglas del negocio: qué datos son válidos, qué cambios de estado se permiten
    /// y qué queda registrado en el historial de cada entrega.
    /// </summary>
    public class EntregaService : IEntregaService
    {
        private readonly IEntregaRepository _repositorio;

        public EntregaService(IEntregaRepository repositorio)
        {
            _repositorio = repositorio;
        }

        // =====================================================================
        //  Consultas
        // =====================================================================

        public async Task<List<Entrega>> ListarAsync(
            FiltroEstado estado = FiltroEstado.Todas,
            PrioridadEntrega? prioridad = null,
            string? busqueda = null)
        {
            var hayBusqueda = !string.IsNullOrWhiteSpace(busqueda);
            List<Entrega> entregas;

            switch (estado)
            {
                case FiltroEstado.Pendientes:
                    entregas = await _repositorio.ObtenerAsync(
                        e => e.Estado == EstadoEntrega.Pendiente || e.Estado == EstadoEntrega.EnProceso);
                    break;

                case FiltroEstado.Completadas:
                    entregas = await _repositorio.ObtenerAsync(e => e.Estado == EstadoEntrega.Completada);
                    break;

                case FiltroEstado.Anuladas:
                    entregas = await _repositorio.ObtenerAsync(e => e.Estado == EstadoEntrega.Anulada);
                    break;

                default:
                    // «Todas» oculta las anuladas, salvo que se esté buscando algo puntual:
                    // así una entrega anulada siempre se puede encontrar por su código o cliente.
                    entregas = hayBusqueda
                        ? await _repositorio.ObtenerAsync()
                        : await _repositorio.ObtenerAsync(e => e.Estado != EstadoEntrega.Anulada);
                    break;
            }

            if (prioridad.HasValue)
            {
                entregas = entregas.Where(e => e.Prioridad == prioridad.Value).ToList();
            }

            if (hayBusqueda)
            {
                var texto = Normalizar(busqueda);
                entregas = entregas.Where(e => Coincide(e, texto)).ToList();
            }

            if (estado == FiltroEstado.Completadas)
            {
                // Lo más reciente primero
                return entregas.OrderByDescending(e => e.FechaCompletada).ToList();
            }

            if (estado == FiltroEstado.Anuladas)
            {
                return entregas.OrderByDescending(e => e.FechaRegistro).ToList();
            }

            // Lo que falta por hacer primero; dentro de eso: prioridad, fecha estimada y orden de llegada.
            // Después van las completadas y, al final, las anuladas.
            return entregas
                .OrderBy(e => Rango(e))
                .ThenBy(e => e.Prioridad)
                .ThenBy(e => e.FechaEstimada ?? DateTime.MaxValue)
                .ThenBy(e => e.FechaRegistro)
                .ToList();
        }

        public async Task<ResultadoPaginado<Entrega>> ListarPaginadoAsync(
            FiltroEstado estado = FiltroEstado.Todas,
            PrioridadEntrega? prioridad = null,
            string? busqueda = null,
            int pagina = 1,
            int tamanoPagina = 8)
        {
            if (tamanoPagina < 1)
            {
                tamanoPagina = 8;
            }

            var todas = await ListarAsync(estado, prioridad, busqueda);
            var total = todas.Count;
            var totalPaginas = total == 0 ? 1 : (int)Math.Ceiling(total / (double)tamanoPagina);

            // Si piden una página que no existe, se muestra la más cercana
            if (pagina < 1) pagina = 1;
            if (pagina > totalPaginas) pagina = totalPaginas;

            return new ResultadoPaginado<Entrega>
            {
                Items = todas.Skip((pagina - 1) * tamanoPagina).Take(tamanoPagina).ToList(),
                Pagina = pagina,
                TamanoPagina = tamanoPagina,
                TotalElementos = total
            };
        }

        public async Task<List<Entrega>> ObtenerDelDiaAsync()
        {
            var hoy = DateTime.Today;
            var manana = hoy.AddDays(1);

            var entregas = await _repositorio.ObtenerAsync(
                e => e.FechaEstimada >= hoy && e.FechaEstimada < manana && e.Estado != EstadoEntrega.Anulada);

            return entregas
                .OrderBy(e => e.Prioridad)
                .ThenBy(e => e.Id)
                .ToList();
        }

        public async Task<Entrega?> ObtenerPorIdAsync(int id)
        {
            return await _repositorio.ObtenerPorIdAsync(id);
        }

        public async Task<ResumenEntregas> ObtenerResumenAsync()
        {
            var todas = await _repositorio.ObtenerAsync();
            var hoy = DateTime.Today;

            var vigentes = todas.Where(e => e.Estado != EstadoEntrega.Anulada).ToList();

            var delDia = vigentes
                .Where(e => e.FechaEstimada.HasValue && e.FechaEstimada.Value.Date == hoy)
                .ToList();

            return new ResumenEntregas
            {
                Total = vigentes.Count,
                Pendientes = vigentes.Count(e => e.Estado == EstadoEntrega.Pendiente),
                EnProceso = vigentes.Count(e => e.Estado == EstadoEntrega.EnProceso),
                Completadas = vigentes.Count(e => e.Estado == EstadoEntrega.Completada),
                Anuladas = todas.Count(e => e.Estado == EstadoEntrega.Anulada),
                CompletadasHoy = vigentes.Count(e => e.FechaCompletada.HasValue && e.FechaCompletada.Value.Date == hoy),
                Atrasadas = vigentes.Count(e => e.EstaAtrasada),
                AltaPrioridadSinCompletar = vigentes.Count(e => e.EstaActiva && e.Prioridad == PrioridadEntrega.Alta),
                ProgramadasHoy = delDia.Count,
                ProgramadasHoyCompletadas = delDia.Count(e => e.EstaCompletada)
            };
        }

        // =====================================================================
        //  Operaciones
        // =====================================================================

        public async Task<Entrega> RegistrarAsync(Entrega entrega)
        {
            Validar(entrega, validarFechaNoPasada: true);

            var nombre = entrega.Cliente!.Nombre.Trim();
            var telefono = entrega.Cliente.Telefono.Trim();

            // Si el cliente ya existe se reutiliza; si no, se crea uno nuevo.
            var cliente = await _repositorio.BuscarClienteAsync(nombre, telefono)
                          ?? new Cliente { Nombre = nombre, Telefono = telefono };

            entrega.Cliente = cliente;
            entrega.Descripcion = entrega.Descripcion.Trim();
            entrega.DireccionEntrega = entrega.DireccionEntrega.Trim();
            entrega.Estado = EstadoEntrega.Pendiente;
            entrega.FechaRegistro = DateTime.Now;
            entrega.FechaCompletada = null;

            entrega.Historial.Add(new HistorialEstado
            {
                EstadoAnterior = null,
                EstadoNuevo = EstadoEntrega.Pendiente,
                Fecha = entrega.FechaRegistro
            });

            await _repositorio.AgregarAsync(entrega);
            return entrega;
        }

        public async Task<Entrega> EditarAsync(int id, Entrega datos)
        {
            var entrega = await _repositorio.ObtenerPorIdAsync(id)
                          ?? throw new ReglaNegocioException("La entrega indicada no existe.");

            if (!entrega.EstaActiva)
            {
                throw new ReglaNegocioException(
                    $"La entrega {entrega.Codigo} está {NombreEstado(entrega.Estado)} y ya no puede editarse.");
            }

            // La fecha solo se exige "de hoy en adelante" si se está cambiando.
            // Así una entrega atrasada puede corregirse sin tener que cambiar su fecha.
            var fechaCambia = !(datos.FechaEstimada.HasValue
                                && entrega.FechaEstimada.HasValue
                                && datos.FechaEstimada.Value.Date == entrega.FechaEstimada.Value.Date);

            Validar(datos, validarFechaNoPasada: fechaCambia);

            var nombre = datos.Cliente!.Nombre.Trim();
            var telefono = datos.Cliente.Telefono.Trim();
            var descripcion = datos.Descripcion.Trim();
            var direccion = datos.DireccionEntrega.Trim();

            var cambios = new List<string>();

            var clienteCambia = entrega.Cliente == null
                                || !string.Equals(entrega.Cliente.Nombre, nombre, StringComparison.OrdinalIgnoreCase)
                                || entrega.Cliente.Telefono != telefono;

            if (clienteCambia) cambios.Add("cliente");
            if (descripcion != entrega.Descripcion) cambios.Add("descripción");
            if (direccion != entrega.DireccionEntrega) cambios.Add("dirección");
            if (fechaCambia)
            {
                cambios.Add($"fecha estimada ({FormatoFecha(entrega.FechaEstimada)} → {FormatoFecha(datos.FechaEstimada)})");
            }
            if (datos.Prioridad != entrega.Prioridad)
            {
                cambios.Add($"prioridad ({NombrePrioridad(entrega.Prioridad)} → {NombrePrioridad(datos.Prioridad)})");
            }

            if (cambios.Count == 0)
            {
                throw new ReglaNegocioException("No se detectaron cambios para guardar.");
            }

            if (clienteCambia)
            {
                // Se asigna otro cliente a esta entrega; las demás entregas del cliente anterior no cambian.
                var cliente = await _repositorio.BuscarClienteAsync(nombre, telefono)
                              ?? new Cliente { Nombre = nombre, Telefono = telefono };

                entrega.Cliente = cliente;
                if (cliente.Id != 0)
                {
                    entrega.ClienteId = cliente.Id;
                }
            }

            entrega.Descripcion = descripcion;
            entrega.DireccionEntrega = direccion;
            entrega.FechaEstimada = datos.FechaEstimada;
            entrega.Prioridad = datos.Prioridad;

            entrega.Historial.Add(new HistorialEstado
            {
                EstadoAnterior = entrega.Estado,
                EstadoNuevo = entrega.Estado,
                Fecha = DateTime.Now,
                Nota = "Se modificó: " + string.Join(", ", cambios) + "."
            });

            await _repositorio.ActualizarAsync(entrega);
            return entrega;
        }

        public async Task CambiarEstadoAsync(int id, EstadoEntrega nuevoEstado)
        {
            if (!Enum.IsDefined(typeof(EstadoEntrega), nuevoEstado))
            {
                throw new ReglaNegocioException("El estado indicado no es válido.");
            }

            if (nuevoEstado == EstadoEntrega.Anulada)
            {
                throw new ReglaNegocioException("Para anular una entrega use la opción «Anular», que solicita el motivo.");
            }

            var entrega = await _repositorio.ObtenerPorIdAsync(id)
                          ?? throw new ReglaNegocioException("La entrega indicada no existe.");

            if (entrega.Estado == EstadoEntrega.Anulada)
            {
                throw new ReglaNegocioException(
                    $"La entrega {entrega.Codigo} fue anulada y no puede cambiar de estado.");
            }

            if (entrega.Estado == EstadoEntrega.Completada)
            {
                throw new ReglaNegocioException(
                    $"La entrega {entrega.Codigo} ya fue completada y no puede cambiar de estado.");
            }

            if (nuevoEstado == entrega.Estado)
            {
                throw new ReglaNegocioException(
                    $"La entrega {entrega.Codigo} ya se encuentra en estado {NombreEstado(nuevoEstado)}.");
            }

            if (nuevoEstado < entrega.Estado)
            {
                throw new ReglaNegocioException(
                    $"La entrega {entrega.Codigo} no puede devolverse al estado {NombreEstado(nuevoEstado)}.");
            }

            var anterior = entrega.Estado;
            entrega.Estado = nuevoEstado;

            if (nuevoEstado == EstadoEntrega.Completada)
            {
                entrega.FechaCompletada = DateTime.Now;
            }

            entrega.Historial.Add(new HistorialEstado
            {
                EstadoAnterior = anterior,
                EstadoNuevo = nuevoEstado,
                Fecha = DateTime.Now
            });

            await _repositorio.ActualizarAsync(entrega);
        }

        public async Task AnularAsync(int id, string? motivo)
        {
            var entrega = await _repositorio.ObtenerPorIdAsync(id)
                          ?? throw new ReglaNegocioException("La entrega indicada no existe.");

            if (entrega.Estado == EstadoEntrega.Completada)
            {
                throw new ReglaNegocioException(
                    $"La entrega {entrega.Codigo} ya fue completada y no puede anularse.");
            }

            if (entrega.Estado == EstadoEntrega.Anulada)
            {
                throw new ReglaNegocioException($"La entrega {entrega.Codigo} ya está anulada.");
            }

            if (string.IsNullOrWhiteSpace(motivo))
            {
                throw new ReglaNegocioException("Debe indicar el motivo de la anulación.");
            }

            var motivoLimpio = motivo.Trim();

            if (motivoLimpio.Length > 200)
            {
                throw new ReglaNegocioException("El motivo no puede superar los 200 caracteres.");
            }

            var anterior = entrega.Estado;
            entrega.Estado = EstadoEntrega.Anulada;

            entrega.Historial.Add(new HistorialEstado
            {
                EstadoAnterior = anterior,
                EstadoNuevo = EstadoEntrega.Anulada,
                Fecha = DateTime.Now,
                Nota = motivoLimpio
            });

            await _repositorio.ActualizarAsync(entrega);
        }

        // =====================================================================
        //  Reglas de validación
        // =====================================================================

        private static void Validar(Entrega entrega, bool validarFechaNoPasada)
        {
            if (entrega == null)
            {
                throw new ReglaNegocioException("No se recibió la información de la entrega.");
            }

            var cliente = entrega.Cliente;

            if (cliente == null || string.IsNullOrWhiteSpace(cliente.Nombre))
            {
                throw new ReglaNegocioException("Debe indicar el nombre del cliente.");
            }

            if (cliente.Nombre.Trim().Length > 100)
            {
                throw new ReglaNegocioException("El nombre del cliente no puede superar los 100 caracteres.");
            }

            if (!TelefonoValido(cliente.Telefono))
            {
                throw new ReglaNegocioException(
                    "El teléfono debe tener al menos 8 dígitos y solo puede incluir números, espacios, guiones, paréntesis o el signo +.");
            }

            if (string.IsNullOrWhiteSpace(entrega.Descripcion))
            {
                throw new ReglaNegocioException("Debe describir qué se va a entregar.");
            }

            if (entrega.Descripcion.Trim().Length > 200)
            {
                throw new ReglaNegocioException("La descripción no puede superar los 200 caracteres.");
            }

            if (string.IsNullOrWhiteSpace(entrega.DireccionEntrega))
            {
                throw new ReglaNegocioException("Debe indicar la dirección de entrega.");
            }

            if (entrega.DireccionEntrega.Trim().Length > 250)
            {
                throw new ReglaNegocioException("La dirección no puede superar los 250 caracteres.");
            }

            if (!Enum.IsDefined(typeof(PrioridadEntrega), entrega.Prioridad))
            {
                throw new ReglaNegocioException("La prioridad indicada no es válida.");
            }

            if (!entrega.FechaEstimada.HasValue)
            {
                throw new ReglaNegocioException("Debe indicar la fecha estimada de entrega.");
            }

            if (validarFechaNoPasada && entrega.FechaEstimada.Value.Date < DateTime.Today)
            {
                throw new ReglaNegocioException("La fecha estimada no puede ser anterior a hoy.");
            }
        }

        private static bool TelefonoValido(string? telefono)
        {
            if (string.IsNullOrWhiteSpace(telefono))
            {
                return false;
            }

            var texto = telefono.Trim();

            if (texto.Length > 20)
            {
                return false;
            }

            var caracteresPermitidos = texto.All(c => char.IsDigit(c) || c == ' ' || c == '-' || c == '+' || c == '(' || c == ')');
            return caracteresPermitidos && texto.Count(char.IsDigit) >= 8;
        }

        // =====================================================================
        //  Apoyo: búsqueda, orden y textos
        // =====================================================================

        /// <summary>Activas primero (0), luego completadas (1) y al final las anuladas (2).</summary>
        private static int Rango(Entrega entrega)
        {
            if (entrega.Estado == EstadoEntrega.Completada) return 1;
            if (entrega.Estado == EstadoEntrega.Anulada) return 2;
            return 0;
        }

        /// <summary>
        /// Una entrega coincide si el texto está en su código, en el nombre o teléfono del cliente
        /// o en la descripción. También se acepta solo el número (7) o el código escrito sin ceros (ENT-7).
        /// </summary>
        private static bool Coincide(Entrega entrega, string texto)
        {
            if (texto.Length == 0)
            {
                return true;
            }

            if (Normalizar(entrega.Codigo).Contains(texto)) return true;
            if (Normalizar(entrega.Descripcion).Contains(texto)) return true;

            if (entrega.Cliente != null)
            {
                if (Normalizar(entrega.Cliente.Nombre).Contains(texto)) return true;
                if (Normalizar(entrega.Cliente.Telefono).Contains(texto)) return true;
            }

            var codigoSinCeros = Regex.Match(texto, @"^ent-?(\d+)$");
            if (codigoSinCeros.Success
                && int.TryParse(codigoSinCeros.Groups[1].Value, out var numeroDeCodigo)
                && numeroDeCodigo == entrega.Id)
            {
                return true;
            }

            return int.TryParse(texto, out var numero) && numero == entrega.Id;
        }

        /// <summary>Minúsculas y sin tildes, para que «dona» encuentre «Doña».</summary>
        private static string Normalizar(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return string.Empty;
            }

            var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var resultado = new StringBuilder();

            foreach (var caracter in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                {
                    resultado.Append(caracter);
                }
            }

            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string FormatoFecha(DateTime? fecha)
        {
            return fecha.HasValue
                ? fecha.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                : "sin fecha";
        }

        private static string NombreEstado(EstadoEntrega estado)
        {
            return estado switch
            {
                EstadoEntrega.Pendiente => "Pendiente",
                EstadoEntrega.EnProceso => "En proceso",
                EstadoEntrega.Completada => "Completada",
                EstadoEntrega.Anulada => "Anulada",
                _ => estado.ToString()
            };
        }

        private static string NombrePrioridad(PrioridadEntrega prioridad)
        {
            return prioridad switch
            {
                PrioridadEntrega.Alta => "Alta",
                PrioridadEntrega.Media => "Media",
                PrioridadEntrega.Baja => "Baja",
                _ => prioridad.ToString()
            };
        }
    }
}
