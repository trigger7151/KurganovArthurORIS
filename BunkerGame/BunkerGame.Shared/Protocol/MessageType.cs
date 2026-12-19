namespace BunkerGame.Shared.Protocol;

public static class MessageType
{
    public const string Join = "Join";
    public const string SetReady = "SetReady";
    public const string RevealCard = "RevealCard";
    public const string ChatMessage = "ChatMessage";
    public const string CastVote = "CastVote";
    public const string RestartGame = "RestartGame";

    public const string Welcome = "Welcome";
    public const string GameState = "GameState";
    public const string PrivateHand = "PrivateHand";
    public const string ChatBroadcast = "ChatBroadcast";
    public const string TimerTick = "TimerTick";
    public const string VoteResult = "VoteResult";
    public const string GameOver = "GameOver";
    public const string Error = "Error";
}
