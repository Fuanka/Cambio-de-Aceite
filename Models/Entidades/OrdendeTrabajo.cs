using Models.Enumeraciones;
using Models.Excepciones;
using Models.Interfaces;

namespace Models.Entidades
{
    public class OrdenDeTrabajo
    {
        private const decimal DescuentoTresOMasServicios = 0.05m; // solo sobre la mano de obra
        private const int ServiciosParaDescuento = 3;
        public const int DiasHabilesLimiteAutorizacion = 5;

        private static readonly Dictionary<EstadoOrden, EstadoOrden[]> Transiciones = new()
        {
            [EstadoOrden.Recibida] = new[] { EstadoOrden.EnDiagnostico, EstadoOrden.Cotizada, EstadoOrden.CerradaSinEjecutar },
            [EstadoOrden.EnDiagnostico] = new[] { EstadoOrden.Cotizada, EstadoOrden.CerradaSinEjecutar },
            [EstadoOrden.Cotizada] = new[] { EstadoOrden.Autorizada, EstadoOrden.CerradaSinEjecutar },
            [EstadoOrden.Autorizada] = new[] { EstadoOrden.EnEjecucion, EstadoOrden.Cotizada, EstadoOrden.CerradaSinEjecutar },
            [EstadoOrden.EnEjecucion] = new[] { EstadoOrden.EnEsperaDeRepuesto, EstadoOrden.Terminada, EstadoOrden.Cotizada },
            [EstadoOrden.EnEsperaDeRepuesto] = new[] { EstadoOrden.EnEjecucion, EstadoOrden.Cotizada },
            [EstadoOrden.Terminada] = new[] { EstadoOrden.Entregada },
            [EstadoOrden.Entregada] = Array.Empty<EstadoOrden>(),
            [EstadoOrden.CerradaSinEjecutar] = Array.Empty<EstadoOrden>()
        };

        private readonly List<LineaServicio> _lineas = new();
        private bool _cotizacionDesactualizada;
        private decimal? _ultimoValorCotizado;

        public int Id { get; }
        public int ClienteId { get; }
        public int MotocicletaId { get; }
        public int KilometrajeIngreso { get; }
        public DateTime FechaIngreso { get; }
        public string? NumeroAutorizacionExterna { get; }
        public DateTime? FechaCotizacion { get; private set; }
        public DateTime? FechaEntregaPrometida { get; private set; }
        public DateTime? FechaEntregaReal { get; private set; }
        public EstadoOrden Estado { get; private set; } = EstadoOrden.Recibida;
        public decimal ValorTotal { get; private set; }
        public IReadOnlyList<LineaServicio> Lineas => _lineas;
        public bool CotizacionDesactualizada => _cotizacionDesactualizada;
        public bool EstaAbierta => Estado is not (EstadoOrden.Entregada or EstadoOrden.CerradaSinEjecutar);

        // Reglas 7, 8 y 10
        public List<HistorialEstadoOrden> HistorialEstados { get; set; } = new();
        public List<IncidenteTaller> Incidentes { get; set; } = new();
        public int? OrdenOrigenGarantiaId { get; private set; }
        public bool EsOrdenDeGarantia => OrdenOrigenGarantiaId.HasValue;
        public decimal ValorDiagnostico { get; private set; }
        public bool RequiereReautorizacionEscrita { get; private set; }

        public OrdenDeTrabajo(int id, int clienteId, int motocicletaId, int kilometrajeIngreso, DateTime fechaIngreso,
            string? numeroAutorizacionExterna = null, int? ordenOrigenGarantiaId = null)
        {
            if (id <= 0 || clienteId <= 0 || motocicletaId <= 0 || kilometrajeIngreso <= 0)
                throw new ReglaNegocioException("Datos de orden invalidos.");

            Id = id;
            ClienteId = clienteId;
            MotocicletaId = motocicletaId;
            KilometrajeIngreso = kilometrajeIngreso;
            FechaIngreso = fechaIngreso;
            NumeroAutorizacionExterna = string.IsNullOrWhiteSpace(numeroAutorizacionExterna) ? null : numeroAutorizacionExterna.Trim();
            OrdenOrigenGarantiaId = ordenOrigenGarantiaId;
        }
        /// <summary>
        /// Reconstruye una orden tal como quedó guardada en la base de datos (estado, valores y líneas).
        /// Es la única forma de poner el estado desde afuera, y solo debe usarla la capa de datos.
        /// </summary>
        public static OrdenDeTrabajo Restaurar(int id, int clienteId, int motocicletaId, int kilometrajeIngreso, DateTime fechaIngreso,
            string? numeroAutorizacionExterna, EstadoOrden estado, decimal valorTotal, DateTime? fechaCotizacion,
            DateTime? fechaEntregaPrometida, DateTime? fechaEntregaReal, bool cotizacionDesactualizada,
            IEnumerable<LineaServicio> lineas, int? ordenOrigenGarantiaId = null, decimal valorDiagnostico = 0m)
        {
            var orden = new OrdenDeTrabajo(id, clienteId, motocicletaId, kilometrajeIngreso, fechaIngreso, numeroAutorizacionExterna, ordenOrigenGarantiaId)
            {
                Estado = estado,
                ValorTotal = valorTotal,
                FechaCotizacion = fechaCotizacion,
                FechaEntregaPrometida = fechaEntregaPrometida,
                FechaEntregaReal = fechaEntregaReal,
                _cotizacionDesactualizada = cotizacionDesactualizada,
                ValorDiagnostico = valorDiagnostico
            };
            orden._lineas.AddRange(lineas);
            return orden;
        }

        // ---------------------------------------------------------------- armado y casos excepcionales

        public void AgregarLinea(LineaServicio linea, string usuario = "Sistema", RolUsuario rol = RolUsuario.Asesor, string motivo = "Servicio agregado")
        {
            if (linea is null)
                throw new ReglaNegocioException("La línea es obligatoria.");
            if (!EstaAbierta || Estado == EstadoOrden.Terminada)
                throw new ConflictoException($"La orden está en estado {Estado} y ya no admite cambios.");

            _lineas.Add(linea);

            // Falla adicional en ejecución: retrocede a Cotizada dejando rastro (Regla 7 y 8)
            if (Estado is EstadoOrden.Autorizada or EstadoOrden.EnEjecucion or EstadoOrden.EnEsperaDeRepuesto)
            {
                CambiarEstado(EstadoOrden.Cotizada, usuario, rol, $"Retroceso por falla adicional: {motivo}");
            }

            if (Estado == EstadoOrden.Cotizada)
                _cotizacionDesactualizada = true;
        }

        public void ReasignarMecanico(int lineaId, Mecanico nuevoMecanico, string usuario, RolUsuario rol, string motivo)
        {
            if (!EstaAbierta || Estado == EstadoOrden.Terminada)
                throw new ConflictoException("No se puede reasignar mecánico en una orden cerrada o terminada.");

            var linea = _lineas.FirstOrDefault(l => l.Id == lineaId)
                ?? throw new NoEncontradoException($"No existe la línea de servicio {lineaId}.");

            int mecanicoAnteriorId = linea.Mecanico.Id;
            linea.ReasignarMecanico(nuevoMecanico); // Agregar este método simple en LineaServicio.cs

            HistorialEstados.Add(new HistorialEstadoOrden
            {
                OrdenId = Id,
                EstadoAnterior = Estado,
                EstadoNuevo = Estado,
                FechaCambio = DateTime.Now,
                UsuarioResponsable = usuario,
                RolResponsable = rol,
                Motivo = $"Reasignación de mecánico en línea {lineaId}: {motivo}",
                MecanicoAnteriorId = mecanicoAnteriorId,
                MecanicoNuevoId = nuevoMecanico.Id
            });
        }

        public void RegistrarIncidenteTaller(string descripcionDano, string responsable, decimal costoAsumidoTaller)
        {
            if (string.IsNullOrWhiteSpace(descripcionDano))
                throw new ReglaNegocioException("Debe describir el incidente ocurrido en el taller.");

            Incidentes.Add(new IncidenteTaller
            {
                OrdenId = Id,
                FechaRegistro = DateTime.Now,
                DescripcionDano = descripcionDano.Trim(),
                ResponsableRegistro = responsable,
                CostoAsumidoTaller = Math.Max(0m, costoAsumidoTaller),
                Resuelto = false
            });
        }

        public void IniciarDiagnostico(string usuario = "Sistema", RolUsuario rol = RolUsuario.Mecanico)
            => CambiarEstado(EstadoOrden.EnDiagnostico, usuario, rol, "Inicio de diagnóstico");

        // ---------------------------------------------------------------- flujo de estados

        public void Cotizar(Cliente cliente, ICalendarioLaboral calendario, DateTime ahora,
            string usuario = "Sistema", RolUsuario rol = RolUsuario.Asesor)
        {
            if (Estado is not (EstadoOrden.Recibida or EstadoOrden.EnDiagnostico or EstadoOrden.Cotizada))
                throw new ConflictoException($"Una orden en estado {Estado} no puede cotizarse.");
            if (_lineas.Count == 0)
                throw new ReglaNegocioException("La orden necesita al menos un servicio para cotizarse.");

            var sinDiagnostico = _lineas
                .Where(l => l.Servicio.RequiereDiagnosticoPrevio && string.IsNullOrWhiteSpace(l.Diagnostico))
                .Select(l => l.Servicio.Nombre)
                .ToList();
            if (sinDiagnostico.Count > 0)
                throw new ReglaNegocioException($"Falta el diagnóstico previo de: {string.Join(", ", sinDiagnostico)}.");

            decimal valorAnterior = _ultimoValorCotizado ?? 0m;
            CalcularValor(cliente);
            CalcularFechaPrometida(cliente, calendario);

            // Regla 2: Particular debe autorizar por escrito si recotización supera en > 10 % lo cotizado
            if (valorAnterior > 0 && cliente is ClienteParticular particular)
                RequiereReautorizacionEscrita = particular.RequiereReautorizacionPorExceso(valorAnterior, ValorTotal);
            else
                RequiereReautorizacionEscrita = false;

            _ultimoValorCotizado = ValorTotal;
            FechaCotizacion = ahora;
            _cotizacionDesactualizada = false;

            if (Estado != EstadoOrden.Cotizada)
                CambiarEstado(EstadoOrden.Cotizada, usuario, rol, "Cotización generada");

            if (!RequiereReautorizacionEscrita && (_lineas.All(l => l.Autorizada) || cliente.AutorizaSinConsulta(ValorTotal) || EsOrdenDeGarantia))
                Autorizar(calendario, ahora, automatica: true, usuario: usuario, rol: rol);
        }

        public void Autorizar(ICalendarioLaboral calendario, DateTime ahora, bool automatica = false,
            bool confirmacionEscrita = false, string usuario = "Sistema", RolUsuario rol = RolUsuario.Cliente)
        {
            if (Estado != EstadoOrden.Cotizada)
                throw new ConflictoException($"Una orden en estado {Estado} no puede autorizarse.");

            if (!automatica)
            {
                if (CotizacionVencida(calendario, ahora))
                    throw new ReglaNegocioException(
                        $"La cotización lleva {DiasHabilesLimiteAutorizacion} o más días hábiles sin autorizarse: la orden debe cerrarse sin ejecutar.");
                if (_cotizacionDesactualizada)
                    throw new ReglaNegocioException("La cotización está desactualizada (se agregaron servicios): vuelva a cotizar antes de autorizar.");
                if (RequiereReautorizacionEscrita && !confirmacionEscrita)
                    throw new ReglaNegocioException("El incremento supera el 10 % de lo cotizado: se requiere autorización por escrito del cliente.");
            }

            foreach (var linea in _lineas.Where(l => !l.Autorizada))
                linea.Autorizar(ahora);

            RequiereReautorizacionEscrita = false;
            CambiarEstado(EstadoOrden.Autorizada, usuario, rol, automatica ? "Autorización automática por política" : "Autorizada por cliente");
        }

        public void IniciarEjecucion(DateTime ahora, string usuario = "Sistema", RolUsuario rol = RolUsuario.Mecanico)
        {
            CambiarEstado(EstadoOrden.EnEjecucion, usuario, rol, "Inicio de ejecución en taller");
            foreach (var linea in _lineas)
                linea.MarcarEjecutada(ahora);
        }

        public void MarcarEnEsperaDeRepuesto(string usuario = "Sistema", RolUsuario rol = RolUsuario.Almacenista)
            => CambiarEstado(EstadoOrden.EnEsperaDeRepuesto, usuario, rol, "En espera de repuesto sin stock");

        public void Reanudar(string usuario = "Sistema", RolUsuario rol = RolUsuario.Almacenista)
            => CambiarEstado(EstadoOrden.EnEjecucion, usuario, rol, "Repuestos disponibles, se reanuda ejecución");

        public void Terminar(string usuario = "Sistema", RolUsuario rol = RolUsuario.Mecanico)
        {
            if (_lineas.SelectMany(l => l.Repuestos).Any(r => !r.Descontado))
                throw new ReglaNegocioException("No se puede terminar: hay repuestos sin consumir.");
            CambiarEstado(EstadoOrden.Terminada, usuario, rol, "Trabajos finalizados");
        }

        public void RegistrarEntrega(DateTime fecha, int? kilometrajeEntrega = null,
            string usuario = "Sistema", RolUsuario rol = RolUsuario.Asesor)
        {
            int km = kilometrajeEntrega ?? KilometrajeIngreso;
            if (km < KilometrajeIngreso)
                throw new ReglaNegocioException("El kilometraje de entrega no puede ser menor al de ingreso.");

            CambiarEstado(EstadoOrden.Entregada, usuario, rol, "Motocicleta entregada al cliente");
            FechaEntregaReal = fecha;

            // La garantía corre desde la entrega real; prevalece la del fabricante si es mayor para algún repuesto
            foreach (var linea in _lineas)
                linea.GenerarGarantias(Id, fecha, km);
        }

        public void CerrarSinEjecutar(string motivo, decimal valorDiagnosticoCobrado = 0m,
            string usuario = "Sistema", RolUsuario rol = RolUsuario.Asesor)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ReglaNegocioException("Indique el motivo del cierre.");

            ValorDiagnostico = Math.Max(0m, valorDiagnosticoCobrado);
            ValorTotal = EsOrdenDeGarantia ? 0m : ValorDiagnostico;
            CambiarEstado(EstadoOrden.CerradaSinEjecutar, usuario, rol, motivo);
        }

        // ---------------------------------------------------------------- reglas de cálculo

        public decimal CalcularValor(Cliente cliente)
        {
            if (EsOrdenDeGarantia)
            {
                ValorTotal = 0m;
                return ValorTotal;
            }

            decimal manoDeObra = _lineas.Sum(l => l.CalcularCostoManoDeObra());
            if (_lineas.Count >= ServiciosParaDescuento)
                manoDeObra *= 1 - DescuentoTresOMasServicios;

            decimal repuestos = _lineas.Sum(l => l.CalcularCostoRepuestos());
            decimal total = (manoDeObra + repuestos) * (1 - cliente.ObtenerDescuento());

            ValorTotal = decimal.Round(total, 2);
            return ValorTotal;
        }

        public DateTime CalcularFechaPrometida(Cliente cliente, ICalendarioLaboral calendario)
        {
            int diasDeEjecucion = 0;
            if (_lineas.Any(l => l.Servicio.EntraAFila))
            {
                int minutos = _lineas.Sum(l => l.Servicio.MinutosEstimados);
                double jornadas = (double)minutos / calendario.MinutosProductivosPorDia * cliente.FactorFila;
                diasDeEjecucion = (int)Math.Ceiling(jornadas);
            }

            FechaEntregaPrometida = calendario.SumarDiasHabiles(FechaIngreso, diasDeEjecucion + DiasEsperaDeRepuestos());
            return FechaEntregaPrometida.Value;
        }

        public int DiasEsperaDeRepuestos()
            => _lineas.SelectMany(l => l.Repuestos)
                      .Where(r => r.EstaPendienteDeStock)
                      .Select(r => r.Repuesto.DiasEspera)
                      .DefaultIfEmpty(0)
                      .Max();

        public bool CotizacionVencida(ICalendarioLaboral calendario, DateTime ahora)
            => Estado == EstadoOrden.Cotizada
               && FechaCotizacion.HasValue
               && calendario.DiasHabilesEntre(FechaCotizacion.Value, ahora) >= DiasHabilesLimiteAutorizacion;

        public (int diasTranscurridos, bool aplicaBodegaje, bool aplicaAbandonoLegal) EvaluarRetiroMoto(DateTime fechaReferencia)
        {
            DateTime? baseRetiro = FechaEntregaReal ?? FechaCotizacion;
            if (baseRetiro == null || Estado == EstadoOrden.Entregada || Estado == EstadoOrden.CerradaSinEjecutar)
                return (0, false, false);

            int dias = (fechaReferencia.Date - baseRetiro.Value.Date).Days;
            return (dias, dias >= 30, dias >= 90);
        }

        // ---------------------------------------------------------------- interno

        private void CambiarEstado(EstadoOrden nuevo, string usuario, RolUsuario rol, string motivo)
        {
            if (!Transiciones[Estado].Contains(nuevo))
                throw new ConflictoException($"Una orden en estado {Estado} no puede pasar a {nuevo}.");

            var anterior = Estado;
            Estado = nuevo;

            HistorialEstados.Add(new HistorialEstadoOrden
            {
                OrdenId = Id,
                EstadoAnterior = anterior,
                EstadoNuevo = nuevo,
                FechaCambio = DateTime.Now,
                UsuarioResponsable = usuario,
                RolResponsable = rol,
                Motivo = motivo
            });
        }
    }
}