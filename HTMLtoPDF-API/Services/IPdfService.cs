using HTMLtoPDF.API.Models;

namespace HTMLtoPDF.API.Services;

public interface IPdfService
{
    byte[] ConvertHtmlToPdf(PdfRequest request);
}