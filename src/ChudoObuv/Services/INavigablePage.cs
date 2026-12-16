namespace ChudoObuv.Services;

public interface INavigablePage
{
    string PageTitle { get; }
    void OnNavigatedTo();
}

public interface IBackAwarePage
{
    bool ConfirmLeave();
}
