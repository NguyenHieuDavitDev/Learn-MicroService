using Microsoft.AspNetCore.Mvc;
using Shared.ImportExport;

namespace Shared.ImportExport;

public static class TabularFileResult
{
    public static FileContentResult File(byte[] bytes, TabularFormat format, string baseFileName)
    {
        var ext = TabularFormatParser.FileExtension(format);
        var contentType = TabularFormatParser.ContentType(format);
        return new FileContentResult(bytes, contentType)
        {
            FileDownloadName = $"{baseFileName}.{ext}",
        };
    }
}
