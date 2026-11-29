var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
var app = builder.Build();
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

// Liveness only: this does not claim database or RabbitMQ connectivity.
app.MapGet("/health", () => Results.Ok(new {
    service = "Support.Api", status = "alive", stage = "foundation",
    databaseConnected = false, messagingConnected = false
}));
app.MapGet("/api/project", () => Results.Ok(new {
    name = "Hệ thống hỗ trợ yêu cầu khách hàng",
    milestone = "Ngày 1 — Bộ khung dự án",
    ticketWorkflowImplemented = false,
    nextStep = "Database và API tạo/xem yêu cầu"
}));
app.Run();
