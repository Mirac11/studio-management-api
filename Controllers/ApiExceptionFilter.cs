using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Npgsql;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Geçersiz giriş, bulunamayan kayıt ve veritabanı hatasını farklı HTTP durumlarıyla döndürür.
public class ApiExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = context.Exception switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            ConflictException => StatusCodes.Status409Conflict,
            // Servis kontrolünü atlayan bir ilişki/benzersizlik ihlalini veritabanı yakalar (ikinci güvence).
            PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.UniqueViolation }
                => StatusCodes.Status409Conflict,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            NpgsqlException => StatusCodes.Status503ServiceUnavailable,
            _ => 0
        };
        // Tanınmayan hataları burada değiştirmeyiz; ASP.NET Core kendi hata akışını işletir.
        if (status == 0) return;
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Title = status switch
            {
                400 => "Giriş geçersiz.",
                404 => "Kayıt bulunamadı.",
                409 => "İşlem mevcut kayıtlarla çelişiyor.",
                _ => "Veritabanı işlemi tamamlanamadı."
            },
            Detail = status switch
            {
                503 => "Backend veritabanı bağlantısını ve şemasını kontrol edin.",
                409 when context.Exception is PostgresException => "Bu kayıt başka kayıtlarla ilişkili veya aynısı zaten var.",
                _ => context.Exception.Message
            }
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }
}
