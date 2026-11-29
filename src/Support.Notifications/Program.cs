using Support.Notifications;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new {
    service = "Support.Notifications", status = "alive",
    stage = "foundation", deliveryEnabled = false
}));
// Connectivity scaffold only. No ticket data, broadcasts or client-selected groups.
// Require authenticated users before enabling business notifications.
app.MapHub<TicketHub>("/hubs/tickets");
app.Run();
