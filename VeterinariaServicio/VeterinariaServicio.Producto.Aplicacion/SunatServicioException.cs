namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>SUNAT respondió con un SOAP Fault (autenticación, archivo inválido, ticket inexistente, etc.).</summary>
    public class SunatServicioException : Exception
    {
        public string Codigo { get; }

        public SunatServicioException(string codigo, string mensaje) : base(mensaje)
        {
            Codigo = codigo;
        }
    }
}
