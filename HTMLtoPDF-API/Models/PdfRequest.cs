using System.Text.Json.Serialization;

namespace HTMLtoPDF.API.Models;

public class PdfRequest
{
    [JsonPropertyName("htmlContentBase64")]
    public string HtmlContentBase64 { get; set; } = string.Empty;

    [JsonPropertyName("fileName")]
    public string? FileName { get; set; }
    public string CssContent { get; set; } 
    public string? ApiKey { get; internal set; }

    //[JsonPropertyName("orientation")]
    //public string Orientation { get; set; } = "Portrait";

    //[JsonPropertyName("pageSize")]
    //public string PageSize { get; set; } = "A4";

    //[JsonPropertyName("margins")]
    //public PdfMargins? Margins { get; set; }
}

public class PdfMargins
{
    [JsonPropertyName("top")]
    public float Top { get; set; } = 0;

    [JsonPropertyName("right")]
    public float Right { get; set; } = 0;

    [JsonPropertyName("bottom")]
    public float Bottom { get; set; } = 0;

    [JsonPropertyName("left")]
    public float Left { get; set; } = -15;
}