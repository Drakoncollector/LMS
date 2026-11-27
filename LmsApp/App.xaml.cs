using System.Windows;
using LmsApp.Services;
using LmsApp.ViewModels;
using LmsApp.Views;

namespace LmsApp;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var repo = new AppRepository(new DataService());
        try { await repo.LoadAsync(); }
        catch (Exception ex) { MessageBox.Show("РћС€РёР±РєР° Р·Р°РіСЂСѓР·РєРё РґР°РЅРЅС‹С…: " + ex.Message); }

        var main = new MainWindow { DataContext = new MainViewModel(repo) };
        MainWindow = main;
        main.Show();
    }
}