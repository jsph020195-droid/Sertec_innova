
using Microsoft.AspNetCore.Mvc.Filters;
using SistemaVenta.BLL.Interfaces;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SistemaVenta.BLL.Implementacion;


namespace SistemaVenta.AplicacionWeb.Utilidades.CustomFilter
{
    public class CleanrequiremFilter : IAuthorizationFilter
    {
        private string _controlador;
        private string _accion;
        private IMenuService _menuService;
        
        public CleanrequiremFilter(string controlador , string accion , IMenuService menuService)
        {
            _controlador = controlador;
            _accion = accion;
            _menuService =  menuService;
; 
        }
    public async void OnAuthorization(AuthorizationFilterContext context)
        {

            ClaimsPrincipal claimUser = context.HttpContext.User;

            string idUsuario = claimUser.Claims
                .Where(c => c.Type == ClaimTypes.NameIdentifier)
                .Select(c => c.Value).SingleOrDefault();

            bool tiene_permiso = await _menuService.TienePermisoMenu(int.Parse(idUsuario),
                _controlador,
                _accion
                );

            if (!tiene_permiso)
            {
                context.Result = new RedirectToActionResult("Sinpermiso", "Home", null);
            }
        }
    }
    
}
