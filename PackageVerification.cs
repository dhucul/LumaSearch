using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

namespace LumaSearch;

public static class PackageVerification
{
    public static void Verify(string directory)
    {
        directory = Path.GetFullPath(directory);
        var assembly = Assembly.LoadFile(Path.Combine(directory, "LumaSearch.dll"));
        var manifest = ExecutableManifest.Read(Path.Combine(directory, "LumaSearch.exe"));
        XNamespace assemblyNamespace = "urn:schemas-microsoft-com:asm.v1";
        XNamespace securityNamespace = "urn:schemas-microsoft-com:asm.v3";
        string? version = (string?)manifest.Root?.Element(assemblyNamespace + "assemblyIdentity")?.Attribute("version");
        if (version != assembly.GetName().Version?.ToString())
            throw new InvalidOperationException("Manifest and assembly versions differ.");
        if ((string?)manifest.Descendants(securityNamespace + "requestedExecutionLevel").SingleOrDefault()?.Attribute("level") != "requireAdministrator")
            throw new InvalidOperationException("The application must request administrator privileges.");
        if (assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration != "Release" ||
            assembly.GetCustomAttribute<DebuggableAttribute>()?.IsJITOptimizerDisabled == true)
            throw new InvalidOperationException("An optimized Release build is required.");
        foreach (string file in new[] { "LumaSearch.exe", "coreclr.dll", "hostfxr.dll", "PresentationFramework.dll" })
            if (!File.Exists(Path.Combine(directory, file))) throw new FileNotFoundException("Incomplete installer payload: " + file);
        if (Directory.EnumerateFiles(directory, "*.pdb", SearchOption.AllDirectories).Any())
            throw new InvalidOperationException("Debug symbols cannot be included in the installer payload.");
        using var runtime = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "LumaSearch.runtimeconfig.json")));
        if (!runtime.RootElement.GetProperty("runtimeOptions").TryGetProperty("includedFrameworks", out _))
            throw new InvalidOperationException("A self-contained installer payload is required.");
    }
}
