from dataclasses import dataclass

from Options import Choice, PerGameCommonOptions, Range


class Goal(Choice):
    """Satellite: Clean the world to 100% and scan the final satellite.
    Trinkets: Receive the required number of unique Trinket items from the multiworld.
    Both: Complete both goals.
    """

    display_name = "Goal"
    option_satellite = 0
    option_trinkets = 1
    option_both = 2
    default = 0


class TrinketCount(Range):
    """Number of unique Trinkets required for the Trinkets or Both goal.

    Receiving a Trinket grants its normal gameplay reward. Collecting the
    matching Trinket location in your own game does not grant it directly.
    """

    display_name = "Required Trinkets"
    range_start = 1
    range_end = 18
    default = 18


class UpgradeMode(Choice):
    """Progressive Permission: Each upgrade requires its AP permission and the
    normal in-game purchase requirements.
    OS Only: Only OS upgrade permissions are randomized; normal stat upgrades
    use their vanilla OS requirements. Purchasing either type still sends checks.
    """

    display_name = "Upgrade Mode"
    option_progressive_permission = 0
    option_os_only = 1
    default = 0


class PercentSanity(Choice):
    """Send additional location checks as tower cleanup progresses.

    Disabled: No additional filler items.
    5%: Adds 20 filler items.
    1%: Adds 100 filler items.
    0.5%: Adds 200 filler items.
    0.1%: Adds 1000 filler items.
    """

    display_name = "Percentage Sanity"
    option_disabled = 0

    # Percent signs and decimal points cannot appear in Python identifiers.
    # These class attributes preserve the existing YAML option names.
    locals()["option_5%"] = 50
    locals()["option_1%"] = 10
    locals()["option_0.5%"] = 5
    locals()["option_0.1%"] = 1

    default = 0


class TrapPercentage(Range):
    """Percentage of filler items replaced with traps. Set to 0 to disable traps."""

    display_name = "Trap Percentage"
    range_start = 0
    range_end = 100
    default = 0


@dataclass
class ScrapScrapOptions(PerGameCommonOptions):
    goal: Goal
    trinket_count: TrinketCount
    upgrade_mode: UpgradeMode
    percent_sanity: PercentSanity
    trap_percentage: TrapPercentage
