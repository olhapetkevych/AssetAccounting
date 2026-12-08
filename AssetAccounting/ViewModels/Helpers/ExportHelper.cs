using AssetAccounting.Services.UI;

namespace AssetAccounting.ViewModels.Helpers
{
    public sealed record ExportFormatSpec(
        string DialogTitle,
        string Filter,
        string DefaultExt,
        string FileNamePrefix,
        string SuccessTitle,
        string SuccessMessage);

    public static class ExportHelper
    {
        public static void Save(
            IDialogService dialogService,
            bool canExport,
            ExportFormatSpec spec,
            Action<string> writeFile,
            Action<string?>? onStatus = null)
        {
            if (!canExport)
                return;

            string defaultName = $"{spec.FileNamePrefix}_{DateTime.Now:yyyy-MM-dd}{spec.DefaultExt}";
            string? path = dialogService.ShowSaveFileDialog(spec.DialogTitle, spec.Filter, spec.DefaultExt, defaultName);

            if (string.IsNullOrWhiteSpace(path))
                return;

            try
            {
                writeFile(path);
                dialogService.ShowInfo(spec.SuccessMessage, spec.SuccessTitle);
                onStatus?.Invoke(spec.SuccessMessage);
            }
            catch (Exception ex)
            {
                string error = $"Не вдалося зберегти файл: {ex.Message}";
                onStatus?.Invoke(error);
                dialogService.ShowError(error, "Помилка експорту");
            }
        }
    }
}