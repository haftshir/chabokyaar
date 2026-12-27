using System.IO;
using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels;
using Chabokyaar.UI.Modules;
using Chabokyaar.Application;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Queries;
using Microsoft.Extensions.DependencyInjection;
using WpfApp = System.Windows.Application;

namespace Chabokyaar.UI;

public partial class App : WpfApp
{
    private ServiceProvider? _provider;

    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Chabokyaar.UI", "startup.log");

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var dir = Path.GetDirectoryName(LogPath);
            if (dir is not null) Directory.CreateDirectory(dir);
            File.WriteAllText(LogPath, "=== STARTUP " + DateTime.UtcNow.ToString("O") + " ===\n");
        }
        catch
        {
            // ignore logging I/O failures
        }

        DispatcherUnhandledException += (_, args) =>
        {
            LogException("Dispatcher", args.Exception);
            MessageBox.Show(
                "خطای غیرمنتظره رخ داد:\n\n" + args.Exception.Message +
                "\n\nمسیر گزارش فنی:\n" + LogPath,
                "خطای سامانه",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                LogException("AppDomain", ex);
            }
        };

        try
        {
            LogMessage("STEP 1 — InitializeApp start");
            InitializeApp(e.Args);
            LogMessage("STEP 2 — InitializeApp done");
        }
        catch (Exception ex)
        {
            LogException("OnStartup", ex);
            ShowFatalError(ex);
        }
    }

    private void InitializeApp(string[] arguments)
    {
        try
        {
            ThemeService.Initialize(this);
        }
        catch (Exception ex)
        {
            LogException("ThemeService", ex);
        }

        var services = new ServiceCollection();
        services.AddCoreUIServices();
        services.AddChabokyaarApplication();
        var useDemoData = arguments.Contains("--demo", StringComparer.OrdinalIgnoreCase);
#if DEBUG
        useDemoData = !arguments.Contains("--empty", StringComparer.OrdinalIgnoreCase);
#endif
        services.AddChabokyaarInMemoryFakes(new InMemoryPlatformOptions { RegisteredBusiness = useDemoData, RichDemoData = useDemoData });
        services.AddAppShellViewModels();

        _provider = services.BuildServiceProvider();

        PageViewTemplates.Register(Resources, _provider.GetRequiredService<IPageRegistry>());
        var mainVm = _provider.GetRequiredService<MainViewModel>();
        mainVm.Initialize();
        Window window;
        try
        {
            var startup = _provider.GetRequiredService<IQueryHandler<GetStartupStatusQuery, StartupStatusDto>>();
            var status = startup.HandleAsync(new GetStartupStatusQuery()).GetAwaiter().GetResult();
            if (status.Destination is StartupDestination.SignIn or StartupDestination.Onboarding or StartupDestination.SelectFragranceDatabase)
            {
                var vm = ActivatorUtilities.CreateInstance<ViewModels.Platform.PlatformBootstrapViewModel>(_provider, mainVm);
                window = status.Destination switch
                {
                    StartupDestination.SignIn => new Views.PlatformLoginWindow { DataContext = vm },
                    StartupDestination.Onboarding => new Views.PlatformOnboardingWindow { DataContext = vm },
                    _ => new Views.PlatformBootstrapWindow { DataContext = vm }
                };
            }
            else
            {
                window = new MainWindow { DataContext = mainVm };
            }
        }
        catch (Exception ex)
        {
            LogException("MainWindow ctor", ex);
            window = CreateFallbackWindow(ex);
        }

        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();
        window.Activate();
        window.Focus();
    }

    private static Window CreateFallbackWindow(Exception ex)
    {
        return new Window
        {
            Title = "بازیابی پوسته",
            Width = 720,
            Height = 480,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            FlowDirection = FlowDirection.RightToLeft,
            Content = new ScrollViewer
            {
                Padding = new Thickness(24),
                Content = new TextBlock
                {
                    Text = "بارگذاری پنجرهٔ اصلی با خطا مواجه شد.\n\n" + ex.Message + "\n\nمسیر لاگ: " + LogPath,
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 14
                }
            }
        };
    }

    private static void ShowFatalError(Exception ex)
    {
        MessageBox.Show(
            "خطای راه‌اندازی برنامه:\n\n" + ex.Message + "\n\nمسیر لاگ:\n" + LogPath,
            "خطای راه‌اندازی",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        Current?.Shutdown(1);
    }

    private static void LogException(string scope, Exception ex)
    {
        try
        {
            File.AppendAllText(
                LogPath,
                "\n==== " + DateTime.UtcNow.ToString("O") + " [" + scope + "] ====\n" + ex + "\n");
        }
        catch
        {
            // ignore
        }
    }

    private static void LogMessage(string msg)
    {
        try
        {
            File.AppendAllText(
                LogPath,
                "[" + DateTime.UtcNow.ToString("HH:mm:ss.fff") + "] " + msg + "\n");
        }
        catch
        {
            // ignore
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        LogMessage("=== APP EXIT === exitCode=" + e.ApplicationExitCode);
        _provider?.Dispose();
        base.OnExit(e);
    }
}
