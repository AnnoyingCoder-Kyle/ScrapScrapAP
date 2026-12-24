using System;
using System.Collections.Concurrent;

namespace ScrapScrapAP;

internal static class GameThreadQueue
{
  private static readonly ConcurrentQueue<Action>
      Pending = new();

  internal static bool IsEmpty => Pending.IsEmpty;

  internal static void Enqueue(Action action)
  {
    Pending.Enqueue(action);
  }

  internal static void ProcessPending()
  {
    int budget = 16;

    while (budget-- > 0 &&
           Pending.TryDequeue(out var action))
    {
      try
      {
        action();
      }
      catch (Exception ex)
      {
        Plugin.ModLog.LogError(
            $"Game thread action failed: {ex}"
        );
      }
    }
  }
}