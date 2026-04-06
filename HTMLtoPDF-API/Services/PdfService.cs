using HTMLtoPDF.API.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.tool.xml;
using iTextSharp.tool.xml.css;
using iTextSharp.tool.xml.html;
using iTextSharp.tool.xml.parser;
using iTextSharp.tool.xml.pipeline.css;
using iTextSharp.tool.xml.pipeline.end;
using iTextSharp.tool.xml.pipeline.html;
using System.Text;
using System.Text.RegularExpressions;

namespace HTMLtoPDF.API.Services;

public class PdfService : IPdfService
{
    private readonly ILogger<PdfService> _logger;

    public PdfService(ILogger<PdfService> logger)
    {
        _logger = logger;
    }

    public byte[] ConvertHtmlToPdf(PdfRequest request)
    {
        try
        {
            // Decodificar Base64
            string htmlContent;
            try
            {
                byte[] data = Convert.FromBase64String(request.HtmlContentBase64);
                htmlContent = Encoding.UTF8.GetString(data);
            }
            catch
            {
                htmlContent = request.HtmlContentBase64;
            }

            // Preparar diccionario de imágenes
            Dictionary<string, byte[]> imagenes = new Dictionary<string, byte[]>();

            // Generar el código de barras
            if (!string.IsNullOrEmpty(request.FileName))
            {
                try
                {
                    BarcodeLib.Barcode b = new BarcodeLib.Barcode();
                    b.IncludeLabel = false;
                    b.Alignment = BarcodeLib.AlignmentPositions.CENTER;

                    using (System.Drawing.Image barcodeImage = b.Encode(
                        BarcodeLib.TYPE.CODE128,
                        request.FileName,
                        System.Drawing.Color.Black,
                        System.Drawing.Color.White,
                        500, 50))
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            barcodeImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                            byte[] barcodeBytes = ms.ToArray();
                            imagenes.Add("barcode", barcodeBytes);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error generando código de barras");
                    imagenes.Add("barcode", new byte[0]);
                }
            }

            using (MemoryStream memoryStream = new MemoryStream())
            {
                // Configuración EXACTA como en VB.NET
                Document document = new Document(
                    PageSize.LETTER,
                    0,    // left
                    0,    // right
                    0,    // top
                    -15   // bottom
                );

                PdfWriter writer = PdfWriter.GetInstance(document, memoryStream);
                document.Open();

                // Configurar el proveedor de imágenes
                var htmlContext = new HtmlPipelineContext(new CssAppliersImpl(new XMLWorkerFontProvider()));
                htmlContext.SetTagFactory(Tags.GetHtmlTagProcessorFactory());
                htmlContext.SetImageProvider(new CustomImageProvider(imagenes));

                // Configurar CSS resolver
                var cssResolver = new StyleAttrCSSResolver();

                // Crear pipelines
                var pdfPipeline = new PdfWriterPipeline(document, writer);
                var htmlPipeline = new HtmlPipeline(htmlContext, pdfPipeline);
                var cssPipeline = new CssResolverPipeline(cssResolver, htmlPipeline);

                // Crear worker y parser
                var worker = new XMLWorker(cssPipeline, true);
                var parser = new XMLParser(worker);

                // CORREGIDO: Convertir string a Stream usando MemoryStream
                byte[] htmlBytes = Encoding.UTF8.GetBytes(htmlContent);
                using (MemoryStream htmlStream = new MemoryStream(htmlBytes))
                {
                    parser.Parse(htmlStream);
                }

                document.Close();
                writer.Close();

                return memoryStream.ToArray();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando PDF");
            throw;
        }
    }

    // Método con soporte CSS mejorado
    public byte[] ConvertHtmlToPdfWithCSS(PdfRequest request)
    {
        try
        {
            // Decodificar HTML
            string htmlContent;
            try
            {
                byte[] data = Convert.FromBase64String(request.HtmlContentBase64);
                htmlContent = Encoding.UTF8.GetString(data);
            }
            catch
            {
                htmlContent = request.HtmlContentBase64;
            }

            // Decodificar CSS si existe
            string cssContent = null;
            if (!string.IsNullOrEmpty(request.CssContent))
            {
                try
                {
                    byte[] cssData = Convert.FromBase64String(request.CssContent);
                    cssContent = Encoding.UTF8.GetString(cssData);
                }
                catch
                {
                    cssContent = request.CssContent;
                }
            }

            // Preparar imágenes
            Dictionary<string, byte[]> imagenes = new Dictionary<string, byte[]>();

            if (!string.IsNullOrEmpty(request.FileName))
            {
                try
                {
                    BarcodeLib.Barcode b = new BarcodeLib.Barcode();
                    b.IncludeLabel = false;
                    b.Alignment = BarcodeLib.AlignmentPositions.CENTER;

                    using (System.Drawing.Image barcodeImage = b.Encode(
                        BarcodeLib.TYPE.CODE128,
                        request.FileName,
                        System.Drawing.Color.Black,
                        System.Drawing.Color.White,
                        500, 50))
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            barcodeImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                            byte[] barcodeBytes = ms.ToArray();
                            imagenes.Add("barcode", barcodeBytes);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error generando código de barras");
                }
            }

            using (MemoryStream memoryStream = new MemoryStream())
            {
                // Configurar documento
                Document document = new Document(PageSize.LETTER, 0, 0, 0, -15);
                PdfWriter writer = PdfWriter.GetInstance(document, memoryStream);
                document.Open();

                // Configurar proveedor de imágenes personalizado
                var htmlContext = new HtmlPipelineContext(new CssAppliersImpl(new XMLWorkerFontProvider()));
                htmlContext.SetTagFactory(Tags.GetHtmlTagProcessorFactory());
                htmlContext.SetImageProvider(new CustomImageProvider(imagenes));

                // Configurar CSS resolver
                var cssResolver = new StyleAttrCSSResolver();
                if (!string.IsNullOrEmpty(cssContent))
                {
                    byte[] cssBytes = Encoding.UTF8.GetBytes(cssContent);
                    using (MemoryStream cssStream = new MemoryStream(cssBytes))
                    {
                        cssResolver.AddCss(cssContent, true);
                    }
                }

                // Crear pipelines
                var pdfPipeline = new PdfWriterPipeline(document, writer);
                var htmlPipeline = new HtmlPipeline(htmlContext, pdfPipeline);
                var cssPipeline = new CssResolverPipeline(cssResolver, htmlPipeline);

                // Crear worker y parser
                var worker = new XMLWorker(cssPipeline, true);
                var parser = new XMLParser(worker);

                // CORREGIDO: Convertir HTML a Stream
                byte[] htmlBytes = Encoding.UTF8.GetBytes(htmlContent);
                using (MemoryStream htmlStream = new MemoryStream(htmlBytes))
                {
                    parser.Parse(htmlStream);
                }

                document.Close();
                return memoryStream.ToArray();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando PDF con CSS");
            throw;
        }
    }

    // Método simple con XMLWorkerHelper (RECOMENDADO para mejor soporte CSS)
    public byte[] ConvertHtmlToPdfSimple(PdfRequest request)
    {
        try
        {
            // Decodificar Base64
            string htmlContent;
            try
            {
                byte[] data = Convert.FromBase64String(request.HtmlContentBase64);
                htmlContent = Encoding.UTF8.GetString(data);
            }
            catch
            {
                htmlContent = request.HtmlContentBase64;
            }

            using (MemoryStream memoryStream = new MemoryStream())
            {
                // Configuración EXACTA como en VB.NET
                Document document = new Document(PageSize.LETTER, 0, 0, 0, -15);
                PdfWriter writer = PdfWriter.GetInstance(document, memoryStream);
                document.Open();

                // Parsear HTML - usando StringReader (ESTE MÉTODO FUNCIONA MEJOR CON CSS)
                using (StringReader html = new StringReader(htmlContent))
                {
                    XMLWorkerHelper.GetInstance().ParseXHtml(writer, document, html);
                }

                document.Close();
                return memoryStream.ToArray();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando PDF simple");
            throw;
        }
    }

    // Método que incluye imágenes con XMLWorkerHelper (si necesitas el código de barras)
    public byte[] ConvertHtmlToPdfWithImages(PdfRequest request)
    {
        try
        {
            // Decodificar Base64
            string htmlContent;
            try
            {
                byte[] data = Convert.FromBase64String(request.HtmlContentBase64);
                htmlContent = Encoding.UTF8.GetString(data);
            }
            catch
            {
                htmlContent = request.HtmlContentBase64;
            }

            // Preparar diccionario de imágenes
            Dictionary<string, byte[]> imagenes = new Dictionary<string, byte[]>();

            // Generar el código de barras
            if (!string.IsNullOrEmpty(request.FileName))
            {
                try
                {
                    BarcodeLib.Barcode b = new BarcodeLib.Barcode();
                    b.IncludeLabel = false;
                    b.Alignment = BarcodeLib.AlignmentPositions.CENTER;

                    using (System.Drawing.Image barcodeImage = b.Encode(
                        BarcodeLib.TYPE.CODE128,
                        request.FileName,
                        System.Drawing.Color.Black,
                        System.Drawing.Color.White,
                        500, 100))
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            barcodeImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                            byte[] barcodeBytes = ms.ToArray();
                            imagenes.Add("barcode", barcodeBytes);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error generando código de barras");
                }
            }

            using (MemoryStream memoryStream = new MemoryStream())
            {
                // Configurar documento
                Document document = new Document(PageSize.LETTER, 0, 0, 0, -15);
                PdfWriter writer = PdfWriter.GetInstance(document, memoryStream);
                document.Open();

                // Configurar proveedor de imágenes
                var htmlContext = new HtmlPipelineContext(new CssAppliersImpl(new XMLWorkerFontProvider()));
                htmlContext.SetTagFactory(Tags.GetHtmlTagProcessorFactory());
                htmlContext.SetImageProvider(new CustomImageProvider(imagenes));

                var cssResolver = XMLWorkerHelper.GetInstance().GetDefaultCssResolver(true);
                var pdfPipeline = new PdfWriterPipeline(document, writer);
                var htmlPipeline = new HtmlPipeline(htmlContext, pdfPipeline);
                var cssPipeline = new CssResolverPipeline(cssResolver, htmlPipeline);

                var worker = new XMLWorker(cssPipeline, true);
                var parser = new XMLParser(worker);

                // Convertir HTML a Stream
                byte[] htmlBytes = Encoding.UTF8.GetBytes(htmlContent);
                using (MemoryStream htmlStream = new MemoryStream(htmlBytes))
                {
                    parser.Parse(htmlStream);
                }

                document.Close();
                return memoryStream.ToArray();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando PDF con imágenes");
            throw;
        }
    }
}

// Tu CustomImageProvider original
public class CustomImageProvider : AbstractImageProvider
{
    private Dictionary<string, byte[]> _imagenes;

    public CustomImageProvider(Dictionary<string, byte[]> imagenes)
    {
        _imagenes = imagenes ?? new Dictionary<string, byte[]>();
    }

    public override iTextSharp.text.Image Retrieve(string src)
    {
        Console.WriteLine("Solicitando imagen: " + src);

        src = src.Replace("img/", "").Trim().ToLower();

        if (_imagenes.ContainsKey(src))
        {
            byte[] imageBytes = _imagenes[src];
            if (imageBytes != null && imageBytes.Length > 0)
            {
                return iTextSharp.text.Image.GetInstance(imageBytes);
            }
        }

        return null;
    }

    public override string GetImageRootPath()
    {
        return "";
    }
}