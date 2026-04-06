using iTextSharp.text;
using iTextSharp.tool.xml.pipeline.html;
using System.Collections.Generic;

public class CustomImageProvider : AbstractImageProvider
{
    private Dictionary<string, byte[]> _imagenes;

    public CustomImageProvider(Dictionary<string, byte[]> imagenes)
    {
        _imagenes = imagenes;
    }

    public override Image Retrieve(string src)
    {
        Console.WriteLine("Solicitando imagen: " + src);

        src = src.Replace("img/", "").Trim().ToLower();

        if (_imagenes.ContainsKey(src))
        {
            return Image.GetInstance(_imagenes[src]);
        }

        return null;
    }

    public override string GetImageRootPath()
    {
        return "";
    }
}