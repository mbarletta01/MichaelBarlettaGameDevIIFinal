# 05 · Items, economy and progression

## What we have now
**Items** (`Items/Data/`). "Value" is the base price; the merchant sells at value × 1.25 and buys back at
value × 0.5.

| Item asset | Name | Kind | Effect | Stack | Value |
|---|---|---|---|---|---|
| Item_SmallHeal | Small Heal | consumable | heals 30 | 20 | 12 |
| Item_LargeHeal | Large Heal | consumable | heals 80 | 10 | 40 |
| Item_Material | Common Material | material | used by the "Gather Materials" quest | 99 | 6 |
| Item_Trinket | Trinket | sellable | none yet | 20 | 35 |
| Item_Token | Quest Token | key item | none yet | 1 | 0 |

- **Coins:** the player starts with **100** (Wallet on the Player prefab). Quests pay coins (25 and 60). Enemies don't
  drop coins yet.
- **Merchant** (Room_Social, `Prefabs/NPCs/Merchant`): sells Small Heal (unlimited), Large Heal (3), Trinket (1).
- **Pickups** in rooms use `ItemPickup`; collected pickups are remembered in the save.
- **Player stats:** 100 HP, 100 energy (refills 10/s after a short pause; attacks and guards also give energy).
- **Skills and energy cost:**

  | Skill | Cost |
  |---|---|
  | Cone | 25 |
  | Ricochet | 35 |
  | Pinball | 30 |
  | Spin | 20, plus 8 per whip |

  All skills are available from the start, each on its own button.
- **Saved between rooms and to disk:** bag, coins, quests, story flags, health, collected pickups (not energy).

## Decide
- **Where coins come from:** enemy drops · chests · quests · selling · ___
- **What coins are for:** heals · upgrades · cosmetics · keys · ___
- **How the player gets stronger:** new skills unlocked over time · skill upgrades · more health / energy · gear ·
  nothing (skill only) · ___
- **Skill loadout** (open question): keep one button per skill, or pick ___ skills to equip? If picking, where and
  when can you swap? ___
- **Healing:** only items? Checkpoints refill? Health drops from enemies? ___
- **Inventory size limit:** ___
- **Demo economy check:** total coins a player earns in the demo ___ vs what they can buy ___

## Item template (copy one per item)

```
### Item: ___
- Kind: consumable / material / key item / upgrade / sellable
- What it does: ___
- Where you get it: ___ (drop from ___, chest in ___, shop, quest reward)
- Price: ___      Stack: ___      Rare? ___
- Why the player wants it: ___
- Icon / art notes: ___
```

## Upgrade / unlock template

```
### Upgrade: ___
- Changes: ___ (e.g. ricochet +1 max hits)
- Cost / how unlocked: ___
- Requires: ___
- When in the game: ___
```

## Ideas
- 
- 
