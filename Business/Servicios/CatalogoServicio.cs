using Business.DTOs.Catalogo;
using Business.Interfaces;
using Business.Mapeos;
using Models.Entidades;
using Models.Excepciones;

namespace Business.Servicios
{
    public class CatalogoServicio(IRepositorioCatalogo catalogo) : ICatalogoServicio
    {
        public IReadOnlyCollection<ServicioDto> Servicios()
            => catalogo.ObtenerServicios().Select(s => Mapeador.ADto(s)).ToList();

        public IReadOnlyCollection<MecanicoDto> Mecanicos()
            => catalogo.ObtenerMecanicos().Select(m => Mapeador.ADto(m)).ToList();

        public IReadOnlyCollection<RepuestoDto> Repuestos()
            => catalogo.ObtenerRepuestos().Select(r => Mapeador.ADto(r)).ToList();

        public void AgregarServicio(Servicio servicio) => catalogo.AgregarServicio(servicio);
        public void AgregarMecanico(Mecanico mecanico) => catalogo.AgregarMecanico(mecanico);
        public void AgregarRepuesto(Repuesto repuesto) => catalogo.AgregarRepuesto(repuesto);
        public void ReabastecerRepuesto(string codigo, int cantidad)
        {
            if (cantidad <= 0)
                throw new ReglaNegocioException("La cantidad a ingresar debe ser mayor que cero.");

            var repuesto = catalogo.ObtenerRepuesto(codigo)
                ?? throw new ReglaNegocioException($"No existe el repuesto con código '{codigo}'.");

            repuesto.Reabastecer(cantidad);
            catalogo.ActualizarRepuesto(repuesto);
        }
    }
}
