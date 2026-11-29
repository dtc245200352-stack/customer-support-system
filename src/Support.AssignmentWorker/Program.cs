using Support.AssignmentWorker;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHostedService<AssignmentWorker>();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new {
    service = "Support.AssignmentWorker", status = "alive",
    stage = "foundation", consumerEnabled = false
}));
app.Run();
