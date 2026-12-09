using Microsoft.EntityFrameworkCore;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;

namespace RutaFacil.Data
{
    /// <summary>
    /// Crea la base de datos si no existe, la pone al día si viene de una versión anterior
    /// y, si está vacía, la llena con datos de ejemplo para poder demostrar el prototipo.
    /// </summary>
    public static class DbInicializador
    {
        public static async Task InicializarAsync(RutaFacilDbContext contexto)
        {
            await contexto.Database.EnsureCreatedAsync();
            await ActualizarEsquemaAsync(contexto);

            if (await contexto.Entregas.AnyAsync())
            {
                return;
            }

            await CargarDatosDeEjemploAsync(contexto);
        }

        /// <summary>
        /// Bases creadas con la versión anterior no tienen la tabla de historial ni aceptan el
        /// estado «Anulada». Este script es idempotente: si ya está todo, no hace nada.
        /// </summary>
        private static async Task ActualizarEsquemaAsync(RutaFacilDbContext contexto)
        {
            const string sql = @"
IF OBJECT_ID(N'dbo.HistorialEstados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialEstados
    (
        Id             INT IDENTITY(1,1) NOT NULL,
        EntregaId      INT               NOT NULL,
        EstadoAnterior INT               NULL,
        EstadoNuevo    INT               NOT NULL,
        Fecha          DATETIME2         NOT NULL,
        Nota           NVARCHAR(400)     NULL,
        CONSTRAINT PK_HistorialEstados PRIMARY KEY (Id),
        CONSTRAINT FK_HistorialEstados_Entregas_EntregaId FOREIGN KEY (EntregaId)
            REFERENCES dbo.Entregas (Id) ON DELETE CASCADE
    );

    CREATE INDEX IX_HistorialEstados_EntregaId ON dbo.HistorialEstados (EntregaId);

    INSERT INTO dbo.HistorialEstados (EntregaId, EstadoAnterior, EstadoNuevo, Fecha, Nota)
    SELECT Id, NULL, 1, FechaRegistro, NULL FROM dbo.Entregas;

    INSERT INTO dbo.HistorialEstados (EntregaId, EstadoAnterior, EstadoNuevo, Fecha, Nota)
    SELECT Id, 1, 3, FechaCompletada, NULL FROM dbo.Entregas
    WHERE Estado = 3 AND FechaCompletada IS NOT NULL;
END

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Entregas_Estado' AND parent_object_id = OBJECT_ID(N'dbo.Entregas'))
BEGIN
    ALTER TABLE dbo.Entregas DROP CONSTRAINT CK_Entregas_Estado;
    ALTER TABLE dbo.Entregas ADD CONSTRAINT CK_Entregas_Estado CHECK (Estado IN (1, 2, 3, 4));
END
";
            await contexto.Database.ExecuteSqlRawAsync(sql);
        }

        private static async Task CargarDatosDeEjemploAsync(RutaFacilDbContext contexto)
        {
            var hoy = DateTime.Today;

            var pinos = new Cliente { Nombre = "Abastecedor Los Pinos", Telefono = "2289-7741" };
            var marta = new Cliente { Nombre = "Panadería Doña Marta", Telefono = "8845-1290" };
            var patitas = new Cliente { Nombre = "Clínica Veterinaria Patitas", Telefono = "2440-3318" };
            var fogon = new Cliente { Nombre = "Restaurante El Fogón", Telefono = "2253-9082" };
            var libreria = new Cliente { Nombre = "Librería Chepe", Telefono = "2222-0765" };
            var tornillo = new Cliente { Nombre = "Ferretería El Tornillo", Telefono = "8712-3456" };
            var almendros = new Cliente { Nombre = "Hotel Los Almendros", Telefono = "2551-6620" };
            var lela = new Cliente { Nombre = "Soda Tía Lela", Telefono = "8890-4421" };
            var colegio = new Cliente { Nombre = "Colegio Técnico de Moravia", Telefono = "2240-1187" };
            var petalos = new Cliente { Nombre = "Floristería Pétalos", Telefono = "8321-7765" };

            var entregas = new List<Entrega>
            {
                // Entregas de hoy
                Crear(pinos, "Pedido 4521: 12 cajas de bebidas gaseosas",
                    "Curridabat, 200 m sur del supermercado", PrioridadEntrega.Alta,
                    EstadoEntrega.EnProceso, hoy, hoy.AddDays(-1).AddHours(15)),
                Crear(marta, "Pedido 4522: 30 kg de harina y 20 kg de azúcar",
                    "Heredia centro, 50 m este de la Catedral", PrioridadEntrega.Alta,
                    EstadoEntrega.Pendiente, hoy, hoy.AddDays(-1).AddHours(16)),
                Crear(patitas, "Pedido 4523: alimento para mascotas, 8 sacos",
                    "Santa Ana, frente al Parque Central", PrioridadEntrega.Media,
                    EstadoEntrega.Pendiente, hoy, hoy.AddDays(-1).AddHours(17)),
                Crear(petalos, "Pedido 4527: macetas y tierra abonada",
                    "Tibás, Llorente, frente a la plaza", PrioridadEntrega.Media,
                    EstadoEntrega.EnProceso, hoy, hoy.AddHours(7)),
                Crear(fogon, "Pedido 4519: verduras frescas, 6 cajillas",
                    "San Pedro, 300 m oeste de la Fuente de la Hispanidad", PrioridadEntrega.Alta,
                    EstadoEntrega.Completada, hoy, hoy.AddDays(-2).AddHours(14), hoy.AddHours(8).AddMinutes(40)),
                Crear(libreria, "Pedido 4518: 20 cajas de resmas de papel",
                    "San José centro, avenida 2, calle 5", PrioridadEntrega.Media,
                    EstadoEntrega.Completada, hoy, hoy.AddDays(-2).AddHours(10), hoy.AddHours(9).AddMinutes(15)),

                // Entregas futuras
                Crear(tornillo, "Pedido 4524: varillas y sacos de cemento",
                    "Alajuela, 150 m norte del estadio", PrioridadEntrega.Media,
                    EstadoEntrega.Pendiente, hoy.AddDays(1), hoy.AddHours(6)),
                Crear(almendros, "Pedido 4525: amenidades de hospedaje, 15 cajas",
                    "Cartago, costado norte de las Ruinas", PrioridadEntrega.Baja,
                    EstadoEntrega.Pendiente, hoy.AddDays(2), hoy.AddHours(6)),
                Crear(colegio, "Pedido 4526: material de laboratorio",
                    "Moravia, 400 m este de la Municipalidad", PrioridadEntrega.Baja,
                    EstadoEntrega.Pendiente, hoy.AddDays(3), hoy.AddHours(7)),

                // Entregas de días anteriores
                Crear(pinos, "Pedido 4517: productos de limpieza, 10 cajas",
                    "Curridabat, 200 m sur del supermercado", PrioridadEntrega.Media,
                    EstadoEntrega.Pendiente, hoy.AddDays(-1), hoy.AddDays(-3).AddHours(11)),
                Crear(lela, "Pedido 4516: 4 cilindros de gas",
                    "Desamparados, 100 m sur de la iglesia", PrioridadEntrega.Alta,
                    EstadoEntrega.Completada, hoy.AddDays(-1), hoy.AddDays(-3).AddHours(9), hoy.AddDays(-1).AddHours(11)),

                // Una entrega anulada (registrada por duplicado)
                Crear(tornillo, "Pedido 4515: 20 sacos de cemento (duplicado)",
                    "Alajuela, 150 m norte del estadio", PrioridadEntrega.Media,
                    EstadoEntrega.Anulada, hoy, hoy.AddDays(-2).AddHours(10),
                    motivoAnulacion: "Pedido registrado por duplicado.")
            };

            contexto.Entregas.AddRange(entregas);
            await contexto.SaveChangesAsync();
        }

        private static Entrega Crear(
            Cliente cliente,
            string descripcion,
            string direccion,
            PrioridadEntrega prioridad,
            EstadoEntrega estado,
            DateTime fechaEstimada,
            DateTime fechaRegistro,
            DateTime? fechaCompletada = null,
            string? motivoAnulacion = null)
        {
            var entrega = new Entrega
            {
                Cliente = cliente,
                Descripcion = descripcion,
                DireccionEntrega = direccion,
                Prioridad = prioridad,
                Estado = estado,
                FechaEstimada = fechaEstimada,
                FechaRegistro = fechaRegistro,
                FechaCompletada = fechaCompletada
            };

            // Historial de ejemplo coherente con el estado actual
            entrega.Historial.Add(Movimiento(null, EstadoEntrega.Pendiente, fechaRegistro));

            if (estado == EstadoEntrega.EnProceso)
            {
                entrega.Historial.Add(Movimiento(EstadoEntrega.Pendiente, EstadoEntrega.EnProceso, fechaRegistro.AddHours(2)));
            }
            else if (estado == EstadoEntrega.Completada)
            {
                var fin = fechaCompletada ?? fechaRegistro.AddHours(4);
                entrega.Historial.Add(Movimiento(EstadoEntrega.Pendiente, EstadoEntrega.EnProceso, fin.AddHours(-1)));
                entrega.Historial.Add(Movimiento(EstadoEntrega.EnProceso, EstadoEntrega.Completada, fin));
            }
            else if (estado == EstadoEntrega.Anulada)
            {
                entrega.Historial.Add(Movimiento(EstadoEntrega.Pendiente, EstadoEntrega.Anulada, fechaRegistro.AddHours(1), motivoAnulacion));
            }

            return entrega;
        }

        private static HistorialEstado Movimiento(EstadoEntrega? anterior, EstadoEntrega nuevo, DateTime fecha, string? nota = null)
        {
            return new HistorialEstado
            {
                EstadoAnterior = anterior,
                EstadoNuevo = nuevo,
                Fecha = fecha,
                Nota = nota
            };
        }
    }
}
