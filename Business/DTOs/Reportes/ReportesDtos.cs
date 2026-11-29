using Models.Enumeraciones;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Business.DTOs.Reportes
{
    public class ReportesDtos
    {
        public record OrdenSinMovimientoDto(
        int OrdenId,
        int MotocicletaId,
        EstadoOrden EstadoActual,
        DateTime UltimaActividad,
        int DiasSinMovimiento,
        bool AplicaBodegaje,
        bool AplicaAbandonoLegal);

        public record RepuestoRotacionDto(
            string Codigo,
            string Nombre,
            int StockActual,
            int StockMinimo,
            EstadoRepuesto Estado,
            int UnidadesConsumidasUltimos30Dias,
            decimal ValorPlataQuieta);

        public record ReclamacionMecanicoDto(
            int MecanicoId,
            string NombreMecanico,
            int OrdenesEjecutadas,
            int ReclamacionesGarantia,
            double PorcentajeReclamacion);

        public record FacturacionTipoClienteDto(
            string TipoCliente,
            int CantidadOrdenes,
            decimal TotalFacturado);

        public record TiempoRealVsEstimadoDto(
            int OrdenId,
            DateTime FechaIngreso,
            DateTime? FechaEntregaPrometida,
            DateTime? FechaEntregaReal,
            int DiasEstimados,
            int DiasReales,
            bool CumplioPlazo);

        public record MotoFlotaIngresosDto(
            int MotocicletaId,
            string Placa,
            string MarcaModelo,
            int ClienteId,
            int CantidadOrdenes,
            decimal IngresosTotales);

        public record ResumenReportesDto(
            decimal PlataQuietaTotal,
            IReadOnlyCollection<OrdenSinMovimientoDto> OrdenesSinMovimiento,
            IReadOnlyCollection<RepuestoRotacionDto> RepuestosBajoMinimo,
            IReadOnlyCollection<RepuestoRotacionDto> RepuestosBajaRotacion,
            IReadOnlyCollection<ReclamacionMecanicoDto> ReclamacionesPorMecanico,
            IReadOnlyCollection<FacturacionTipoClienteDto> FacturacionPorTipoCliente,
            IReadOnlyCollection<TiempoRealVsEstimadoDto> TiemposEntrega,
            IReadOnlyCollection<MotoFlotaIngresosDto> TopMotosFlota);
    }
}
