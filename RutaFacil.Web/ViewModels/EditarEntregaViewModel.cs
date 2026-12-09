namespace RutaFacil.Web.ViewModels
{
    /// <summary>
    /// Mismos campos y validaciones que el formulario de registro, más la identificación de la entrega editada.
    /// </summary>
    public class EditarEntregaViewModel : EntregaFormViewModel
    {
        public int Id { get; set; }

        public string Codigo => $"ENT-{Id:0000}";
    }
}
