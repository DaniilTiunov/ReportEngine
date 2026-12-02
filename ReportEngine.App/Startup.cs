using System.Globalization;
using System.Windows;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using ReportEngine.App.Views;
using ReportEngine.Domain.Database.Context;
using ReportEngine.Domain.Store;
using Serilog;

namespace ReportEngine.App;

public static class Startup
{
    private static Mutex _mutex;

    public static bool CanConnect;

    [STAThread]
    public static void Main()
    {
        _mutex = new Mutex(true, "Global\\ReportEngineApp", 
            out var createdNew);

        if (!createdNew)
        {
            MessageBox.Show("Приложение уже запущено", "Ошибка", 
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            SetCulture();

            SplashManager.Start();

            SplashManager.SetStatus(
                "Сборка хоста...");

            var host = HostFactory.BuildHost();

            SplashManager.SetStatus(
                "Регистрация контекста данных...");

            var context =
                host.Services.GetRequiredService<ReAppContext>();

            SplashManager.SetStatus(
                "Инициализация приложения...");

            var app =
                host.Services.GetRequiredService<App>();

            SplashManager.SetStatus(
                "Проверка подключения к БД...");

            CanConnect = context.Database.CanConnect();

            if (CanConnect)
            {
                SplashManager.SetStatus(
                    "Загрузка необходимых данных из базы данных...");

                host.Services
                    .GetRequiredService<ParametersStore>()
                    .LoadSettingsDataAsync()
                    .GetAwaiter()
                    .GetResult();
            }

            SplashManager.SetStatus(
                "Запуск приложения...");
            
            SplashManager.Close();

            _ = host.StartAsync();

            app.Run();
            Log.Information("Приложение запущено");

            // using var aiAgent = StartAiAgent();
            // try
            // {
            //     app.Run();
            // }
            // finally
            // {
            //     StopAiAgent(aiAgent);
            // }
        }
        catch (Exception ex)
        {
            ShowErrorWindow(ex.Message);
            Log.Fatal($"Ошибка запуска {ex.Message}");
        }
        finally
        {
            ReleaseMutex();
            DisposeMutex();
            Log.CloseAndFlush();
        }
    }
    
    private static Process? StartAiAgent()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "AiAgent");
        var executable = Path.Combine(directory, "AiAgent.Control.exe");
        if (!File.Exists(executable))
        {
            Log.Warning("Веб-сервер AiAgent не найден по пути {Path}", executable);
            return null;
        }

        try
        {
            return Process.Start(new ProcessStartInfo(executable)
            {
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                ArgumentList = { "--urls", "http://127.0.0.1:5000" }
            });
        }
        catch (Win32Exception ex)
        {
            Log.Warning(ex, "Не удалось запустить веб-сервер AiAgent");
            return null;
        }
    }

    private static void StopAiAgent(Process? process)
    {
        if (process is null)
            return;

        try
        {
            if (!process.HasExited)
                process.Kill();

            if (!process.WaitForExit(3000))
                Log.Warning("Веб-сервер AiAgent не завершился за 3 секунды");
        }
        catch (InvalidOperationException) when (process.HasExited)
        {
        }
        catch (Win32Exception ex)
        {
            Log.Warning(ex, "Не удалось остановить веб-сервер AiAgent");
        }
    }

    private static void SetCulture()
    {
        var culture = new CultureInfo("ru-RU");

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;
    }

    private static void ShowErrorWindow(string errorMessage)
    {
        try
        {
            MessageBox.Show(
                errorMessage,
                "Ошибка запуска",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"КРИТИЧЕСКАЯ ОШИБКА: {errorMessage}");
            Console.WriteLine($"Ошибка при показе окна: {ex.Message}");
        }
    }


    public static void ReleaseMutex()
    {
        _mutex?.ReleaseMutex();
    }

    public static void DisposeMutex()
    {
        if (_mutex != null)
        {
            _mutex.Close();
            _mutex.Dispose();
            _mutex = null;
        }
    }
}
