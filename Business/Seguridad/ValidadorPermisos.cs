using Models.Enumeraciones;
using Models.Excepciones;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Business.Seguridad
{
    public static class ValidadorPermisos
    {
        public static RolUsuario ParsearRol(string? rolHeader)
        {
            if (string.IsNullOrWhiteSpace(rolHeader))
                return RolUsuario.Dueno; // Por defecto para compatibilidad con Swagger/pruebas

            if (Enum.TryParse<RolUsuario>(rolHeader.Trim(), ignoreCase: true, out var rol))
                return rol;

            throw new ReglaNegocioException($"Rol '{rolHeader}' no válido. Valores permitidos: Cliente, Asesor, Mecanico, Almacenista, Dueno.");
        }

        public static void Exigir(RolUsuario rolActual, params RolUsuario[] rolesPermitidos)
        {
            if (rolActual == RolUsuario.Dueno) return; // El dueño tiene acceso total

            if (!rolesPermitidos.Contains(rolActual))
                throw new ConflictoException($"El rol {rolActual} no tiene permisos para ejecutar esta operación.");
        }
    }
}
