using System.Collections.Concurrent;
using BrokerUi.Models;

namespace BrokerUi.Services;

/// <summary>In-memory log of the most recent publish attempts (no persistence).</summary>
public sealed class MessageHistory
{
    private const int MaxEntries = 20;
    private readonly ConcurrentQueue<HistoryEntry> _entries = new();

    public void Add(HistoryEntry entry)
    {
        _entries.Enqueue(entry);
        while (_entries.Count > MaxEntries && _entries.TryDequeue(out _))
        {
        }
    }

    /// <summary>Newest first.</summary>
    public IReadOnlyList<HistoryEntry> Latest() => _entries.Reverse().ToList();
}
