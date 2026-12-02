using System.Text.Json.Nodes;
using WinVector.Core.Bridge;
using WinVector.Core.Files;

namespace WinVector.Core.Tests.Files;

/// <summary>Exportar como Iconify JSON (issue #125).</summary>
[TestClass]
public sealed class IconifyFileTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);

    private static IconifyIcon Icon(double width = 24, double height = 24, double left = 0, double top = 0) =>
        new("d1", "<path d=\"M0 0h24v24z\"/>", left, top, width, height);

    [TestMethod]
    [DataRow("Mi logo.svg", "mi-logo")]
    [DataRow("Señal_Ñandú 2.svg", "senal-nandu-2")]
    [DataRow("--Ya--Bien--", "ya-bien")]
    [DataRow("¿¿??.svg", "icono")]
    public void ElNombreSigueLasReglasDeIconify(string fileName, string expected) =>
        Assert.AreEqual(expected, IconifyFile.ToIconName(fileName));

    [TestMethod]
    public void UnConjuntoNuevoLlevaElPrefijoYElIcono()
    {
        var set = JsonNode.Parse(IconifyFile.AddIcon(null, "mis-iconos", "logo", Icon(left: 2, top: -1), Now))!;
        Assert.AreEqual("mis-iconos", (string?)set["prefix"]);
        var logo = set["icons"]!["logo"]!;
        Assert.AreEqual("<path d=\"M0 0h24v24z\"/>", (string?)logo["body"]);
        Assert.AreEqual(24, (double?)logo["width"]);
        Assert.AreEqual(2, (double?)logo["left"]);
        Assert.AreEqual(-1, (double?)logo["top"]);
        Assert.AreEqual(1_800_000_000, (long?)set["lastModified"]);
    }

    [TestMethod]
    public void EnUnConjuntoExistenteSeAnadeOSustituyeYSeConservaLoDemas()
    {
        const string Existing = """
            {
              "prefix": "marca",
              "info": { "name": "Marca", "license": { "title": "MIT" } },
              "width": 24,
              "height": 24,
              "icons": { "otro": { "body": "<circle r=\"2\"/>" }, "logo": { "body": "viejo" } },
              "aliases": { "logo": { "parent": "otro" }, "alias": { "parent": "otro" } }
            }
            """;
        var text = IconifyFile.AddIcon(Existing, "no-se-usa", "logo", Icon(), Now);
        var set = JsonNode.Parse(text)!;
        Assert.AreEqual("marca", (string?)set["prefix"]);
        Assert.AreEqual("Marca", (string?)set["info"]!["name"]);
        Assert.AreEqual("<circle r=\"2\"/>", (string?)set["icons"]!["otro"]!["body"]);
        // Mismo tamaño que el del conjunto: no se repite.
        Assert.IsNull(set["icons"]!["logo"]!["width"]);
        Assert.AreEqual("<path d=\"M0 0h24v24z\"/>", (string?)set["icons"]!["logo"]!["body"]);
        Assert.IsNull(set["aliases"]!["logo"], "Un nombre no puede ser icono y alias a la vez.");
        Assert.IsNotNull(set["aliases"]!["alias"]);
        // El SVG se lee tal cual, sin escapar < y >.
        StringAssert.Contains(text, "<path d=\\\"M0 0h24v24z\\\"/>");
    }

    [TestMethod]
    [DataRow("{ \"name\": \"paquete\", \"version\": \"1.0.0\" }")]
    [DataRow("[1, 2, 3]")]
    [DataRow("esto no es JSON")]
    [DataRow("{ \"prefix\": 3, \"icons\": {} }")]
    public void UnArchivoQueNoEsUnConjuntoNoSeSobrescribe(string existing) =>
        Assert.ThrowsExactly<NotIconifyFileException>(() => IconifyFile.AddIcon(existing, "x", "logo", Icon(), Now));

    [TestMethod]
    public async Task ExportarDosIconosAlMismoArchivoDejaLosDos()
    {
        var folder = Path.Combine(Path.GetTempPath(), "winvector-iconify-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "Mis Iconos.json");
            await IconifyFile.ExportAsync(path, "uno", Icon(), Now);
            await IconifyFile.ExportAsync(path, "dos", Icon(16, 16), Now);
            var set = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
            Assert.AreEqual("mis-iconos", (string?)set["prefix"]);
            Assert.IsNotNull(set["icons"]!["uno"]);
            Assert.IsNull(set["icons"]!["dos"]!["width"], "16 es el tamaño por defecto de Iconify.");

            var other = Path.Combine(folder, "paquete.json");
            await File.WriteAllTextAsync(other, "{\"name\":\"paquete\"}");
            await Assert.ThrowsExactlyAsync<NotIconifyFileException>(() => IconifyFile.ExportAsync(other, "uno", Icon(), Now));
            Assert.AreEqual("{\"name\":\"paquete\"}", await File.ReadAllTextAsync(other));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
