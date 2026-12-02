using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using WinVector.Core.Bridge;

namespace WinVector.Core.Files;

/// <summary>El archivo elegido no es un conjunto de iconos de Iconify: no se sobrescribe.</summary>
public sealed class NotIconifyFileException : Exception
{
    public NotIconifyFileException()
        : base("El archivo no es un conjunto de iconos de Iconify.")
    {
    }

    public NotIconifyFileException(string message)
        : base(message)
    {
    }

    public NotIconifyFileException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Exportar como Iconify JSON (issue #125): escribe un icono en un conjunto de Iconify
/// (https://iconify.design/docs/types/iconify-json.html). Si el archivo ya es un conjunto, el icono
/// se añade o se sustituye y el resto se conserva; si no existe, se crea un conjunto nuevo.
/// </summary>
public static partial class IconifyFile
{
    /// <summary>Letras con tilde y su letra sin ella, en el mismo orden.</summary>
    private const string Accented = "àáâãäåçèéêëìíîïñòóôõöùúûüýÿ";
    private const string Plain = "aaaaaaceeeeiiiinooooouuuuyy";

    /// <summary>Tamaño de los iconos de un conjunto que no dice el suyo.</summary>
    private const double DefaultSize = 16;

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        // Los cuerpos de los iconos son SVG: mejor legibles, sin escapar < > &.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Nombre válido para Iconify (minúsculas, números y guiones) a partir de un nombre de archivo:
    /// "Mi logo.svg" → "mi-logo", "Señal_ñ.svg" → "senal-n".
    /// </summary>
    public static string ToIconName(string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName ?? string.Empty).ToLowerInvariant();
        var plain = new StringBuilder();
        foreach (var character in stem.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            // Sin datos de globalización, Normalize no separa las tildes: las letras latinas más
            // comunes se pasan a mano.
            var index = Accented.IndexOf(character, StringComparison.Ordinal);
            plain.Append(index >= 0 ? Plain[index] : character);
        }

        var name = NonNameCharacters().Replace(plain.ToString(), "-").Trim('-');
        return name.Length > 0 ? name : "icono";
    }

    /// <summary>
    /// Añade o sustituye el icono en el texto de un conjunto y devuelve el texto nuevo. Sin texto,
    /// crea un conjunto con <paramref name="prefix"/>.
    /// </summary>
    /// <exception cref="NotIconifyFileException">El texto no es un conjunto de Iconify.</exception>
    public static string AddIcon(string? existing, string prefix, string name, IconifyIcon icon, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(icon);
        JsonObject set;
        if (string.IsNullOrWhiteSpace(existing))
        {
            set = new JsonObject { ["prefix"] = prefix, ["icons"] = new JsonObject() };
        }
        else
        {
            try
            {
                set = JsonNode.Parse(existing) as JsonObject ?? throw new NotIconifyFileException();
            }
            catch (JsonException ex)
            {
                throw new NotIconifyFileException("El archivo no es JSON válido.", ex);
            }

            if (set["prefix"] is not JsonValue prefixValue || prefixValue.GetValueKind() != JsonValueKind.String
                || set["icons"] is not JsonObject)
            {
                throw new NotIconifyFileException();
            }
        }

        var icons = (JsonObject)set["icons"]!;
        var defaultWidth = Size(set["width"]);
        var defaultHeight = Size(set["height"]);
        var entry = new JsonObject { ["body"] = icon.Body };
        if (icon.Left != 0)
        {
            entry["left"] = icon.Left;
        }

        if (icon.Top != 0)
        {
            entry["top"] = icon.Top;
        }

        if (icon.Width != defaultWidth)
        {
            entry["width"] = icon.Width;
        }

        if (icon.Height != defaultHeight)
        {
            entry["height"] = icon.Height;
        }

        icons[name] = entry;
        // En Iconify, un nombre es un icono o un alias, no las dos cosas.
        (set["aliases"] as JsonObject)?.Remove(name);
        set["lastModified"] = now.ToUnixTimeSeconds();
        return set.ToJsonString(WriteOptions) + "\n";
    }

    /// <summary>
    /// Escribe el icono en el archivo: lo añade a su conjunto si ya lo es, o crea uno nuevo con el
    /// nombre del archivo como prefijo.
    /// </summary>
    /// <exception cref="NotIconifyFileException">El archivo existe y no es un conjunto de Iconify.</exception>
    /// <exception cref="FileOperationException">No se pudo leer o escribir el archivo.</exception>
    public static async Task ExportAsync(string path, string name, IconifyIcon icon, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string? existing = null;
        if (File.Exists(path))
        {
            try
            {
                existing = await File.ReadAllTextAsync(path).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new FileOperationException(
                    ex is UnauthorizedAccessException ? FileErrorKind.AccessDenied : FileErrorKind.InUse, path, ex.Message, ex);
            }
        }

        var text = AddIcon(existing, ToIconName(path), name, icon, now);
        await SvgFile.WriteAsync(path, text, FileEncoding.Utf8).ConfigureAwait(false);
    }

    private static double Size(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<double>(out var size) && size > 0 ? size : DefaultSize;

    [System.Text.RegularExpressions.GeneratedRegex("[^a-z0-9]+")]
    private static partial System.Text.RegularExpressions.Regex NonNameCharacters();
}
