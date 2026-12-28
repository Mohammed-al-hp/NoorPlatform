using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace NoorPlatform.Api.Services.Printing;

/// <summary>
/// عند طلب نافذة المعاينة (ترويسة X-Noor-Embed) يُرسل الملف داخل JSON بدل ملف PDF صريح،
/// لأن برامج التحميل مثل Internet Download Manager تلتقط الملف الصريح فتبقى المعاينة فارغة.
/// بلا هذه الترويسة (تطبيق الهاتف مثلاً) يبقى الرد ملفاً عادياً.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class EmbeddedFileAttribute : ResultFilterAttribute
{
    public const string HeaderName = "X-Noor-Embed";

    public override void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is FileContentResult file && context.HttpContext.Request.Headers.ContainsKey(HeaderName))
            context.Result = new OkObjectResult(new { contentType = file.ContentType, content = Convert.ToBase64String(file.FileContents) });
    }
}
