namespace RutaFacil.Business.Exceptions
{
    /// <summary>
    /// Se lanza cuando una operación incumple una regla del negocio.
    /// El mensaje está pensado para mostrarse directamente al usuario.
    /// </summary>
    public class ReglaNegocioException : Exception
    {
        public ReglaNegocioException(string mensaje) : base(mensaje)
        {
        }
    }
}
