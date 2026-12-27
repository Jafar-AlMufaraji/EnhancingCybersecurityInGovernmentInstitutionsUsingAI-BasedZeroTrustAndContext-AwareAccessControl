using System;
using AI_ZT_G.UI.ViewModels;

namespace AI_ZT_G.UI.Infrastructure;

public interface INavigationService
{
    ViewModelBase? CurrentPage { get; }
    event Action? CurrentPageChanged;

    void NavigateTo<TViewModel>() where TViewModel : ViewModelBase;
    void NavigateTo(ViewModelBase viewModel);
    void GoBack();
    bool CanGoBack { get; }
}
