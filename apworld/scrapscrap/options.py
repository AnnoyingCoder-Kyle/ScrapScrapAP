from dataclasses import dataclass

from Options import Choice, Range, PerGameCommonOptions


class Goal(Choice):
    """Satellite: Requires 100% of scrap to be cleaned and to scan the last satellite.
    Trinkets: Requires a variable amount of Trinkets to be received, not found in your world.
    """

    display_name = "Goal"

    option_satellite = 0
    option_trinkets = 1
    option_both = 2

    default = 0


class TrinketCount(Range):
    """Amount of Trinkets required for the Trinket or Both goal.
    They are unique and give the vanilla effect when received
    """

    display_name = "Required Trinkets"

    range_start = 1
    range_end = 18

    default = 18

class UpgradeMode(Choice):
    """Determines how regular upgrade purchases are unlocked.
    Progressive Permission: All upgrades require a check to purchase, usually as a progressive upgrade.
    OS Mode: Upgrades are locked behind the games OS unlocks, each allowing multiple upgrades to be bought.
    Permission can extend generation time, as it is a lot of one to one checks
    """

    display_name = "Upgrade Mode"

    option_progressive_permission = 0
    option_os_only = 1

    default = 0
    
class PercentSanity(Choice):
    """
    Send location checks as the world is cleaned.

    Disabled: No additional filler items.
    5%: Adds 20 filler items.
    1%: Adds 100 filler items.
    0.5%: Adds 200 filler items.
    0.1%: Adds 1000 filler items.
    """

    display_name = "Percentage Sanity"

    option_disabled = 0
    locals()["option_5%"] = 50
    locals()["option_1%"] = 10
    locals()["option_0.5%"] = 5
    locals()["option_0.1%"] = 1

    default = 0

class TrapPercentage(Range):
    """
    Percentage of filler items replaced with traps.
    Set to 0 to disable traps.
    """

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