using Microsoft.JSInterop;

namespace LMS.Admin.Services;

public class LocalStorage(IJSRuntime jsRuntime)
{
    private readonly IJSRuntime _jsRuntime = jsRuntime;

    public async Task<T> GetValueAsync<T>(string key)
    {
        return await _jsRuntime.InvokeAsync<T>("window.localStorage.getItem", key);
    }

    public async Task SetValueAsync<T>(string key, T value)
    {
        await _jsRuntime.InvokeAsync<T>("window.localStorage.setItem", key, value);
    }

    public async Task ClearAsync()
    {
        await _jsRuntime.InvokeVoidAsync("window.localStorage.clear");
    }

    public async Task RemoveAsync(string key)
    {
        await _jsRuntime.InvokeVoidAsync("window.localStorage.remove", key);
    }
}