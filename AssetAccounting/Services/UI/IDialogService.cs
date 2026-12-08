namespace AssetAccounting.Services.UI
{
    public interface IDialogService
    {
        string? ShowSaveFileDialog(string title, string filter, string defaultExt, string defaultFileName);
        void ShowInfo(string message, string title);
        void ShowError(string message, string title);
        bool ShowConfirmation(string message, string title);
    }
}