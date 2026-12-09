using System.Globalization;
using RutaFacil.Entities;
using RutaFacil.Entities.Enums;

namespace RutaFacil.Web.Helpers
{
    /// <summary>
    /// Métodos de apoyo para mostrar datos en las vistas (nombres legibles, clases CSS y fechas en español).
    /// </summary>
    public static class Presentacion
    {
        private static readonly CultureInfo Cultura = ObtenerCultura();

        private static CultureInfo ObtenerCultura()
        {
            try
            {
                return new CultureInfo("es-CR");
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }

        // ----- Estado -----
        public static string Nombre(this EstadoEntrega estado)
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

        public static string Css(this EstadoEntrega estado)
        {
            return estado switch
            {
                EstadoEntrega.Pendiente => "pendiente",
                EstadoEntrega.EnProceso => "proceso",
                EstadoEntrega.Completada => "completada",
                EstadoEntrega.Anulada => "anulada",
                _ => "pendiente"
            };
        }

        // ----- Prioridad -----
        public static string Nombre(this PrioridadEntrega prioridad)
        {
            return prioridad switch
            {
                PrioridadEntrega.Alta => "Alta",
                PrioridadEntrega.Media => "Media",
                PrioridadEntrega.Baja => "Baja",
                _ => prioridad.ToString()
            };
        }

        public static string Css(this PrioridadEntrega prioridad)
        {
            return prioridad switch
            {
                PrioridadEntrega.Alta => "alta",
                PrioridadEntrega.Media => "media",
                PrioridadEntrega.Baja => "baja",
                _ => "media"
            };
        }

        // ----- Fechas -----
        public static string FechaCorta(this DateTime fecha)
        {
            return fecha.ToString("d MMM", Cultura);
        }

        public static string FechaHora(this DateTime fecha)
        {
            return fecha.ToString("d MMM, HH:mm", Cultura);
        }

        public static string FechaLarga(this DateTime fecha)
        {
            var texto = fecha.ToString("dddd d 'de' MMMM", Cultura);
            return texto.Length == 0 ? texto : char.ToUpper(texto[0], Cultura) + texto.Substring(1);
        }

        /// <summary>
        /// Texto y estilo con que se muestra la fecha estimada de una entrega.
        /// </summary>
        public static (string Texto, string Css) Vencimiento(this Entrega entrega)
        {
            if (!entrega.FechaEstimada.HasValue)
            {
                return ("Sin fecha", "neutra");
            }

            var fecha = entrega.FechaEstimada.Value.Date;

            if (!entrega.EstaActiva)
            {
                return (fecha.FechaCorta(), "neutra");
            }

            var dias = (fecha - DateTime.Today).Days;

            if (dias < 0)
            {
                return ($"Atrasada {-dias} d", "atrasada");
            }

            if (dias == 0)
            {
                return ("Hoy", "hoy");
            }

            if (dias == 1)
            {
                return ("Mañana", "neutra");
            }

            return (fecha.FechaCorta(), "neutra");
        }

        public static string Saludo()
        {
            var hora = DateTime.Now.Hour;
            if (hora < 12) return "Buenos días";
            if (hora < 18) return "Buenas tardes";
            return "Buenas noches";
        }
    }
}
