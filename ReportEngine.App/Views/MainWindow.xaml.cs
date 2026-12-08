using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using MahApps.Metro.Controls;
using Microsoft.Extensions.DependencyInjection;
using ReportEngine.App.Services.Notification;
using ReportEngine.App.Services.Theming;
using ReportEngine.App.ViewModels;
using ReportEngine.App.Views.Controls;
using ReportEngine.App.Views.Windows;
using ReportEngine.Domain.Entities;
using ReportEngine.Shared.Config.Directory;
using ReportEngine.Shared.Config.Models;
using AboutProgram = ReportEngine.App.Views.Windows.AboutProgram;

namespace ReportEngine.App.Views;

public partial class MainWindow : MetroWindow //Это так называемый "Code Behind" файл для MainWindow.xaml
{
    private readonly ExceptionService _exceptionService;
    private readonly MainWindowViewModel _mainViewModel;
    private readonly IServiceProvider _serviceProvider;
    private readonly IThemeService _themeService;
    private ICollectionView _projectsView;

    public MainWindow(
        MainWindowViewModel mainViewModel,
        IServiceProvider serviceProvider,
        ExceptionService exceptionService,
        IThemeService themeService)
    {
        InitializeComponent();
        DataContext = mainViewModel;
        _mainViewModel = mainViewModel;
        _serviceProvider = serviceProvider;
        _exceptionService = exceptionService;
        _themeService = themeService;

        SetWindowTitle();

        Loaded += MainWindow_Loaded;
    }

    private void SetWindowTitle()
    {
        try
        {
            var filePath = DirectoryHelper.GetUpdateInfoPath();
            if (File.Exists(filePath))
            {
                var json = File.ReadAllText(filePath);
                var options = new JsonSerializerOptions
                {
                    Converters = { new JsonStringEnumConverter() }
                };
                var updates = JsonSerializer.Deserialize<List<UpdateInfo>>(json, options);
                var update = updates?.FirstOrDefault();

                if (update != null)
                {
                    Title = $"КИПАРИС:PCM v{update.Version} ({update.Channel})";
                    return;
                }
            }
        }
        catch
        {
        }

        Title = "КИПАРИС:PCM";
    }

    // Событие загрузки окна
    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _exceptionService.SafeExecuteAsync(async () =>
        {
            MainWindow_StartUpState();

            if (Startup.CanConnect) await _mainViewModel.ShowAllProjectsAsync();

            _projectsView = CollectionViewSource.GetDefaultView(
                _mainViewModel.MainWindowModel.AllProjects);

            _projectsView.SortDescriptions.Add(new SortDescription("Status", ListSortDirection.Descending));
            
            MainDataGrid.ItemsSource = _projectsView;
            
        });
    }

    private async void MainDataGrid_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        await _mainViewModel.OnEditProjectCommandExecuted();
    }

    private void MainDataGrid_OnPreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is not DependencyObject source ||
            ItemsControl.ContainerFromElement(MainDataGrid, source) is not DataGridRow row ||
            MainDataGrid.ContextMenu is not { } menu)
        {
            return;
        }

        // Select the clicked project before commands evaluate their target.
        MainDataGrid.SelectedItem = row.Item;
        row.Focus();
        menu.PlacementTarget = MainDataGrid;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
        // Prevent a cell's text control from opening its editing menu.
        e.Handled = true;
    }

    private void ShowAboutProgram(object sender, RoutedEventArgs e) //Просто простые синхронные операции
    {
        var aboutWindow = new AboutProgram(_exceptionService);
        aboutWindow.Show();
    }

    private void ShowUpdateIndo(object sender, RoutedEventArgs e)
    {
        var updateInfo = new UpdateInfoView(_exceptionService);
        updateInfo.Show();
    }

    private void ShowCalculator(object sender, RoutedEventArgs e)
    {
        Process.Start("calc.exe");
    }

    private void ShowNotepad(object sender, RoutedEventArgs e)
    {
        Process.Start("notepad.exe");
    }

    private void ChangeDarkTheme(object sender, RoutedEventArgs e)
    {
        _themeService.ApplyTheme(AppTheme.Dark);
    }

    private void StandardTheme(object sender, RoutedEventArgs e)
    {
        _themeService.ApplyTheme(AppTheme.Light);
    }

    private void MangoParadiseTheme(object sender, RoutedEventArgs e)
    {
        _themeService.ApplyTheme(AppTheme.MangoParadise);
    }

    private void BubbleGumTheme(object sender, RoutedEventArgs e)
    {
        _themeService.ApplyTheme(AppTheme.BubbleGum);
    }

    private void MainWindow_StartUpState()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left;
        Top = area.Top;
        Width = area.Width;
        Height = area.Height;
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_projectsView == null)
            return;

        var query = SearchTextBox.Text.Trim().ToLower();

        if (string.IsNullOrEmpty(query))
            _projectsView.Filter = null;
        else
            _projectsView.Filter = obj =>
            {
                if (obj is ProjectInfo prj)
                {
                    var companyMatch = !string.IsNullOrEmpty(prj.Company) && prj.Company.ToLower().Contains(query);
                    var objectMatch = !string.IsNullOrEmpty(prj.Object) && prj.Object.ToLower().Contains(query);
                    return companyMatch || objectMatch;
                }

                return false;
            };

        _projectsView.Refresh();
    }

    private void OpenLogger_Click(object sender, RoutedEventArgs e)
    {
        if (LogContainer.Visibility == Visibility.Collapsed)
        {
            LogContainer.Visibility = Visibility.Visible;

            if (LogHost.Content == null)
            {
                var logView = _serviceProvider.GetRequiredService<AppLogsView>();
                LogHost.Content = logView;
            }
        }
        else
        {
            LogContainer.Visibility = Visibility.Collapsed;
        }
    }
}
