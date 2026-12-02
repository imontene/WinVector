using CommunityToolkit.Mvvm.Input;
using WinVector.Core.Bridge;
using WinVector.Core.Files;

namespace WinVector.Core.Shell;

/// <summary>Exportar el documento a otros formatos (issue #125: Iconify JSON).</summary>
public sealed partial class MainViewModel
{
    /// <summary>
    /// Exporta el documento como icono a un conjunto Iconify JSON: lo añade si el archivo ya es un
    /// conjunto, o crea uno nuevo. El documento no cambia ni de archivo ni de contenido.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSelectAll))]
    public async Task ExportIconifyAsync()
    {
        if (SelectedDocument is not { IsLoaded: true } document)
        {
            return;
        }

        var name = IconifyFile.ToIconName(document.FilePath ?? document.Title);
        var path = await _dialogs.PickIconifyFileAsync($"{name}.json");
        if (path is null)
        {
            return;
        }

        var fullPath = Path.GetFullPath(path);
        var fileName = Path.GetFileName(fullPath);
        IconifyIcon? icon = null;
        Enqueue(async () => icon = await SendAsync(BridgeCommands.DocumentExportIconify, new DocumentRef(document.DocumentId)));
        await _engineWork;
        if (icon is null)
        {
            await _dialogs.ShowErrorAsync(_texts.ExportFailedTitle, _texts.EngineUnavailable(fileName));
            return;
        }

        try
        {
            await IconifyFile.ExportAsync(fullPath, name, icon, DateTimeOffset.Now);
        }
        catch (NotIconifyFileException)
        {
            await _dialogs.ShowErrorAsync(_texts.ExportFailedTitle, _texts.NotIconifyFile(fileName));
            return;
        }
        catch (FileOperationException ex)
        {
            LogFileFailed("exportar", fullPath, ex.Kind, ex.Message);
            await _dialogs.ShowErrorAsync(_texts.ExportFailedTitle, _texts.FileError(ex.Kind, fileName));
            return;
        }

        // Vacío antes: el mismo aviso dos veces seguidas también se muestra.
        CanvasNotice = string.Empty;
        CanvasNotice = _texts.IconExported(name, fileName);
    }
}
