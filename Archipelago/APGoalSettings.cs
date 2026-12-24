using Archipelago.MultiClient.Net;

namespace ScrapScrapAP.Archipelago;

internal enum APGoalMode
{
  Satellite = 0,
  Trinkets = 1,
  Both = 2
}

internal sealed class APGoalSettings
{
  internal APGoalMode Mode { get; }

  internal int RequiredTrinkets { get; }

  private APGoalSettings(
      APGoalMode mode,
      int requiredTrinkets)
  {
    Mode = mode;
    RequiredTrinkets = requiredTrinkets;
  }

  internal static bool TryRead(
      LoginSuccessful success,
      out APGoalSettings settings)
  {
    settings = null!;

    var slotData = success.SlotData;

    if (slotData == null ||
        !slotData.TryGetValue("goal", out var rawGoal) ||
        !slotData.TryGetValue(
            "required_trinkets", out var rawCount))
    {
      return false;
    }

    if (rawGoal == null || rawCount == null ||
        !int.TryParse(rawGoal.ToString(), out int goal) ||
        !int.TryParse(rawCount.ToString(), out int count))
    {
      return false;
    }

    if (goal < 0 || goal > 2)
    {
      return false;
    }

    if (goal == 0 && count != 0)
    {
      return false;
    }

    if (goal != 0 && (count < 1 || count > 18))
    {
      return false;
    }

    settings = new APGoalSettings(
        (APGoalMode)goal,
        count
    );

    return true;
  }
}