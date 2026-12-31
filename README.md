# Rat Hub

Every living rat in one window, with how many days each one has left. See every rat cage at home and the rats in it, and move rats into cages with one press. Settings let you change how much power each rat makes, how many rats each cage holds, how much food they eat and how long they live. They all start at the game's normal values.

Press the rat button in the tool column on the left of the screen to open it, or set a key for it (`PanelKey`, unbound by default).

## Features

- **Every rat at a glance**: each cage at home with its rats, their days left out of their full life, and its empty spots. A rat with less than a day left is marked in red.
- **Power and food for every cage**: if it is generating and why not, how much power it makes, how many days its food will last, what the rats are eating, and any bonus from your cat or special feed. The top of the window adds up your rat power and warns you when a cage has no food.
- **Pets**: choose for each cage if your pets can put rats in it.
- **Rats outside cages**: every live rat in your bag, home storage and Auto Trap Cages, with its days left and where it is, the ones closest to dying first.
- **Fill all cages**: one press moves the rats with the fewest days left into the cages with room. Click a cage first to fill that one before the others.
- **One rat at a time**: put any rat in a cage, or take one out to your bag.
- **Cage settings**: the power each caged rat makes, how many rats each cage size holds, how much food caged rats eat and how long they live in a cage. Each one starts at the game's normal value, so nothing changes until you pick a number. Changes apply right away, even to cages you already built.
- **The game's Rat Cage Panel**: with a longer or shorter lifespan set, it shows the same days left as Rat Hub.
- **UI size**: Exiled's Toolkit's UI size setting (`UiScale`) draws the window bigger or smaller. Rat Hub's `UiScale` under Interface sets a size for this mod alone. At 0, the default, it follows the Toolkit's.

The game doesn't let a partially eaten rat go in a cage, so Rat Hub lists it but leaves it where it is. A rat caught in an Auto Trap Cage shows up once it is in the trap's storage.

Rat Hub only works while you are home. Anywhere else, the window just tells you that you are away.

Works in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The game has no French pack, so to get French, pick it in the Toolkit's `Language` setting. Spanish needs Exiled's Toolkit 0.53.1 or newer.

## Requirements

- Survival Log 1.3.26018. A game update can break it until the mod is updated.
- The [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12), the BepInEx 6 (IL2CPP) build for the game.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.51.0 or newer. Rat Hub does not load without it. It stops Rat Hub's key from firing while you type, shows Rat Hub's messages as toasts while the window is closed, applies settings changed on the Mod Manager's Mods screen without a restart, lays out the tool buttons on the left of the screen in columns when there are more than four, and its UI size setting sizes the window.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `RatHub-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-RatHub/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/176).
4. Extract the zip into the game folder. It holds a `BepInEx` folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
   `C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\RatHub.dll`

## Uninstall

If you never changed a cage size, delete `RatHub.dll` from the `BepInEx\plugins` folder.

If you made a cage bigger, do this first, so no cage holds more rats than the game allows:

1. Turn on `UninstallPrep` under Uninstall, on the Mod Manager's Mods screen or in the config file.
2. Load your save and go home. Every cage goes back to its normal size, and the rats that no longer fit go to your bag. If a toast says some rats are waiting, make room in your bag.
3. Save the game and quit.
4. Delete `RatHub.dll` from the `BepInEx\plugins` folder.

Power, food and lifespan need nothing: without the mod, cages use the normal numbers again. For a clean slate, also delete `BepInEx\config\com.dev.survivallog.rathub.cfg` and, if it exists, `BepInEx\rat-hub.log`.

## Configuration

Settings live in `BepInEx\config\com.dev.survivallog.rathub.cfg`, created the first time the game starts with the mod. The window key (`PanelKey`) is unbound by default, since the rat button opens the window. Set one to open it from the keyboard too. The key does nothing while you type in a text box. See [CONFIG.md](CONFIG.md) for every setting.

## Troubleshooting

Built against BepInEx `6.0.0-be.788`.

Check `BepInEx\LogOutput.log` for `===== Rat Hub 0.2.2 started`, followed by `Rat Hub's key does nothing while you type in the game's text boxes`, `caged rats age at the RatLifespan setting and cages use the power and food settings`, `the game's cage panel shows days left at the RatLifespan setting` and `a loaded cage keeps every rat in it after a size change`. A line starting with `could not hook` means part of the mod does not work on this game version.

## Known issues

None known.

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log` and, if you turned on `LogToFile`, `BepInEx\rat-hub.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

## Build

This is a BepInEx 6 IL2CPP plugin. It compiles against BepInEx, the game's IL2CPP interop assemblies and Exiled's Toolkit, so a game install with BepInEx set up and started once is required. Those assemblies are not part of this repo. The .NET 8 SDK is required.

```
dotnet build src/RatHub -c Release -p:GameDir="C:\path\to\Survival Log" -p:ToolkitDll="C:\path\to\ExiledToolkit.dll"
```

`GameDir` is the game folder and `ToolkitDll` is a built `ExiledToolkit.dll`. The defaults in the project file are local paths you will almost certainly need to override. The output DLL is at `src\RatHub\bin\Release\RatHub.dll`.

The unit tests cover which rat goes in which cage, the setting numbers, the window's data and the window itself, and need nothing from the game:

```
dotnet test tests/RatHub.Tests
```

## License

MIT. Copyright (c) 2026 AnExiledDev. See [LICENSE](LICENSE).
