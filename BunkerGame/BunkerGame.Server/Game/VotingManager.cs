using BunkerGame.Server.Models;
using BunkerGame.Shared.Protocol.Payloads;

namespace BunkerGame.Server.Game;

public class VotingManager
{
    private readonly Dictionary<string, string> _votes = new();
    private List<string> _candidateIds = [];

    public IReadOnlyList<string> CandidateIds => _candidateIds;

    public void StartVoting(List<ServerPlayer> allPlayers, List<string> candidateIds)
    {
        _votes.Clear();
        foreach (ServerPlayer player in allPlayers)
        {
            player.HasVoted = false;
        }

        _candidateIds = [.. candidateIds];
    }

    public bool TryRecordVote(ServerPlayer voter, string targetPlayerId, out string? error)
    {
        if (voter.HasVoted)
        {
            error = "Вы уже проголосовали в этом раунде.";
            return false;
        }

        if (targetPlayerId == voter.Id)
        {
            error = "Нельзя голосовать против самого себя.";
            return false;
        }

        if (!_candidateIds.Contains(targetPlayerId))
        {
            error = "Выбранный игрок не является кандидатом на изгнание.";
            return false;
        }

        _votes[voter.Id] = targetPlayerId;
        voter.HasVoted = true;
        error = null;
        return true;
    }

    public bool VotingComplete(List<ServerPlayer> alivePlayers)
    {
        return alivePlayers.Count > 0 && alivePlayers.All(p => p.HasVoted);
    }

    public VoteResultPayload Tally(bool allowRevote, out List<string> topCandidates, out string? eliminatedId)
    {
        var counts = new Dictionary<string, int>();
        foreach (string candidateId in _candidateIds)
        {
            counts[candidateId] = 0;
        }

        foreach (string targetId in _votes.Values)
        {
            if (counts.ContainsKey(targetId))
            {
                counts[targetId]++;
            }
        }

        int maxVotes = counts.Values.Count > 0 ? counts.Values.Max() : 0;
        topCandidates = counts
            .Where(kv => kv.Value == maxVotes)
            .Select(kv => kv.Key)
            .ToList();

        var summary = new VoteResultPayload
        {
            VotesByPlayerId = counts
        };

        if (topCandidates.Count > 1 && allowRevote)
        {
            summary.IsTie = true;
            summary.TieCandidateIds = topCandidates;
            eliminatedId = null;
            return summary;
        }

        if (topCandidates.Count > 1)
        {
            summary.WasRandomTieBreak = true;
            eliminatedId = topCandidates[Random.Shared.Next(topCandidates.Count)];
        }
        else
        {
            eliminatedId = topCandidates[0];
        }

        return summary;
    }

    public bool HandlePlayerDisconnected(string playerId, List<ServerPlayer> allPlayers)
    {
        _votes.Remove(playerId);
        _candidateIds.Remove(playerId);

        List<string> votersToReset = _votes
            .Where(kv => kv.Value == playerId)
            .Select(kv => kv.Key)
            .ToList();

        foreach (string voterId in votersToReset)
        {
            _votes.Remove(voterId);
            ServerPlayer? voter = allPlayers.FirstOrDefault(p => p.Id == voterId);
            if (voter is not null)
            {
                voter.HasVoted = false;
            }
        }

        return _candidateIds.Count <= 1;
    }

    public void Reset()
    {
        _votes.Clear();
        _candidateIds.Clear();
    }
}
