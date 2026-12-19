namespace BunkerGame.Client;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell())
        {
            Title = "Бункер",
            Width = 1040,
            Height = 720,
            MinimumWidth = 860,
            MinimumHeight = 600
        };
    }
}
