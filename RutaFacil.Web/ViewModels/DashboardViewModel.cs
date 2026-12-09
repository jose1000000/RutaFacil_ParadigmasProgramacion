using RutaFacil.Business.Models;
using RutaFacil.Entities;

namespace RutaFacil.Web.ViewModels
{
    public class DashboardViewModel
    {
        public ResumenEntregas Resumen { get; set; } = new();
        public List<Entrega> DelDia { get; set; } = new();
        public List<Entrega> Urgentes { get; set; } = new();
    }
}
