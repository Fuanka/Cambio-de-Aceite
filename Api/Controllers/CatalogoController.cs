using Business.DTOs.Catalogo;
using Business.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Models.Entidades;
using Models.Enumeraciones;
using Models.Excepciones;

namespace Api.Controllers
{
    public record CrearMecanicoDto(int Id, string Nombre, NivelMecanico Nivel, decimal TarifaPorHora, bool Disponible = true);
    public record CrearServicioDto(string Codigo, string Tipo, string Nombre, string Descripcion, int MinutosEstimados, NivelMecanico NivelRequerido, int? KilometrajeObjetivo = null);
    public record CrearRepuestoDto(string Codigo, string Nombre, decimal PrecioCosto, decimal PrecioVenta, int CantidadStock, int StockMinimo, OrigenRepuesto Origen, int? GarantiaFabricanteDias = null, int? GarantiaFabricanteKm = null);
    public record ReabastecerRepuestoDto(int Cantidad);


    /// <summary>Servicios, mecánicos y repuestos disponibles (para saber qué códigos usar al crear una orden).</summary>
    [ApiController]
    [Route("api/catalogo")]
    public class CatalogoController(ICatalogoServicio servicio) : ControllerBase
    {
        [HttpGet("servicios")]
        public ActionResult<IReadOnlyCollection<ServicioDto>> Servicios() => Ok(servicio.Servicios());

        [HttpPost("servicios")]
        public IActionResult CrearServicio([FromBody] CrearServicioDto dto)
        {
            Servicio s = dto.Tipo switch
            {
                "Preventivo" => new Preventivo(dto.Codigo, dto.Nombre, dto.Descripcion, dto.MinutosEstimados, dto.NivelRequerido, dto.KilometrajeObjetivo ?? 5000),
                "Correctivo" => new Correctivo(dto.Codigo, dto.Nombre, dto.Descripcion, dto.MinutosEstimados, dto.NivelRequerido),
                "AjusteRapido" => new AjusteRapido(dto.Codigo, dto.Nombre, dto.Descripcion, dto.MinutosEstimados, dto.NivelRequerido),
                _ => throw new ReglaNegocioException("Tipo de servicio inválido.")
            };
            servicio.AgregarServicio(s);
            return Ok(s);
        }

        [HttpGet("mecanicos")]
        public ActionResult<IReadOnlyCollection<MecanicoDto>> Mecanicos() => Ok(servicio.Mecanicos());

        [HttpPost("mecanicos")]
        public IActionResult CrearMecanico([FromBody] CrearMecanicoDto dto)
        {
            var m = new Mecanico(dto.Id, dto.Nombre, dto.Nivel, dto.TarifaPorHora, dto.Disponible);
            servicio.AgregarMecanico(m);
            return Ok(m);
        }

        [HttpGet("repuestos")]
        public ActionResult<IReadOnlyCollection<RepuestoDto>> Repuestos() => Ok(servicio.Repuestos());

        [HttpPost("repuestos")]
        public IActionResult CrearRepuesto([FromBody] CrearRepuestoDto dto)
        {
            var r = new Repuesto(dto.Codigo, dto.Nombre, dto.PrecioCosto, dto.PrecioVenta, dto.CantidadStock, dto.StockMinimo, 0, dto.Origen)
            {
                GarantiaFabricanteDias = dto.GarantiaFabricanteDias,
                GarantiaFabricanteKm = dto.GarantiaFabricanteKm
            };
            servicio.AgregarRepuesto(r);
            return Ok(r);
        }
        [HttpPost("repuestos/{codigo}/reabastecer")]
        public IActionResult ReabastecerRepuesto(string codigo, [FromBody] ReabastecerRepuestoDto dto)
        {
            servicio.ReabastecerRepuesto(codigo, dto.Cantidad);
            return Ok(new { mensaje = $"Stock actualizado para {codigo}" });
        }
    }
}
