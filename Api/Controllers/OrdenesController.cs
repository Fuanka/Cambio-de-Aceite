using Business.DTOs.Orden;
using Business.Interfaces;
using Business.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Models.Enumeraciones;

namespace Api.Controllers
{
    /// <summary>Controlador delgado: recibe, delega en la capa de negocio y responde. No tiene reglas.</summary>
    [ApiController]
    [Route("api/ordenes")]
    public class OrdenesController(IOrdenServicio servicio) : ControllerBase
    {
        [HttpGet]
        public ActionResult<IReadOnlyCollection<OrdenDto>> Listar() => Ok(servicio.Listar());

        [HttpGet("{id:int}")]
        public ActionResult<OrdenDto> Obtener(int id) => Ok(servicio.Obtener(id));

        [HttpPost]
        [ProducesResponseType(typeof(OrdenDto), StatusCodes.Status201Created)]
        public ActionResult<OrdenDto> Crear([FromBody] CrearOrdenDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Dueno);

            var creada = servicio.Crear(dto);
            return CreatedAtAction(nameof(Obtener), new { id = creada.Id }, creada);
        }

        [HttpPost("{id:int}/autorizar")]
        public ActionResult<OrdenDto> Autorizar(int id, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Cliente, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.Autorizar(id));
        }

        [HttpPost("{id:int}/iniciar-ejecucion")]
        public ActionResult<OrdenDto> IniciarEjecucion(int id, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Mecanico, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.IniciarEjecucion(id));
        }

        [HttpPost("{id:int}/reanudar")]
        public ActionResult<OrdenDto> Reanudar(int id, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Almacenista, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.Reanudar(id));
        }

        [HttpPost("{id:int}/terminar")]
        public ActionResult<OrdenDto> Terminar(int id, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Mecanico, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.Terminar(id));
        }

        [HttpPost("{id:int}/entregar")]
        public ActionResult<OrdenDto> Entregar(int id, [FromBody] EntregarOrdenDto? dto = null, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.Entregar(id, dto?.KilometrajeEntrega));
        }

        [HttpPost("{id:int}/cerrar-sin-ejecutar")]
        public ActionResult<OrdenDto> CerrarSinEjecutar(int id, [FromBody] CerrarOrdenDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.CerrarSinEjecutar(id, dto.Motivo));
        }

        [HttpGet("{id:int}/garantias")]
        public ActionResult<ConsultaGarantiaDto> ConsultarGarantias(
            int id, [FromQuery] int kilometrajeActual, [FromQuery] DateTime? fechaReclamo, [FromQuery] bool intervenidaPorOtroTaller = false)
            => Ok(servicio.ConsultarGarantias(id, kilometrajeActual, fechaReclamo, intervenidaPorOtroTaller));

        // ------------------------------------------------------------------ casos excepcionales (Regla 8)

        [HttpPost("{id:int}/falla-adicional")]
        public ActionResult<OrdenDto> AgregarFallaAdicional(int id, [FromBody] AgregarFallaDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Mecanico, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.AgregarServicioAdicional(id, dto.Linea, dto.Usuario, rol, dto.Motivo));
        }

        [HttpPost("{id:int}/cerrar-por-vencimiento")]
        public ActionResult<OrdenDto> CerrarPorVencimiento(int id, [FromBody] CierreVencimientoDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.CerrarPorVencimientoCotizacion(id, dto.ValorDiagnostico, dto.Usuario, rol));
        }

        [HttpPost("{id:int}/orden-garantia")]
        [ProducesResponseType(typeof(OrdenDto), StatusCodes.Status201Created)]
        public ActionResult<OrdenDto> CrearOrdenGarantia(int id, [FromBody] CrearGarantiaDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Dueno);

            var ordenGarantia = servicio.CrearOrdenGarantia(
                id, dto.KilometrajeActual, dto.IntervenidaPorOtroTaller, dto.LineasReclamo, dto.Usuario, rol);
            return CreatedAtAction(nameof(Obtener), new { id = ordenGarantia.Id }, ordenGarantia);
        }

        [HttpPost("{id:int}/incidentes")]
        public ActionResult<OrdenDto> RegistrarIncidente(int id, [FromBody] RegistrarIncidenteDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Mecanico, RolUsuario.Dueno);

            return Ok(servicio.RegistrarIncidente(id, dto.DescripcionDano, dto.Responsable, dto.CostoAsumidoTaller));
        }

        [HttpPost("{id:int}/reasignar-mecanico")]
        public ActionResult<OrdenDto> ReasignarMecanico(int id, [FromBody] ReasignarMecanicoDto dto, [FromHeader(Name = "X-Rol")] string? rolHeader = null)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Asesor, RolUsuario.Dueno);

            return Ok(servicio.ReasignarMecanico(id, dto.LineaId, dto.NuevoMecanicoId, dto.Usuario, rol, dto.Motivo));
        }
    }
}
