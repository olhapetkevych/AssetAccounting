using AssetAccounting.Data;
using AssetAccounting.Views;
using System.Configuration;
using System.Data;
using System.Windows;

namespace AssetAccounting
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                using var db = DbContextConfiguration.CreateContext();
                DatabaseInitializer.Initialize(db);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Помилка ініціалізації бази даних: {ex.Message}",
                    "Помилка запуску",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown(-1);
                return;
            }

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }
    }

}
