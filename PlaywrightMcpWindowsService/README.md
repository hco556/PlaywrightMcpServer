# Architecture overview

Windows Service → hosts the Playwright MCP HTTP server

Your Web API → sends HTTP requests to the service (localhost:5000 or custom port)

This avoids IIS restrictions and keeps Playwright running under a stable Windows user profile.

## 🛠️ Step 1 — Publish the MCP server as a standalone EXE
From the repo folder:

bash
dotnet publish -c Release -r win-x64 --self-contained true
This produces:

Code
bin\Release\net8.0\win-x64\publish\PlaywrightMcpServer.exe
## 🛠️ Step 2 — Create a Windows Service wrapper
You have two options:

# Option A — Use sc.exe to run the EXE directly as a service
This is the simplest.

cmd
sc create PlaywrightMcpServer binPath= "C:\Automation\PlaywrightMcpServer.exe --http --port 5000"
Then set the service to run under your automation Windows account:

Open Services.msc

Find PlaywrightMcpServer

Right‑click → Properties

Go to Log On

Select This account

Enter your automation Windows user + password

Start the service.

Pros:

Easiest

No extra code

Cons:

No graceful shutdown handling

No logging unless you add it manually

# Option B — Wrap the MCP server inside a .NET Worker Service
This gives you:

Logging

Health checks

Automatic restart

Clean shutdown

## 1. Create a Worker Service project
bash
dotnet new worker -n PlaywrightMcpWindowsService
## 2. Add a Process runner
csharp
public class McpHostService : BackgroundService
{
    private Process? _process;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "C:\\Automation\\PlaywrightMcpServer.exe",
            Arguments = "--http --port 5000",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        _process = Process.Start(psi);

        _process.OutputDataReceived += (_, e) => 
        {
            if (e.Data != null) Console.WriteLine(e.Data);
        };
        _process.BeginOutputReadLine();

        _process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) Console.WriteLine("ERR: " + e.Data);
        };
        _process.BeginErrorReadLine();

        stoppingToken.Register(() =>
        {
            try { _process?.Kill(true); } catch { }
        });

        return Task.CompletedTask;
    }
}
## 3. Register the service in Program.cs
csharp
using PlaywrightMcpWindowsService;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<McpHostService>();
builder.Services.AddWindowsService();

var host = builder.Build();
host.Run();
## 4. Publish the Worker Service
bash
dotnet publish -c Release -r win-x64 --self-contained true
## 5. Install as a Windows Service
cmd
sc create PlaywrightMcpWindowsService binPath= "C:\Automation\PlaywrightMcpWindowsService.exe"
Set the Log On user the same way as Option A.

# 🧪 Step 3 — Verify the service is running
Open a browser:

Code
http://localhost:5000/health
Expected response (from your open tab):

json
{ "status": "healthy", "version": "1.0.0" }

# 🧪 Step 4 — Call it from your Web API
Example:

csharp
var client = new HttpClient();
var result = await client.PostAsJsonAsync(
    "http://localhost:5000/tools/browser_fill_form",
    new {
        fields = new[] {
            new { name = "username", type = "textbox", ref = "#username", value = "helena" },
            new { name = "password", type = "textbox", ref = "#password", value = "secret" }
        }
    });
# 🧠 Comments
Playwright runs outside IIS, avoiding GUI restrictions

The MCP server provides a clean REST API for automation

The Windows Service ensures continuous uptime

Running under a fixed Windows user gives you a stable browser profile

Your Web API stays lightweight and safe
