using System;
using System.Collections.Generic;
using AI_ZT_G.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AI_ZT_G.UI.Infrastructure;

public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider _sp;
    private readonly Stack<ViewModelBase> _history = new();
    private ViewModelBase? _current;

    public NavigationService(IServiceProvider sp) => _sp = sp;

    public ViewModelBase? CurrentPage => _current;
    public bool CanGoBack => _history.Count > 0;
    public event Action? CurrentPageChanged;

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase =>
        NavigateTo(_sp.GetRequiredService<TViewModel>());

    public void NavigateTo(ViewModelBase viewModel)
    {
        if (_current is not null) _history.Push(_current);
        _current = viewModel;
        CurrentPageChanged?.Invoke();
    }

    public void GoBack()
    {
        if (_history.Count == 0) return;
        _current = _history.Pop();
        CurrentPageChanged?.Invoke();
    }
}
