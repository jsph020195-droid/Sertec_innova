using Microsoft.AspNetCore.Mvc;

namespace SistemaVenta.AplicacionWeb.Utilidades.CustomFilter
{
    public class CleamRequiriemAttribut : TypeFilterAttribute
    {
        public CleamRequiriemAttribut(string controlador, string accion) : base(typeof(CleanrequiremFilter))
        {
            Arguments = new object[] { controlador, accion };

        }
    }
}
