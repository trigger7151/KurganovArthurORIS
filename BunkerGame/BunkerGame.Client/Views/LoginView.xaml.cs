namespace BunkerGame.Client.Views;

public partial class LoginView : ContentView
{
    public event Action<string, string, string>? ConnectRequested;

    public LoginView()
    {
        InitializeComponent();
    }

    public void SetConnectingState(bool isConnecting)
    {
        ConnectButton.IsEnabled = !isConnecting;
        ConnectIndicator.IsVisible = isConnecting;
        ConnectIndicator.IsRunning = isConnecting;
    }

    private void ConnectButton_Clicked(object? sender, EventArgs e)
    {
        string name = NameEntry.Text?.Trim() ?? string.Empty;
        string host = HostEntry.Text?.Trim() ?? "127.0.0.1";
        string portText = PortEntry.Text?.Trim() ?? "8888";
        ConnectRequested?.Invoke(name, host, portText);
    }
}
