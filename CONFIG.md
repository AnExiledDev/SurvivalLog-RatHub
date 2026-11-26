# Rat Hub settings

Settings live in `BepInEx\config\com.dev.survivallog.rathub.cfg`, created the first time the game starts with the mod. Edit it while the game is closed, or change the settings in game on the Mod Manager's Mods screen. Delete the file to get the defaults back. Every setting applies as soon as it changes, with no restart.

## General

| Setting | Default | What it does |
| --- | --- | --- |
| `PanelKey` | `None` | Opens and closes the Rat Hub window. Unbound by default: the rat button in the tool column on the left of the screen opens the window. Set a key here to open it from the keyboard too. The key does nothing while you type in a text box. |

## Cages

Each one starts at the game's normal value, so a fresh install changes nothing until you pick a number. A cage already built picks up a change too.

| Setting | Default | What it does |
| --- | --- | --- |
| `PowerPerRat` | `6` | Power each rat in a rat cage makes, from 0 to 100. |
| `SmallCageRats` | `2` | How many rats the Small Rat Cage holds, from 1 to 32. Making it smaller never takes out rats already inside. |
| `MediumCageRats` | `4` | How many rats the Medium Rat Cage holds, from 1 to 32. |
| `LargeCageRats` | `8` | How many rats the Large Rat Cage holds, from 1 to 32. |
| `ExtraLargeCageRats` | `16` | How many rats the Extra Large Rat Cage holds, from 1 to 32. |
| `FoodUse` | `1` | How much food caged rats eat, times the normal amount, from 0.1 to 10. 0.5 is half and 2 is double. |
| `RatLifespan` | `1` | How long rats live in a cage, times their normal life, from 0.25 to 10. 2 makes them live twice as long. The days left in Rat Hub and in the game's Rat Cage Panel follow this setting. A rat taken out of a cage shows its normal days left again and ages at the normal rate. |

## Interface

| Setting | Default | What it does |
| --- | --- | --- |
| `UiScale` | `0` | How big the Rat Hub window is drawn, in percent, from 75 to 200. At `0` it follows the UI size set in Exiled's Toolkit (its `UiScale`). |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove Rat Hub, then load your save and go home. Every cage goes back to its normal size, and the rats that no longer fit go to your bag. A toast says when some are waiting for room in your bag. Then save, quit and delete `RatHub.dll`. While it is on, the size settings are ignored. |

## Diagnostics

| Setting | Default | What it does |
| --- | --- | --- |
| `LogToFile` | `false` | Also writes what Rat Hub does to `BepInEx\rat-hub.log`, which is kept between game starts. Turn it on when reporting a problem. |
