using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaVenta.BLL.Interfaces;
using System.Globalization;

namespace SistemaVenta.AplicacionWeb.Controllers
{


    [Authorize]
    public class IAController : Controller
    {
        private readonly IGeminiService _geminiService;
        private readonly IVentaService _ventaService;
        private readonly IDashBoardService _dashBoardService;

        public IAController(
            IGeminiService geminiService,
            IVentaService ventaService,
            IDashBoardService dashBoardService)
        {
            _geminiService = geminiService;
            _ventaService = ventaService;
            _dashBoardService = dashBoardService;
        }

        // Vista principal del asistente IA
        public IActionResult AsistenteIA()
        {
            return View();
        }

        // API para chat general
        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request)
        {
            if (string.IsNullOrEmpty(request.Mensaje))
                return BadRequest(new { success = false, mensaje = "El mensaje no puede estar vacío" });

            // Contexto del negocio para la IA
            string contexto = @"Eres el asistente de ventas de SERTEC INNOVA, una empresa de tecnología y servicios. 
Tu rol es ayudar con consultas sobre ventas, productos, estrategias comerciales y atención al cliente.
Responde siempre en español de forma profesional y amigable.
Si te preguntan por datos específicos de ventas, sugiere usar el botón 'Analizar Ventas del Mes' para obtener datos reales de la base de datos.

Consulta del usuario: ";

            var promptCompleto = contexto + request.Mensaje;
            var respuesta = await _geminiService.GenerarRespuestaAsync(promptCompleto);

            return Ok(new { success = true, respuesta });
        }
        // API para analizar ventas con datos reales
        [HttpPost]
        public async Task<IActionResult> AnalizarVentas([FromBody] AnalisisVentasRequest request)
        {
            try
            {
                // Formatear fechas para el servicio
                string fechaInicio = request.FechaInicio.ToString("dd/MM/yyyy");
                string fechaFin = request.FechaFin.ToString("dd/MM/yyyy");

                // Obtener ventas reales de la BD
                var ventas = await _ventaService.Historial("", fechaInicio, fechaFin);

                // Calcular totales
                decimal totalMonto = 0;
                decimal totalSubtotal = 0;
                decimal totalImpuesto = 0;
                int cantidadVentas = ventas.Count;

                foreach (var venta in ventas)
                {
                    if (decimal.TryParse(venta.Total?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal total))
                        totalMonto += total;

                    if (decimal.TryParse(venta.SubTotal?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal subtotal))
                        totalSubtotal += subtotal;

                    if (decimal.TryParse(venta.ImpuestoTotal?.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal impuesto))
                        totalImpuesto += impuesto;
                }

                decimal promedioVenta = cantidadVentas > 0 ? totalMonto / cantidadVentas : 0;

                // Construir resumen para la IA
                var datosVentas = $@"
=== DATOS DE VENTAS SERTEC INNOVA ===
Período: {fechaInicio} - {fechaFin}
Cantidad de Ventas: {cantidadVentas}
Subtotal: S/ {totalSubtotal:N2}
Impuestos: S/ {totalImpuesto:N2}
Total General: S/ {totalMonto:N2}
Promedio por Venta: S/ {promedioVenta:N2}
";

                // Si hay pocas ventas, agregar detalle
                if (cantidadVentas > 0 && cantidadVentas <= 20)
                {
                    datosVentas += "\n=== DETALLE DE VENTAS ===\n";
                    foreach (var venta in ventas.Take(10))
                    {
                        datosVentas += $"- {venta.FechaRegistro}: {venta.NombreCliente} - S/ {venta.Total}\n";
                    }
                }

                var analisis = await _geminiService.AnalizarVentasAsync(datosVentas);
                return Ok(new { success = true, analisis, cantidadVentas, totalMonto });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, mensaje = ex.Message });
            }
        }

        // API para generar descripción de producto
        [HttpPost]
        public async Task<IActionResult> GenerarDescripcion([FromBody] DescripcionProductoRequest request)
        {
            if (string.IsNullOrEmpty(request.NombreProducto))
                return BadRequest(new { success = false, mensaje = "El nombre del producto es requerido" });

            var descripcion = await _geminiService.GenerarDescripcionProductoAsync(
                request.NombreProducto,
                request.Caracteristicas ?? ""
            );

            return Ok(new { success = true, descripcion });
        }

        // API para sugerencias de productos
        [HttpPost]
        public async Task<IActionResult> SugerirProductos([FromBody] SugerenciaRequest request)
        {
            if (string.IsNullOrEmpty(request.Categoria))
                return BadRequest(new { success = false, mensaje = "La categoría es requerida" });

            var sugerencias = await _geminiService.SugerirProductosAsync(request.Categoria);
            return Ok(new { success = true, sugerencias });
        }

        // API para resumen rápido del dashboard
        [HttpPost]
        public async Task<IActionResult> ResumenDashboard()
        {
            try
            {
                // Obtener datos del dashboard
                int totalVentas = await _dashBoardService.TotalVentasUltimaSemana();
                string totalIngresos = await _dashBoardService.TotalIngresosUltimaSemana();
                int totalProductos = await _dashBoardService.TotalProductos();
                int totalCategorias = await _dashBoardService.TotalCategorias();

                var datosDashboard = $@"
=== RESUMEN DASHBOARD SERTEC INNOVA ===
Ventas última semana: {totalVentas}
Ingresos última semana: S/ {totalIngresos}
Total de productos activos: {totalProductos}
Total de categorías: {totalCategorias}
";

                var prompt = $@"Con base en estos datos del dashboard, proporciona un análisis breve y recomendaciones:

{datosDashboard}

Responde en español, de forma concisa y profesional.";

                var analisis = await _geminiService.GenerarRespuestaAsync(prompt);
                return Ok(new { success = true, analisis });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, mensaje = ex.Message });
            }
        }
    }

    // Modelos de Request
    public class ChatRequest
    {
        public string Mensaje { get; set; }
    }

    public class AnalisisVentasRequest
    {
        public DateTime FechaInicio { get; set; }
        public DateTime FechaFin { get; set; }
    }

    public class DescripcionProductoRequest
    {
        public string NombreProducto { get; set; }
        public string Caracteristicas { get; set; }
    }

    public class SugerenciaRequest
    {
        public string Categoria { get; set; }
    }
}