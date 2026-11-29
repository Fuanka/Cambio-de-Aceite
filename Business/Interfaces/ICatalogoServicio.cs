using Business.DTOs.Catalogo;
using Models.Entidades;

namespace Business.Interfaces
{
    public interface ICatalogoServicio
    {
        IReadOnlyCollection<ServicioDto> Servicios();
        IReadOnlyCollection<MecanicoDto> Mecanicos();
        IReadOnlyCollection<RepuestoDto> Repuestos();

        void AgregarServicio(Servicio servicio);
        void AgregarMecanico(Mecanico mecanico);
        void AgregarRepuesto(Repuesto repuesto);
        void ReabastecerRepuesto(string codigo, int cantidad);
    }
}
