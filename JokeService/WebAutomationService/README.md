# Tutorial
https://learn.microsoft.com/en-us/dotnet/core/extensions/windows-service

# Install the service
Run the following command in an elevated command prompt to create the service:
```cmd
sc.exe create ".NET Joke Service" binpath= "C:\Users\hcopp\Documents\Work\playwright-dockerless-mcp\WebAutomationService\WebAutomationService\bin\Release\net9.0\win-x64\publish\win-x64\WebAutomationService.exe"
```
