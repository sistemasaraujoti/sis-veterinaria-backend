namespace VeterinariaServicio.Producto.Aplicacion
{
    /// <summary>Operación de caja inválida (caja ya abierta o cerrada, monto, concepto, etc.; mensaje armado por la base, U0015).</summary>
    public class CajaInvalidaException : Exception
    {
        public CajaInvalidaException(string mensaje) : base(mensaje)
        {
        }
    }
}
