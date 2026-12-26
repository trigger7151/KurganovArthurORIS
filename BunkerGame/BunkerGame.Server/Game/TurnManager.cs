using BunkerGame.Server.Models;

namespace BunkerGame.Server.Game;

public class TurnManager
{
    private List<string> _turnOrder = [];
    private int _turnIndex;

    public string? CurrentPlayerId { get; private set; }
    public int CardsRemaining { get; private set; }

    public void StartRound(List<ServerPlayer> alivePlayers, int cardsPerTurn)
    {
        _turnOrder = alivePlayers.Select(p => p.Id).ToList();
        _turnIndex = 0;

        if (_turnOrder.Count == 0)
        {
            Reset();
            return;
        }

        ServerPlayer firstPlayer = alivePlayers[0];
        int hiddenCount = firstPlayer.Hand.Count(c => !c.IsRevealed);
        CurrentPlayerId = firstPlayer.Id;
        CardsRemaining = Math.Min(cardsPerTurn, hiddenCount);
    }

    public void ConsumeCard()
    {
        CardsRemaining--;
    }

    public bool AdvanceToNextPlayer(List<ServerPlayer> allPlayers, int cardsPerTurn)
    {
        while (++_turnIndex < _turnOrder.Count)
        {
            string nextId = _turnOrder[_turnIndex];
            ServerPlayer? nextPlayer = allPlayers.FirstOrDefault(p => p.Id == nextId);
            if (nextPlayer is not null && nextPlayer.IsAlive && nextPlayer.IsConnected)
            {
                int hiddenCount = nextPlayer.Hand.Count(c => !c.IsRevealed);
                if (hiddenCount > 0)
                {
                    CurrentPlayerId = nextPlayer.Id;
                    CardsRemaining = Math.Min(cardsPerTurn, hiddenCount);
                    return true;
                }
            }
        }

        Reset();
        return false;
    }

    public void Reset()
    {
        _turnOrder.Clear();
        _turnIndex = 0;
        CurrentPlayerId = null;
        CardsRemaining = 0;
    }
}
