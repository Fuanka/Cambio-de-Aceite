using Business.DTOs.Orden;
using Models.Enumeraciones;

namespace Business.Interfaces
{
    public interface IOrdenServicio
    {
        IReadOnlyCollection<OrdenDto> Listar();
        OrdenDto Obtener(int id);
        OrdenDto Crear(CrearOrdenDto dto);
        OrdenDto Autorizar(int id);
        OrdenDto IniciarEjecucion(int id);
        OrdenDto Reanudar(int id);
        OrdenDto Terminar(int id);
        OrdenDto Entregar(int id, int? kilometrajeEntrega);
        OrdenDto CerrarSinEjecutar(int id, string motivo);
        OrdenDto AgregarServicioAdicional(int ordenId, LineaOrdenDto nuevaLineaDto, string usuario, RolUsuario rol, string motivo);
        OrdenDto CerrarPorVencimientoCotizacion(int ordenId, decimal valorDiagnostico, string usuario, RolUsuario rol);
        OrdenDto CrearOrdenGarantia(int ordenOriginalId, int kilometrajeActual, bool intervenidaPorOtroTaller, List<LineaOrdenDto> lineasReclamo, string usuario, RolUsuario rol);
        OrdenDto RegistrarIncidente(int ordenId, string descripcionDano, string responsable, decimal costoAsumido);
        OrdenDto ReasignarMecanico(int ordenId, int lineaId, int nuevoMecanicoId, string usuario, RolUsuario rol, string motivo);
        ConsultaGarantiaDto ConsultarGarantias(int id, int kilometrajeActual, DateTime? fechaReclamo, bool intervenidaPorOtroTaller);

    }
}
