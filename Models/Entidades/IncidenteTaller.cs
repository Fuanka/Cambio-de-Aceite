using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Models.Entidades
{
    public class IncidenteTaller
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string DescripcionDano { get; set; } = string.Empty;
        public string ResponsableRegistro { get; set; } = string.Empty;
        public decimal CostoAsumidoTaller { get; set; }
        public bool Resuelto { get; set; }
    }
}
