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
            Width = 760,
            Height = 480,
            MinimumWidth = 480,
            MinimumHeight = 320
        };
    }
}
