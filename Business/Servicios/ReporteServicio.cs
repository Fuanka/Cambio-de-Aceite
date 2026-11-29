using Business.DTOs.Reportes;
using Business.Interfaces;
using Models.Entidades;
using Models.Enumeraciones;
using static Business.DTOs.Reportes.ReportesDtos;

namespace Business.Servicios;

public class ReporteServicio(
    IRepositorioOrdenes ordenes,
    IRepositorioClientes clientes,
    IRepositorioMotocicletas motos,
    IRepositorioCatalogo catalogo)
{
    public ResumenReportesDto GenerarDashboardReportes(DateTime? fechaCorte = null)
    {
        var hoy = fechaCorte ?? DateTime.Now;
        var todasOrdenes = ordenes.ObtenerTodos().ToList();
        var todosClientes = clientes.ObtenerTodos().ToDictionary(c => c.Id);
        var todasMotos = motos.ObtenerTodos().ToDictionary(m => m.Id);
        var todosRepuestos = catalogo.ObtenerRepuestos().ToList();
        var todosMecanicos = catalogo.ObtenerMecanicos().ToList();

        // 1. Órdenes sin movimiento por más de 5 días (+ evaluación bodegaje 30d / abandono 90d)
        var sinMovimiento = todasOrdenes
            .Where(o => o.EstaAbierta)
            .Select(o =>
            {
                var ultimaFecha = o.HistorialEstados.Count > 0
                    ? o.HistorialEstados.Max(h => h.FechaCambio)
                    : (o.FechaCotizacion ?? o.FechaIngreso);
                int dias = (hoy.Date - ultimaFecha.Date).Days;
                var retiro = o.EvaluarRetiroMoto(hoy);
                return new OrdenSinMovimientoDto(
                    o.Id, o.MotocicletaId, o.Estado, ultimaFecha, dias, retiro.aplicaBodegaje, retiro.aplicaAbandonoLegal);
            })
            .Where(x => x.DiasSinMovimiento > 5)
            .OrderByDescending(x => x.DiasSinMovimiento)
            .ToList();

        // 2 y 3. Repuestos bajo el mínimo, con baja rotación y cálculo de "plata quieta"
        var analisisRepuestos = todosRepuestos.Select(r =>
        {
            var estado = r.ObtenerEstado();
            decimal plataQuieta = r.BajaRotacion ? (r.PrecioCosto * r.CantidadStock) : 0m;
            return new RepuestoRotacionDto(
                r.Codigo,
                r.Nombre,
                r.CantidadStock,
                r.StockMinimo,
                estado,
                r.UnidadesVendidasUltimoTrimestre,
                plataQuieta);
        }).ToList();

        var bajoMinimo = analisisRepuestos
            .Where(r => r.Estado is EstadoRepuesto.StockBajo or EstadoRepuesto.Agotado)
            .ToList();

        var bajaRotacion = todosRepuestos
            .Where(r => r.BajaRotacion && r.CantidadStock > 0)
            .Select(r => new RepuestoRotacionDto(
                r.Codigo,
                r.Nombre,
                r.CantidadStock,
                r.StockMinimo,
                r.ObtenerEstado(),
                r.UnidadesVendidasUltimoTrimestre,
                r.PrecioCosto * r.CantidadStock))
            .ToList();

        decimal plataQuietaTotal = bajaRotacion.Sum(r => r.ValorPlataQuieta);

        // 4. Reclamaciones de garantía por mecánico
        var ordenesGarantia = todasOrdenes.Where(o => o.EsOrdenDeGarantia).ToList();
        var reclamacionesMecanico = todosMecanicos.Select(mec =>
        {
            int ejecutadas = todasOrdenes
                .Where(o => !o.EsOrdenDeGarantia && o.Estado == EstadoOrden.Entregada)
                .SelectMany(o => o.Lineas)
                .Count(l => l.Mecanico.Id == mec.Id);

            int reclamos = ordenesGarantia
                .SelectMany(o => o.Lineas)
                .Count(l => l.Mecanico.Id == mec.Id);

            double pct = ejecutadas == 0 ? 0 : Math.Round((double)reclamos / ejecutadas * 100, 2);
            return new ReclamacionMecanicoDto(mec.Id, mec.Nombre, ejecutadas, reclamos, pct);
        }).OrderByDescending(x => x.ReclamacionesGarantia).ToList();

        // 5. Facturación por tipo de cliente
        var facturacionPorTipo = todasOrdenes
            .Where(o => o.Estado == EstadoOrden.Entregada && !o.EsOrdenDeGarantia)
            .GroupBy(o => todosClientes.TryGetValue(o.ClienteId, out var c)
                ? c.GetType().Name.Replace("Cliente", "")
                : "Desconocido")
            .Select(g => new FacturacionTipoClienteDto(g.Key, g.Count(), g.Sum(x => x.ValorTotal)))
            .ToList();

        // 6. Tiempo real vs. estimado
        var tiempos = todasOrdenes
            .Where(o => o.Estado == EstadoOrden.Entregada && o.FechaEntregaPrometida.HasValue && o.FechaEntregaReal.HasValue)
            .Select(o =>
            {
                int est = Math.Max(0, (o.FechaEntregaPrometida!.Value.Date - o.FechaIngreso.Date).Days);
                int real = Math.Max(0, (o.FechaEntregaReal!.Value.Date - o.FechaIngreso.Date).Days);
                return new TiempoRealVsEstimadoDto(o.Id, o.FechaIngreso, o.FechaEntregaPrometida, o.FechaEntregaReal, est, real, real <= est);
            }).ToList();

        // 7. Motos de flota con más ingresos
        var motosFlota = todasOrdenes
            .Where(o => o.Estado == EstadoOrden.Entregada && !o.EsOrdenDeGarantia)
            .Where(o => todosClientes.TryGetValue(o.ClienteId, out var c) && c is ClienteFlota)
            .GroupBy(o => o.MotocicletaId)
            .Select(g =>
            {
                todasMotos.TryGetValue(g.Key, out var m);
                string placa = m?.Placa ?? $"Moto #{g.Key}";
                string desc = m is not null ? $"{m.Marca} {m.Modelo}" : "-";
                return new MotoFlotaIngresosDto(g.Key, placa, desc, g.First().ClienteId, g.Count(), g.Sum(x => x.ValorTotal));
            })
            .OrderByDescending(x => x.IngresosTotales)
            .ToList();

        return new ResumenReportesDto(
            plataQuietaTotal,
            sinMovimiento,
            bajoMinimo,
            bajaRotacion,
            reclamacionesMecanico,
            facturacionPorTipo,
            tiempos,
            motosFlota);
    }
}