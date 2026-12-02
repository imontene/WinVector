using System.Text.Json.Nodes;
using WinVector.Core.Bridge;
using WinVector.Core.Shell;
using WinVector.Core.Tests.Bridge;

namespace WinVector.Core.Tests.Shell;

/// <summary>Archivo > Exportar como Iconify JSON (issue #125).</summary>
[TestClass]
public sealed class MainViewModelExportTests : IDisposable
{
    private readonly FakeBridgeTransport _transport = new();
    private readonly BridgeClient _bridge;
    private readonly IDisposable _attachment;
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _viewModel;
    private readonly FakeEngine _engine;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "winvector-export-" + Guid.NewGuid().ToString("N"));

    public MainViewModelExportTests()
    {
        _viewModel = new MainViewModel(TestTexts.Instance, _dialogs);
        _bridge = new BridgeClient(_transport);
        _attachment = _viewModel.AttachBridge(_bridge);
        _engine = new FakeEngine(_transport);
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        _attachment.Dispose();
        _bridge.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private async Task ReadyAsync()
    {
        _engine.Ready();
        await _viewModel.EngineWork;
    }

    [TestMethod]
    public async Task ExportaElIconoConElNombreDelDocumentoYLoAnuncia()
    {
        await ReadyAsync();
        var path = Path.Combine(_folder, "iconos.json");
        _dialogs.SavePaths.Enqueue(path);
        Assert.IsTrue(_viewModel.ExportIconifyCommand.CanExecute(null));

        await _viewModel.ExportIconifyAsync();

        Assert.IsTrue(_engine.Commands.Contains("document.exportIconify d1"));
        StringAssert.StartsWith(_dialogs.Calls.Last(), "exportar iconify ");
        var set = JsonNode.Parse(await File.ReadAllTextAsync(path))!;
        Assert.AreEqual("iconos", (string?)set["prefix"]);
        var name = ((JsonObject)set["icons"]!).Single().Key;
        Assert.AreEqual($"{name} → iconos.json", _viewModel.CanvasNotice);
        Assert.IsTrue(_viewModel.Commands.All.Any(c => c.Id == "export-iconify"));
    }

    [TestMethod]
    public async Task CancelarNoExportaYUnArchivoQueNoEsIconifySeExplica()
    {
        await ReadyAsync();
        await _viewModel.ExportIconifyAsync();
        Assert.IsFalse(_engine.Commands.Contains("document.exportIconify d1"));

        var other = Path.Combine(_folder, "paquete.json");
        await File.WriteAllTextAsync(other, "{\"name\":\"paquete\"}");
        _dialogs.SavePaths.Enqueue(other);
        await _viewModel.ExportIconifyAsync();
        Assert.AreEqual(("No se pudo exportar", "No es Iconify: paquete.json"), _dialogs.Errors.Single());
        Assert.AreEqual("{\"name\":\"paquete\"}", await File.ReadAllTextAsync(other));
    }
}
