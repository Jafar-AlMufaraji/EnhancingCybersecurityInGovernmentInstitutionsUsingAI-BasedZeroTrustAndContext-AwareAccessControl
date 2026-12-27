using AI_ZT_G.UI.Infrastructure;

namespace AI_ZT_G.UI.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly INavigationService _nav;

    public MainWindowViewModel(INavigationService nav)
    {
        _nav = nav;
        _nav.CurrentPageChanged += () => OnPropertyChanged(nameof(CurrentPage));
        _nav.NavigateTo<LoginViewModel>();
    }

    public ViewModelBase? CurrentPage => _nav.CurrentPage;
}
