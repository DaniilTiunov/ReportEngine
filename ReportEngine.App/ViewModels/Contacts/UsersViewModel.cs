using System.Collections.ObjectModel;
using ReportEngine.App.Services.Interfaces;
using ReportEngine.Domain.Enums;
using System.Windows.Input;
using ReportEngine.App.Commands;
using ReportEngine.App.Model.Contacts;
using ReportEngine.App.Services.Notification;
using ReportEngine.Domain.Entities;
using ReportEngine.Domain.Repositories.Interfaces;

namespace ReportEngine.App.ViewModels.Contacts;

public class UsersViewModel : BaseViewModel
{
    private readonly ExceptionService _exceptionService;
    private readonly IUserRepository _userRepository;
    private readonly INotificationService _notificationService;

    public SystemRole[] Roles { get; } = Enum.GetValues<SystemRole>();
    public ICommand NewUserCommand { get; private set; }

    public UsersViewModel(
        IUserRepository userRepository,
        ExceptionService exceptionService,
        INotificationService notificationService)
    {
        InitializeCommands();

        _userRepository = userRepository;
        _exceptionService = exceptionService;
        _notificationService = notificationService;
        LoadAllUsersAsync();
    }

    public UserModel CurrentUser { get; set; } = new();

    public ICommand ShowAllUsersCommand { get; set; }
    public ICommand AddNewUserCommand { get; set; }
    public ICommand SaveUserCommand { get; set; }

    public ICommand DeleteUserCommand { get; set; }

    public void InitializeCommands()
    {
        NewUserCommand = new RelayCommand(_ =>
        {
            CurrentUser.SelectedUser = null;
            CurrentUser.SelectedUser = new User { SystemRole = SystemRole.Guest };
        });
        ShowAllUsersCommand = new RelayCommand(OnShowAllUsersCommandExecuted, CanAllCommandsExecute);
        DeleteUserCommand = new RelayCommand(OnDeleteUserCommandExecuted, CanAllCommandsExecute);
        AddNewUserCommand = new RelayCommand(OnAddNewUserCommandExecuted, CanAllCommandsExecute);
        SaveUserCommand = new RelayCommand(OnSaveUserCommandExecuted, CanAllCommandsExecute);
    }

    public bool CanAllCommandsExecute(object p)
    {
        return true;
    }

    public async void OnShowAllUsersCommandExecuted(object p)
    {
        await LoadAllUsersAsync();
    }

    public async void OnDeleteUserCommandExecuted(object e)
    {
        if (CurrentUser.SelectedUser is { Id: > 0 } &&
            _notificationService.ShowConfirmation("Удалить выбранного пользователя?", "Удаление пользователя"))
            await DeleteSelectedUserAsync();
    }

    public async void OnAddNewUserCommandExecuted(object p)
    {
        await AddNewUserAsync();
    }

    public async void OnSaveUserCommandExecuted(object e)
    {
        if (CurrentUser.SelectedUser == null) return;
        if (CurrentUser.SelectedUser.Id == 0) await AddNewUserAsync();
        else await SaveUsersChangesAsync();
    }


    private async Task LoadAllUsersAsync()
    {
        await _exceptionService.SafeExecuteAsync(async () =>
        {
            var users = await _userRepository.GetAllAsync();
            CurrentUser.AllUsers = new ObservableCollection<User>(users);
        });
    }

    private async Task DeleteSelectedUserAsync()
    {
        await _exceptionService.SafeExecuteAsync(async () =>
        {
            if (CurrentUser.SelectedUser != null)
            {
                await _userRepository.DeleteAsync(CurrentUser.SelectedUser);
                CurrentUser.AllUsers.Remove(CurrentUser.SelectedUser);
                CurrentUser.SelectedUser = null;
            }
        });
    }

    private async Task AddNewUserAsync()
    {
        await _exceptionService.SafeExecuteAsync(async () =>
        {
            var newUser = CurrentUser.CreateNewUser();
            await _userRepository.AddAsync(newUser);
            CurrentUser.AllUsers.Add(newUser);
            CurrentUser.SelectedUser = newUser;
            _notificationService.ShowInfo("Пользователь добавлен");
        });
    }

    private async Task SaveUsersChangesAsync()
    {
        await _exceptionService.SafeExecuteAsync(async () =>
        {
            if (CurrentUser.SelectedUser != null)
            {
                await _userRepository.UpdateAsync(CurrentUser.SelectedUser);
                var user = CurrentUser.SelectedUser;
                var index = CurrentUser.AllUsers.IndexOf(user);
                if (index >= 0) CurrentUser.AllUsers[index] = user;
                _notificationService.ShowInfo("Изменения сохранены");
            }
        });
    }
}
