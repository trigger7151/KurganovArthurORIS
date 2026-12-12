using DotAndGame.Models;
using DotAndGame.Services;
using System.Collections.ObjectModel;

namespace DotAndGame;

public partial class MainPage : ContentPage
{
    private readonly TcpChatClient _client = new();
    public ObservableCollection<Player> Players { get; }
    = new();


    public MainPage()
    {
        InitializeComponent();
        PlayersCollectionView.ItemsSource = Players;
    }

    private void GameGraphicsView_StartInteraction(object sender, TouchEventArgs e)
    {

    }
}
