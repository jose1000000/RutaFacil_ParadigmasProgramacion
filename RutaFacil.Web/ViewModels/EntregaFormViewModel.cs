using System.ComponentModel.DataAnnotations;
using RutaFacil.Entities.Enums;

namespace RutaFacil.Web.ViewModels
{
    public class EntregaFormViewModel
    {
        [Required(ErrorMessage = "Escriba el nombre del cliente.")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        [Display(Name = "Nombre del cliente")]
        public string ClienteNombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escriba un teléfono de contacto.")]
        [RegularExpression(@"^[0-9+\-\s()]{8,20}$", ErrorMessage = "Use al menos 8 dígitos (solo números, espacios o guiones).")]
        [Display(Name = "Teléfono")]
        public string ClienteTelefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "Describa qué se va a entregar.")]
        [StringLength(200, ErrorMessage = "La descripción no puede superar los 200 caracteres.")]
        [Display(Name = "Qué se entrega")]
        public string Descripcion { get; set; } = string.Empty;

        [Required(ErrorMessage = "Escriba la dirección de entrega.")]
        [StringLength(250, ErrorMessage = "La dirección no puede superar los 250 caracteres.")]
        [Display(Name = "Dirección de entrega")]
        public string DireccionEntrega { get; set; } = string.Empty;

        [Required(ErrorMessage = "Seleccione la fecha estimada de entrega.")]
        [Display(Name = "Fecha estimada")]
        public DateTime? FechaEstimada { get; set; }

        [Display(Name = "Prioridad")]
        public PrioridadEntrega Prioridad { get; set; } = PrioridadEntrega.Media;
    }
}
