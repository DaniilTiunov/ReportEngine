using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ReportEngine.App.AppHelpers;
using ReportEngine.App.Services.Automation.Route;
using ReportEngine.App.Services.Core;
using ReportEngine.App.ViewModels;
using ReportEngine.Contracts.Commands;
using ReportEngine.Contracts.Messages.Arguments;
using static System.Windows.Application;

namespace ReportEngine.App.Services.Automation.Handlers;

public class OpenProjectCommand : IKiparisCommand
{
    private readonly IServiceProvider _serviceProvider;

    public OpenProjectCommand(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    
    public string Name => new KiparisCommands(commandName: "open_project").CommandName;
    public async Task<JsonElement> ExecuteAsync(
        JsonElement? arguments,
        CancellationToken cancellationToken)
    {
        var args = arguments?.Deserialize<OpenProjectArguments>();

        var response = await BackgroundExecutor.RunAsync(async () =>
        {
            var projectId = args.ProjectId;

            var mainVm = _serviceProvider.GetRequiredService<MainWindowViewModel>();

            var project = mainVm.MainWindowModel.AllProjects
                .FirstOrDefault(p => p.Id == projectId);
            
            mainVm.MainWindowModel.SelectedProject = project;

            await mainVm.OnEditProjectCommandExecuted();
            
            return new { projectId };
            
        }, cancellationToken);

        return JsonSerializer.SerializeToElement(response);
    }
}