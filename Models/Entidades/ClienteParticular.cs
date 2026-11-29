using Models.Enumeraciones;

namespace Models.Entidades
{
    public class ClienteParticular(int id, string documento, string nombre, string telefono, string correo)
        : Cliente(id, documento, nombre, telefono, correo)
    {
        public override TipoCliente Tipo => TipoCliente.Particular;
        public override double FactorFila => 2.0;
        public override decimal ObtenerDescuento() => 0m;

        // El particular siempre autoriza él mismo lo que se le cotiza.
        public override bool AutorizaSinConsulta(decimal valor) => false;

        public bool RequiereReautorizacionPorExceso(decimal valorCotizadoOriginal, decimal nuevoValorCotizado)
        {
            if (valorCotizadoOriginal <= 0) return true;
            decimal porcentajeIncremento = (nuevoValorCotizado - valorCotizadoOriginal) / valorCotizadoOriginal;
            return porcentajeIncremento > 0.10m; // Más del 10 % exige nueva autorización por escrito
        }
    }

}
