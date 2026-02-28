using PlaywrightMcpWindowsService;

var builder = Host.CreateApplicationBuilder(args);
//builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<McpHostService>();
var host = builder.Build();
host.Run();
