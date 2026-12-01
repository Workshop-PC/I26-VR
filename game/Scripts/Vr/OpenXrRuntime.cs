using System.Text.Json;

namespace I76.Game.Vr;

/// <summary>
/// The OpenXR runtime's own name, for the BeG0nE logs' <c>runtime=</c> (Godot does not expose XrInstanceProperties.runtimeName). It is
/// read from the runtime's manifest: XR_RUNTIME_JSON when set (how the OpenXR Simulator is chosen per run), else Windows' active runtime.
/// Spaces are dropped, so the OpenXR Simulator ("OpenXR Simulator") logs as <c>OpenXRSimulator</c>, which the checkers file as a
/// simulator run ("sim" in the name); a headset's runtime as a headset run. Unknown gives "openxr", which they file as "VR, headset or
/// simulator not recorded". Pure .NET apart from the registry read.
/// </summary>
public static class OpenXrRuntime
{
    public const string Unknown = "openxr";

    public static string Name()
    {
        try
        {
            string? manifest = System.Environment.GetEnvironmentVariable("XR_RUNTIME_JSON");
            if (string.IsNullOrEmpty(manifest) && OperatingSystem.IsWindows())
                manifest = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Khronos\OpenXR\1", "ActiveRuntime", null) as string;
            if (string.IsNullOrEmpty(manifest) || !File.Exists(manifest)) return Unknown;
            return FromManifest(File.ReadAllText(manifest)) ?? Unknown;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return Unknown;
        }
    }

    /// <summary>The manifest's <c>runtime.name</c> with white space removed; null when it has none.</summary>
    public static string? FromManifest(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("runtime", out var rt) || rt.ValueKind != JsonValueKind.Object
                || !rt.TryGetProperty("name", out var n) || n.ValueKind != JsonValueKind.String)
                return null;
            string name = string.Concat(n.GetString()!.Where(c => !char.IsWhiteSpace(c)));
            return name.Length > 0 ? name : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
