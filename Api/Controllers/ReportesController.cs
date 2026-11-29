using Business.Seguridad;
using Business.Servicios;
using Microsoft.AspNetCore.Mvc;
using Models.Enumeraciones;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportesController(ReporteServicio reportes) : ControllerBase
    {
        [HttpGet("dashboard")]
        public IActionResult ObtenerDashboard([FromHeader(Name = "X-Rol")] string? rolHeader)
        {
            var rol = ValidadorPermisos.ParsearRol(rolHeader);
            ValidadorPermisos.Exigir(rol, RolUsuario.Dueno, RolUsuario.Almacenista);

            return Ok(reportes.GenerarDashboardReportes());
        }
    }
}
