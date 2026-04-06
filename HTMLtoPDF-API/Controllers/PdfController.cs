using Microsoft.AspNetCore.Mvc;
using HTMLtoPDF.API.Models;
using HTMLtoPDF.API.Services;
using System.Text;

namespace HTMLtoPDF.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PdfController : ControllerBase
{
    private readonly IPdfService _pdfService;
    private readonly ILogger<PdfController> _logger;
    private readonly IConfiguration _configuration;
    private readonly string _apiKey;

    public PdfController(
        IPdfService pdfService,
        ILogger<PdfController> logger,
        IConfiguration configuration)
    {
        _pdfService = pdfService;
        _logger = logger;
        _configuration = configuration;

        // Obtener API Key de configuración
        _apiKey = _configuration.GetValue<string>("ApiSettings:ApiKey");
    }

    [HttpPost("generate")]
    public IActionResult GeneratePdf([FromBody] PdfRequest request)
    {
        try
        {
            _logger.LogInformation("Recibida solicitud de PDF con Base64");

            // 1. Validar API Key
            if (!IsApiKeyValid())
            {
                return Unauthorized(new
                {
                    success = false,
                    error = "No autorizado",
                    message = "API Key inválida o no proporcionada"
                });
            }

            // 2. Validar contenido
            if (string.IsNullOrWhiteSpace(request.HtmlContentBase64))
            {
                return BadRequest(new
                {
                    success = false,
                    error = "El contenido HTML en Base64 es requerido"
                });
            }

            // 3. Generar PDF
            var pdfBytes = _pdfService.ConvertHtmlToPdf(request);

            // 4. Nombre del archivo
            var fileName = string.IsNullOrEmpty(request.FileName)
                ? $"documento-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf"
                : request.FileName;

            // 5. Headers de atribución AGPL
            Response.Headers.Append("X-Generator", "iTextSharp 5.5.13.4");
            Response.Headers.Append("X-License", "AGPL v3");
            Response.Headers.Append("X-Attribution", "https://github.com/itext/itextsharp");

            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando PDF");
            return StatusCode(500, new
            {
                success = false,
                error = "Error al generar PDF",
                message = ex.Message,
                suggestion = "Verifique que el Base64 sea válido y que el HTML esté bien formado"
            });
        }
    }

    private bool IsApiKeyValid()
    {
        // Si no hay API Key configurada, permitir acceso (solo para desarrollo)
        if (string.IsNullOrEmpty(_apiKey))
        {
            _logger.LogWarning("API Key no configurada - Acceso permitido (solo para desarrollo)");
            return true;
        }

        // Buscar API Key en múltiples ubicaciones
        string providedApiKey = null;

        // 1. En el header X-API-Key
        if (Request.Headers.TryGetValue("X-API-Key", out var headerApiKey))
        {
            providedApiKey = headerApiKey.FirstOrDefault();
        }
        // 2. En el query string
        else if (Request.Query.TryGetValue("api_key", out var queryApiKey))
        {
            providedApiKey = queryApiKey.FirstOrDefault();
        }
        // 3. En el cuerpo
        else if (!string.IsNullOrEmpty(Request.Headers["Authorization"]))
        {
            var authHeader = Request.Headers["Authorization"].FirstOrDefault();
            if (authHeader != null && authHeader.StartsWith("ApiKey "))
            {
                providedApiKey = authHeader.Substring(7);
            }
        }

        // Si no se proporcionó API Key
        if (string.IsNullOrEmpty(providedApiKey))
        {
            _logger.LogWarning("Intento de acceso sin API Key");
            return false;
        }

        // Validar que coincidan
        bool isValid = _apiKey.Equals(providedApiKey, StringComparison.Ordinal);

        if (!isValid)
        {
            _logger.LogWarning($"API Key inválida proporcionada: {MaskApiKey(providedApiKey)}");
        }

        return isValid;
    }

    private string MaskApiKey(string apiKey)
    {
        if (string.IsNullOrEmpty(apiKey) || apiKey.Length <= 8)
            return "***";

        return $"{apiKey.Substring(0, 4)}...{apiKey.Substring(apiKey.Length - 4)}";
    }
}