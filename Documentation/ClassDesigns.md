# Class designs

## Priest — implemented, runtime verification pending

Equip **Priest Soul** for +5% healing and +10% Holy damage. Craft it at an anvil with five Fallen Stars and one Life Crystal. The accessory grants no additional shield bonus. See [PriestSoul.cs](../Content/Priest/Souls/PriestSoul.cs).

All three [ability definitions](../Content/Priest/Abilities) use a 400-pixel center-to-center range. Values below are base amounts before bonuses and health limits.

| Default binding | Ability | Behavior |
|---|---|---|
| Q | Lesser Heal | 50 HP immediately. A full-health target returns full-health feedback. |
| E | Benediction | 10% of maximum HP total across ten pulses, one every 60 ticks for 600 ticks. The timed path can start at full health. |
| R | Sanctom | Shield equal to 25% of maximum HP for 900 ticks unless consumed earlier. |
| F | Empty | Assignable fourth slot. No fourth implemented ability. |

Percentage effects round up before bonus scaling. Healing and shielding scale separately and round up. Benediction divides remaining healing by remaining pulses, rounding each share up. With only Priest Soul, Lesser Heal calculates 53 HP before the missing-health cap.

Open the inventory and click a hotbar slot to edit assignments. Check the actual controls if bindings differ. See [targeting and dispatch](Architecture.md).

## Unfinished and test content

- `DivineLight.cs` is empty. There is no registered Divine Light ability.
- `Medic` is an enum placeholder in `SupportPlayer.cs`. No other class has a playable implementation here.
- `Content/Testing` contains HealingTestItem, HolyTestStaff and NovicesLifestealBlade. These are compiled test items. Their presence does not establish final class equipment or progression.

The [issue map](Roadmap.md) records other class requests without assigning mechanics.
