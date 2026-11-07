using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Vocup.ViewModels;
using Vocup.Views;

namespace Vocup.Android;

public class App : Vocup.App
{
    private MainViewModel? mainViewModel;

    public void OpenFile(IStorageFile file)
    {
        mainViewModel?.OpenFile(file);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        mainViewModel = new MainViewModel();

        if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewLifetime)
        {
            singleViewLifetime.MainView = new MainView
            {
                DataContext = mainViewModel
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
