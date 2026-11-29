using Models.Enumeraciones;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.Entidades
{
    public class HistorialEstadoOrden
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public EstadoOrden EstadoAnterior { get; set; }
        public EstadoOrden EstadoNuevo { get; set; }
        public DateTime FechaCambio { get; set; }
        public string UsuarioResponsable { get; set; } = string.Empty;
        public RolUsuario RolResponsable { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public int? MecanicoAnteriorId { get; set; }
        public int? MecanicoNuevoId { get; set; }
    }
}
