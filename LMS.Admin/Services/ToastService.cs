using LMS.Admin.Enums;

namespace LMS.Admin.Services;

public class ToastService
{
    public event Action<string, ToastTypes, int>? OnShow;

    public void ShowToast(string message, ToastTypes type = ToastTypes.Info, int duration = 5000)
    {
        if (string.IsNullOrWhiteSpace(message))
            message = "An error occurred.";
        OnShow?.Invoke(message, type, duration);
    }

    public void ShowSuccess(string message, int duration = 5000) =>
        ShowToast(message, ToastTypes.Success, duration);

    public void ShowError(string message, int duration = 5000) =>
        ShowToast(message, ToastTypes.Error, duration);

    public void ShowWarning(string message, int duration = 5000) =>
        ShowToast(message, ToastTypes.Warning, duration);

    public void ShowInfo(string message, int duration = 5000) =>
        ShowToast(message, ToastTypes.Info, duration);
}