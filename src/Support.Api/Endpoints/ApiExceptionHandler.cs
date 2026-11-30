using Microsoft.AspNetCore.Diagnostics;

namespace Support.Api.Endpoints;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        if (ex is BadHttpRequestException badRequest) {
            await ApiErrors.Problem(badRequest.StatusCode, "Dữ liệu yêu cầu không hợp lệ.", "invalid_request").ExecuteAsync(ctx);
        } else {
            logger.LogError(ex, "Request failed. TraceId: {TraceId}", ctx.TraceIdentifier);
            await ApiErrors.Problem(500, "Không thể xử lý yêu cầu. Vui lòng thử lại sau.", "server_error").ExecuteAsync(ctx);
        }
        return true;
    }
}
