# Build Notes

## Platform Requirements

This WPF application is **Windows-only** and cannot be built or run on macOS or Linux.

The project was created on macOS for demonstration purposes but must be built and run on a Windows machine.

## Building on Windows

To build this project on Windows:

1. **Install Prerequisites**:
   - .NET 8.0 SDK or later
   - Visual Studio 2022 (recommended) or Visual Studio Code with C# extension
   - WebView2 Runtime (usually pre-installed on Windows 10/11)

2. **Restore Packages**:
   ```bash
   dotnet restore
   ```

3. **Build**:
   ```bash
   dotnet build
   ```

4. **Run**:
   ```bash
   dotnet run
   ```

## Project Structure Verification

The project includes all necessary files:

### Core Files
- ✅ `CopilotChatApp.csproj` - Project file with WPF and required packages
- ✅ `appsettings.json` - Configuration for Azure AD and Direct Line
- ✅ `App.xaml` - Application definition
- ✅ `App.xaml.cs` - Application code-behind
- ✅ `MainWindow.xaml` - Main window UI
- ✅ `MainWindow.xaml.cs` - Main window logic with authentication

### Services
- ✅ `Services/AuthenticationService.cs` - Windows SSO and Azure AD token acquisition
- ✅ `Services/ConfigurationService.cs` - Configuration management

### Assets
- ✅ `Assets/webchat.html` - WebChat integration with token passing

### Documentation
- ✅ `README.md` - Complete setup and usage instructions

## Required NuGet Packages

The project references:
- `Microsoft.Identity.Client` (4.77.1) - MSAL for authentication
- `Microsoft.Web.WebView2` (1.0.2792.45) - WebView2 control
- `Newtonsoft.Json` (13.0.3) - JSON parsing

These will be automatically restored when building on Windows.

## Next Steps

To use this application:

1. Transfer the entire `wpf` folder to a Windows machine
2. Follow the setup instructions in `README.md`
3. Configure `appsettings.json` with your Azure AD and Copilot Studio credentials
4. Build and run the application

## Expected Behavior

When running on Windows with proper configuration:

1. App detects the current Windows user
2. Acquires Azure AD token using Windows Integrated Auth
3. Loads Copilot Studio webchat in WebView2
4. Passes user token to bot for SSO
5. User can chat with bot using their Windows credentials

## Verification Checklist

- [x] Project file created with correct SDK and target framework
- [x] All required NuGet packages referenced
- [x] XAML files created with proper structure
- [x] C# code files with Windows authentication logic
- [x] HTML file for WebChat integration
- [x] Configuration file template
- [x] Comprehensive documentation

The project is complete and ready to be built on a Windows machine.
