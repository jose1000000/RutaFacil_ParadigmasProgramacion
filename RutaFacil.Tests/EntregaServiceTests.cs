using RutaFacil.Business.Exceptions;
using RutaFacil.Business.Models;
using RutaFacil.Business.Services;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;
using Xunit;

namespace RutaFacil.Tests
{
    public class EntregaServiceTests
    {
        private static (EntregaService Servicio, RepositorioEnMemoria Repositorio) Preparar()
        {
            var repositorio = new RepositorioEnMemoria();
            return (new EntregaService(repositorio), repositorio);
        }

        private static Entrega NuevaEntrega(
            string cliente = "Soda La Esquina",
            PrioridadEntrega prioridad = PrioridadEntrega.Media,
            int diasDesdeHoy = 0)
        {
            return new Entrega
            {
                Descripcion = "Pedido de prueba: 5 cajas",
                DireccionEntrega = "Heredia centro, 50 m este de la Catedral",
                Prioridad = prioridad,
                FechaEstimada = DateTime.Today.AddDays(diasDesdeHoy),
                Cliente = new Cliente { Nombre = cliente, Telefono = "8845-1290" }
            };
        }

        // ---------- Pruebas de funcionamiento esperado ----------

        [Fact]
        public async Task Registrar_DatosValidos_GuardaEntregaPendiente()
        {
            var (servicio, repositorio) = Preparar();

            var resultado = await servicio.RegistrarAsync(NuevaEntrega());

            Assert.Equal(EstadoEntrega.Pendiente, resultado.Estado);
            Assert.True(resultado.Id > 0);
            Assert.Single(repositorio.Entregas);
        }

        [Fact]
        public async Task Registrar_ClienteExistente_ReutilizaElCliente()
        {
            var (servicio, repositorio) = Preparar();

            await servicio.RegistrarAsync(NuevaEntrega("Panadería Doña Marta"));
            await servicio.RegistrarAsync(NuevaEntrega("Panadería Doña Marta"));

            Assert.Equal(2, repositorio.Entregas.Count);
            Assert.Single(repositorio.Clientes);
        }

        [Fact]
        public async Task CambiarEstado_PendienteAEnProceso_ActualizaElEstado()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.EnProceso);

            var actualizada = await servicio.ObtenerPorIdAsync(entrega.Id);
            Assert.Equal(EstadoEntrega.EnProceso, actualizada!.Estado);
            Assert.Null(actualizada.FechaCompletada);
        }

        [Fact]
        public async Task CambiarEstado_ACompletada_RegistraLaFechaDeCompletado()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Completada);

            var actualizada = await servicio.ObtenerPorIdAsync(entrega.Id);
            Assert.Equal(EstadoEntrega.Completada, actualizada!.Estado);
            Assert.NotNull(actualizada.FechaCompletada);
        }

        [Fact]
        public async Task Listar_Pendientes_OrdenaPorPrioridad()
        {
            var (servicio, _) = Preparar();
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Baja", PrioridadEntrega.Baja));
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Alta", PrioridadEntrega.Alta));
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Media", PrioridadEntrega.Media));

            var lista = await servicio.ListarAsync(FiltroEstado.Pendientes);

            var prioridades = lista.Select(e => e.Prioridad).ToArray();
            Assert.Equal(
                new[] { PrioridadEntrega.Alta, PrioridadEntrega.Media, PrioridadEntrega.Baja },
                prioridades);
        }

        [Fact]
        public async Task Listar_PorPrioridad_SoloDevuelveEsaPrioridad()
        {
            var (servicio, _) = Preparar();
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Baja", PrioridadEntrega.Baja));
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Alta", PrioridadEntrega.Alta));

            var lista = await servicio.ListarAsync(FiltroEstado.Todas, PrioridadEntrega.Alta);

            Assert.Single(lista);
            Assert.Equal(PrioridadEntrega.Alta, lista[0].Prioridad);
        }

        [Fact]
        public async Task Listar_Completadas_NoIncluyePendientes()
        {
            var (servicio, _) = Preparar();
            var primera = await servicio.RegistrarAsync(NuevaEntrega("Cliente Uno"));
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Dos"));
            await servicio.CambiarEstadoAsync(primera.Id, EstadoEntrega.Completada);

            var completadas = await servicio.ListarAsync(FiltroEstado.Completadas);
            var pendientes = await servicio.ListarAsync(FiltroEstado.Pendientes);

            Assert.Single(completadas);
            Assert.Single(pendientes);
        }

        [Fact]
        public async Task Resumen_CalculaElAvanceDelDia()
        {
            var (servicio, _) = Preparar();
            var primera = await servicio.RegistrarAsync(NuevaEntrega("Cliente Uno"));
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Dos"));
            await servicio.CambiarEstadoAsync(primera.Id, EstadoEntrega.Completada);

            var resumen = await servicio.ObtenerResumenAsync();

            Assert.Equal(2, resumen.ProgramadasHoy);
            Assert.Equal(1, resumen.ProgramadasHoyCompletadas);
            Assert.Equal(50, resumen.PorcentajeAvanceHoy);
        }

        // ---------- Pruebas de situaciones excepcionales ----------

        [Fact]
        public async Task Registrar_FechaEstimadaAnteriorAHoy_LanzaReglaDeNegocio()
        {
            var (servicio, repositorio) = Preparar();

            var excepcion = await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.RegistrarAsync(NuevaEntrega(diasDesdeHoy: -1)));

            Assert.Contains("anterior a hoy", excepcion.Message);
            Assert.Empty(repositorio.Entregas);
        }

        [Fact]
        public async Task Registrar_SinDireccion_LanzaReglaDeNegocio()
        {
            var (servicio, repositorio) = Preparar();
            var entrega = NuevaEntrega();
            entrega.DireccionEntrega = "   ";

            await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RegistrarAsync(entrega));
            Assert.Empty(repositorio.Entregas);
        }

        [Fact]
        public async Task Registrar_TelefonoInvalido_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = NuevaEntrega();
            entrega.Cliente!.Telefono = "12ab";

            await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RegistrarAsync(entrega));
        }

        [Fact]
        public async Task CambiarEstado_DeCompletadaAPendiente_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());
            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Completada);

            await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Pendiente));
        }

        [Fact]
        public async Task CambiarEstado_EntregaInexistente_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();

            await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.CambiarEstadoAsync(999, EstadoEntrega.EnProceso));
        }

        // =====================================================================
        //  Búsqueda, paginación, edición, anulación e historial
        // =====================================================================

        [Fact]
        public async Task Registrar_CreaLaPrimeraEntradaDelHistorial()
        {
            var (servicio, _) = Preparar();

            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            Assert.Single(entrega.Historial);
            Assert.True(entrega.Historial[0].EsRegistro);
            Assert.Equal(EstadoEntrega.Pendiente, entrega.Historial[0].EstadoNuevo);
        }

        [Fact]
        public async Task CambiarEstado_AgregaUnMovimientoAlHistorial()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.EnProceso);
            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Completada);

            var actualizada = await servicio.ObtenerPorIdAsync(entrega.Id);
            Assert.Equal(3, actualizada!.Historial.Count);
            Assert.Equal(EstadoEntrega.EnProceso, actualizada.Historial[1].EstadoNuevo);
            Assert.Equal(EstadoEntrega.Pendiente, actualizada.Historial[1].EstadoAnterior);
            Assert.Equal(EstadoEntrega.Completada, actualizada.Historial[2].EstadoNuevo);
        }

        [Fact]
        public async Task Listar_BuscaPorCodigo_ConYSinCeros()
        {
            var (servicio, _) = Preparar();
            await servicio.RegistrarAsync(NuevaEntrega("Cliente A"));
            var segunda = await servicio.RegistrarAsync(NuevaEntrega("Cliente B"));
            await servicio.RegistrarAsync(NuevaEntrega("Cliente C"));

            var porCodigo = await servicio.ListarAsync(busqueda: segunda.Codigo);
            var sinCeros = await servicio.ListarAsync(busqueda: "ent-2");
            var soloNumero = await servicio.ListarAsync(busqueda: "2");

            Assert.Single(porCodigo);
            Assert.Equal("Cliente B", porCodigo[0].Cliente!.Nombre);
            Assert.Single(sinCeros);
            Assert.Equal(segunda.Id, sinCeros[0].Id);
            Assert.Contains(soloNumero, e => e.Id == segunda.Id);
        }

        [Fact]
        public async Task Listar_BuscaPorCliente_IgnorandoTildesYMayusculas()
        {
            var (servicio, _) = Preparar();
            await servicio.RegistrarAsync(NuevaEntrega("Panadería Doña Marta"));
            await servicio.RegistrarAsync(NuevaEntrega("Ferretería El Tornillo"));

            var sinTildes = await servicio.ListarAsync(busqueda: "PANADERIA dona");
            var parcial = await servicio.ListarAsync(busqueda: "tornillo");

            Assert.Single(sinTildes);
            Assert.Equal("Panadería Doña Marta", sinTildes[0].Cliente!.Nombre);
            Assert.Single(parcial);
            Assert.Equal("Ferretería El Tornillo", parcial[0].Cliente!.Nombre);
        }

        [Fact]
        public async Task Listar_BusquedaSinResultados_DevuelveListaVacia()
        {
            var (servicio, _) = Preparar();
            await servicio.RegistrarAsync(NuevaEntrega("Cliente A"));

            var lista = await servicio.ListarAsync(busqueda: "no-existe-este-cliente");

            Assert.Empty(lista);
        }

        [Fact]
        public async Task ListarPaginado_DivideLosResultadosEnPaginas()
        {
            var (servicio, _) = Preparar();
            for (var i = 1; i <= 10; i++)
            {
                await servicio.RegistrarAsync(NuevaEntrega("Cliente " + i));
            }

            var primera = await servicio.ListarPaginadoAsync(pagina: 1, tamanoPagina: 4);
            var ultima = await servicio.ListarPaginadoAsync(pagina: 3, tamanoPagina: 4);

            Assert.Equal(10, primera.TotalElementos);
            Assert.Equal(3, primera.TotalPaginas);
            Assert.Equal(4, primera.Items.Count);
            Assert.True(primera.TieneSiguiente);
            Assert.False(primera.TienePrevia);
            Assert.Equal(2, ultima.Items.Count);
            Assert.False(ultima.TieneSiguiente);
        }

        [Fact]
        public async Task ListarPaginado_PaginaFueraDeRango_SeAjustaALaUltima()
        {
            var (servicio, _) = Preparar();
            for (var i = 1; i <= 5; i++)
            {
                await servicio.RegistrarAsync(NuevaEntrega("Cliente " + i));
            }

            var resultado = await servicio.ListarPaginadoAsync(pagina: 99, tamanoPagina: 2);
            var negativa = await servicio.ListarPaginadoAsync(pagina: -4, tamanoPagina: 2);

            Assert.Equal(3, resultado.Pagina);
            Assert.Equal(1, resultado.Items.Count);
            Assert.Equal(1, negativa.Pagina);
        }

        [Fact]
        public async Task Editar_CambiaLaPrioridad_YLoAnotaEnElHistorial()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega(prioridad: PrioridadEntrega.Media));

            var cambios = NuevaEntrega(prioridad: PrioridadEntrega.Alta);
            await servicio.EditarAsync(entrega.Id, cambios);

            var actualizada = await servicio.ObtenerPorIdAsync(entrega.Id);
            Assert.Equal(PrioridadEntrega.Alta, actualizada!.Prioridad);
            Assert.Equal(2, actualizada.Historial.Count);
            Assert.True(actualizada.Historial[1].EsEdicion);
            Assert.Contains("prioridad (Media → Alta)", actualizada.Historial[1].Nota);
            Assert.Equal(EstadoEntrega.Pendiente, actualizada.Estado);
        }

        [Fact]
        public async Task Editar_CambiaElCliente_SinAfectarAlClienteAnterior()
        {
            var (servicio, repositorio) = Preparar();
            var primera = await servicio.RegistrarAsync(NuevaEntrega("Cliente Uno"));
            var segunda = await servicio.RegistrarAsync(NuevaEntrega("Cliente Uno"));

            await servicio.EditarAsync(segunda.Id, NuevaEntrega("Cliente Dos"));

            Assert.Equal("Cliente Uno", primera.Cliente!.Nombre);
            Assert.Equal("Cliente Dos", segunda.Cliente!.Nombre);
            Assert.Equal(2, repositorio.Clientes.Count);
        }

        [Fact]
        public async Task Editar_EntregaCompletada_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());
            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Completada);

            var excepcion = await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.EditarAsync(entrega.Id, NuevaEntrega(prioridad: PrioridadEntrega.Alta)));

            Assert.Contains("ya no puede editarse", excepcion.Message);
        }

        [Fact]
        public async Task Editar_SinCambios_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            var excepcion = await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.EditarAsync(entrega.Id, NuevaEntrega()));

            Assert.Contains("No se detectaron cambios", excepcion.Message);
        }

        [Fact]
        public async Task Editar_FechaAnteriorAHoy_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            var excepcion = await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.EditarAsync(entrega.Id, NuevaEntrega(diasDesdeHoy: -2)));

            Assert.Contains("anterior a hoy", excepcion.Message);
        }

        [Fact]
        public async Task Editar_EntregaInexistente_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();

            await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.EditarAsync(999, NuevaEntrega()));
        }

        [Fact]
        public async Task Anular_EntregaPendiente_CambiaElEstadoYGuardaElMotivo()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            await servicio.AnularAsync(entrega.Id, "  Pedido registrado por duplicado  ");

            var anulada = await servicio.ObtenerPorIdAsync(entrega.Id);
            Assert.Equal(EstadoEntrega.Anulada, anulada!.Estado);
            Assert.False(anulada.EstaActiva);
            Assert.Equal("Pedido registrado por duplicado", anulada.Historial[^1].Nota);
        }

        [Fact]
        public async Task Anular_SinMotivo_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.AnularAsync(entrega.Id, "   "));

            var sinCambios = await servicio.ObtenerPorIdAsync(entrega.Id);
            Assert.Equal(EstadoEntrega.Pendiente, sinCambios!.Estado);
        }

        [Fact]
        public async Task Anular_EntregaCompletada_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());
            await servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Completada);

            await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.AnularAsync(entrega.Id, "Error"));
        }

        [Fact]
        public async Task Anular_DosVeces_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());
            await servicio.AnularAsync(entrega.Id, "Error de digitación");

            await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.AnularAsync(entrega.Id, "Otra vez"));
        }

        [Fact]
        public async Task CambiarEstado_AAnulada_ExigeUsarLaOpcionAnular()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());

            var excepcion = await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.Anulada));

            Assert.Contains("Anular", excepcion.Message);
        }

        [Fact]
        public async Task CambiarEstado_EntregaAnulada_LanzaReglaDeNegocio()
        {
            var (servicio, _) = Preparar();
            var entrega = await servicio.RegistrarAsync(NuevaEntrega());
            await servicio.AnularAsync(entrega.Id, "Error de digitación");

            await Assert.ThrowsAsync<ReglaNegocioException>(
                () => servicio.CambiarEstadoAsync(entrega.Id, EstadoEntrega.EnProceso));
        }

        [Fact]
        public async Task Listar_LasAnuladasNoAparecenEnPendientesNiEnTodas_PeroSiEnSuPestanaYEnLaBusqueda()
        {
            var (servicio, _) = Preparar();
            var buena = await servicio.RegistrarAsync(NuevaEntrega("Cliente Vigente"));
            var mala = await servicio.RegistrarAsync(NuevaEntrega("Cliente Duplicado"));
            await servicio.AnularAsync(mala.Id, "Duplicado");

            var pendientes = await servicio.ListarAsync(FiltroEstado.Pendientes);
            var todas = await servicio.ListarAsync(FiltroEstado.Todas);
            var anuladas = await servicio.ListarAsync(FiltroEstado.Anuladas);
            var buscandoLaAnulada = await servicio.ListarAsync(FiltroEstado.Todas, null, "Duplicado");

            Assert.Equal(buena.Id, Assert.Single(pendientes).Id);
            Assert.Equal(buena.Id, Assert.Single(todas).Id);
            Assert.Equal(mala.Id, Assert.Single(anuladas).Id);
            Assert.Equal(mala.Id, Assert.Single(buscandoLaAnulada).Id);
        }

        [Fact]
        public async Task Resumen_NoCuentaLasEntregasAnuladas()
        {
            var (servicio, _) = Preparar();
            await servicio.RegistrarAsync(NuevaEntrega("Cliente Uno"));
            var duplicada = await servicio.RegistrarAsync(NuevaEntrega("Cliente Dos"));
            await servicio.AnularAsync(duplicada.Id, "Duplicado");

            var resumen = await servicio.ObtenerResumenAsync();

            Assert.Equal(1, resumen.Total);
            Assert.Equal(1, resumen.Anuladas);
            Assert.Equal(1, resumen.ProgramadasHoy);
        }
    }
}
