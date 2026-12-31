Name: Rat Hub
Summary: See every living rat in one window with how many days it has left, and move rats into your rat cages with one press. The rats closest to dying go in first. Settings let you change the power each caged rat makes, how many rats each cage holds, how much food they eat and how long they live. They all start at the game's normal values.

Description (BBCode):
[center][img]https://sldb.core-directive.com/media/save/3-remove-with-care.png[/img][/center]

Every living rat in one window, with how many days each one has left. See every rat cage at home and the rats in it, and move rats into cages with one press. Press the rat button in the tool column on the left of the screen to open it, or set a key for it (PanelKey in the config, unbound by default).

[size=5]Main features[/size]
[list]
[*][b]Every rat at a glance[/b]: each cage at home with its rats, their days left out of their full life, and its empty spots. A rat with less than a day left is marked in red.[/*]
[*][b]Power and food for every cage[/b]: if it is generating and why not, how much power it makes, how many days its food will last, what the rats are eating, and any bonus from your cat or special feed. The top of the window adds up your rat power and warns you when a cage has no food.[/*]
[*][b]Pets[/b]: choose for each cage if your pets can put rats in it.[/*]
[*][b]Rats outside cages[/b]: every live rat in your bag, home storage and Auto Trap Cages, with its days left and where it is, the ones closest to dying first.[/*]
[*][b]Fill all cages[/b]: one press moves the rats with the fewest days left into the cages with room. Click a cage first to fill that one before the others.[/*]
[*][b]One rat at a time[/b]: put any rat in a cage, or take one out to your bag.[/*]
[*][b]Cage settings[/b]: the power each caged rat makes, how many rats each cage size holds, how much food caged rats eat and how long they live in a cage. Each one starts at the game's normal value, so nothing changes until you pick a number. Changes apply right away, even to cages you already built.[/*]
[*][b]The game's Rat Cage Panel[/b]: with a longer or shorter lifespan set, it shows the same days left as Rat Hub.[/*]
[*][b]UI size[/b]: Exiled's Toolkit's UI size setting draws the window bigger or smaller. Rat Hub's UiScale setting can set a size for this mod alone.[/*]
[/list]
The game doesn't let a partially eaten rat go in a cage, so Rat Hub lists it but leaves it where it is.

Rat Hub only works while you are home. Anywhere else, the window just tells you that you are away.

Works in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The game has no French pack, so to get French, pick it in the Toolkit's Language setting. Spanish needs Exiled's Toolkit 0.53.1 or newer.

[size=5]Known issues[/size]
None known.

[center][img]https://sldb.core-directive.com/img/mods-banner.jpg[/img]
[size=4][url=https://www.nexusmods.com/survivallog/mods/73]Get Mod Manager[/url] to set up all your mods in game  |  [url=https://sldb.core-directive.com/en/]Open the Survival Log wiki[/url] for items, recipes and maps[/size][/center]

[size=5]Requirements[/size]
[list]
[*]Survival Log 1.3.26018. A game update can break it until the mod is updated.[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/12]BepInEx for Survival Log[/url]. Install it first.[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url] 0.51.0 or newer. Rat Hub does not load without it. It stops Rat Hub's key from firing while you type, shows Rat Hub's messages as toasts while the window is closed, applies settings changed on the Mod Manager's Mods screen without a restart, and its UI size setting sizes the window.[/*]
[*]Optional: [url=https://www.nexusmods.com/survivallog/mods/73]Mod Manager[/url]. With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file.[/*]
[/list]

[size=5]Installation[/size]
[list=1]
[*]Install [url=https://www.nexusmods.com/survivallog/mods/12]BepInEx[/url] [i](if no other mods were installed before, start the game once so BepInEx finishes setup, then quit)[/i].[/*]
[*]Install [url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url].[/*]
[*]Download the zip from the Files tab.[/*]
[*]Extract it into the game folder (the folder with [font=Courier New]SurvivalLog.exe[/font]). The zip holds a BepInEx folder, so the DLL lands in the right place. When asked, merge the folders. The result should be:
[code]C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\RatHub.dll[/code][/*]
[/list]

[size=5]Uninstall[/size]
If you never changed a cage size, delete [font=Courier New]RatHub.dll[/font] from the [font=Courier New]BepInEx\plugins[/font] folder.
If you made a cage bigger, first turn on [font=Courier New]UninstallPrep[/font], load your save and go home. Every cage goes back to its normal size and the rats that no longer fit go to your bag. If a message says some rats are waiting, make room in your bag. Then save, quit and delete the DLL. Power, food and lifespan need nothing.

[size=5]Configuration[/size]
The window key is unbound by default, since the rat button opens the window. Set [font=Courier New]PanelKey[/font] to open it from the keyboard too. The key does nothing while you type in a text box. To change the key or the cage settings, edit [font=Courier New]BepInEx\config\com.dev.survivallog.rathub.cfg[/font] while the game is closed, or use the Mod Manager's Mods screen. The cfg file explains each setting in English and Chinese, and [url=https://github.com/AnExiledDev/SurvivalLog-RatHub/blob/main/CONFIG.md]CONFIG.md[/url] lists them all.

[size=5]Feedback[/size]
Found a bug or have an idea? Come say hi in the [url=https://discord.gg/pDrQtqbZgb]unofficial modding Discord for Survival Log[/url], or post in this page's Posts tab. For bugs, please include [font=Courier New]BepInEx\LogOutput.log[/font] and, if you turned on [font=Courier New]LogToFile[/font], [font=Courier New]BepInEx\rat-hub.log[/font].
To reach me directly, message [b]exiled.dev[/b] on Discord. You can find me in the [url=https://discord.gg/pDrQtqbZgb]unofficial modding Discord[/url] and the [url=https://discord.gg/MZGg4gQAUe]official Survival Log Discord[/url]. I'm also on X as [url=https://x.com/AnExiledDev]@AnExiledDev[/url]. My mods are on the [url=https://steamcommunity.com/id/AnExiledDev/myworkshopfiles?appid=4164790]Steam Workshop[/url] too.

[size=5]Source and license[/size]
Open source under MIT: [url=https://github.com/AnExiledDev/SurvivalLog-RatHub]github.com/AnExiledDev/SurvivalLog-RatHub[/url]

[line]
[size=5]简体中文[/size]

在一个窗口里查看所有活着的老鼠，以及每只还能活几天。可以看到家中每个老鼠笼和笼里的老鼠，按一下就能把老鼠放进笼子。点击屏幕左侧工具栏中的老鼠按钮即可打开，也可以为它设置按键（配置中的 PanelKey，默认不绑定）。

[size=5]主要功能[/size]
[list]
[*][b]所有老鼠一览[/b]：家中每个老鼠笼里的老鼠、它们还剩几天（以及总寿命）和空位。剩不到一天的老鼠会标成红色。[/*]
[*][b]每个笼子的发电和食物[/b]：是否在发电、没发电的原因、发电量、食物还够吃几天、老鼠正在吃什么，以及猫和特殊饲料带来的加成。窗口顶部显示老鼠的总发电量，有笼子缺食物时会提醒你。[/*]
[*][b]宠物[/b]：可以为每个笼子设置宠物能不能放入老鼠。[/*]
[*][b]笼外的老鼠[/b]：背包、家中储物和自动诱捕笼里所有活着的老鼠，显示还剩几天和所在位置，最快死去的排在最前。[/*]
[*][b]装满所有笼子[/b]：按一下，就把剩余天数最少的老鼠放进有空位的笼子。先点一个笼子，会先装满它。[/*]
[*][b]逐只放入[/b]：把任意一只老鼠放进笼子，或把一只取出放回背包。[/*]
[*][b]老鼠笼设置[/b]：每只笼中老鼠的发电量、各尺寸笼子能装几只、笼中老鼠吃多少食物、在笼中能活多久。每项默认都是游戏原本的数值，不改就不会有任何变化。修改立即生效，已经建好的笼子也一样。[/*]
[*][b]游戏的老鼠笼面板[/b]：调长或调短寿命后，面板显示的剩余天数和 Rat Hub 一致。[/*]
[*][b]界面大小[/b]：可以用 Exiled's Toolkit 的界面大小设置放大或缩小窗口，也可以用 Rat Hub 的 UiScale 设置单独调整本模组的大小。[/*]
[/list]
游戏不允许把吃剩的老鼠放进笼子，所以 Rat Hub 会列出它，但不会移动它。

Rat Hub 只能在家中使用。离开家时，窗口只会提示你不在家中。

支持英文、中文、韩文、日文、俄文、法文和西班牙文。韩文、日文、俄文、法文和西班牙文是机器翻译。游戏没有法语翻译包，想用法语请在 Toolkit 的「Language」设置中选择。西班牙文需要 Exiled's Toolkit 0.53.1 或更高版本。

[size=5]已知问题[/size]
暂无。

[url=https://www.nexusmods.com/survivallog/mods/73]获取 Mod Manager[/url]，在游戏里设置所有模组。[url=https://sldb.core-directive.com/zh/]打开 Survival Log 维基[/url]，物品、配方、地图一查就有。

[size=5]前置要求[/size]
[list]
[*]Survival Log 1.3.26018。游戏更新后模组可能暂时失效，直到模组更新为止。[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/12]BepInEx for Survival Log[/url]，请先安装。[/*]
[*][url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url] 0.51.0 或更新版本。没有它本模组不会加载。打字时它让 Rat Hub 的按键不起作用。窗口关闭时，它把 Rat Hub 的消息显示为弹出通知。它让在 Mod Manager 的「模组」界面修改的设置无需重启即可生效，它的界面大小设置还能调整窗口的大小。[/*]
[*]可选：[url=https://www.nexusmods.com/survivallog/mods/73]Mod Manager[/url]。装了它，可以在游戏里它的「模组」界面修改每项设置，并看到每项的说明，不用打开配置文件。[/*]
[/list]

[size=5]安装[/size]
[list=1]
[*]安装 [url=https://www.nexusmods.com/survivallog/mods/12]BepInEx[/url] [i]（如果之前没有装过其他模组，先启动一次游戏，让 BepInEx 完成初始化，然后退出）[/i]。[/*]
[*]安装 [url=https://www.nexusmods.com/survivallog/mods/61]Exiled's Toolkit[/url]。[/*]
[*]在「文件」页下载压缩包。[/*]
[*]把压缩包解压到游戏目录（[font=Courier New]SurvivalLog.exe[/font] 所在的文件夹）。压缩包里带有 BepInEx 文件夹，DLL 会自动放到正确位置。如果提示合并文件夹，选择合并。解压后应为：
[code]C:\Program Files (x86)\Steam\steamapps\common\Survival Log\BepInEx\plugins\RatHub.dll[/code][/*]
[/list]

[size=5]卸载[/size]
如果从没改过笼子大小，直接从 [font=Courier New]BepInEx\plugins[/font] 文件夹中删除 [font=Courier New]RatHub.dll[/font]。
如果把笼子调大过，先打开 [font=Courier New]UninstallPrep[/font]，读取存档并回家。所有笼子会恢复原本的大小，放不下的老鼠会放进背包。如果提示还有老鼠在等待，请在背包里腾出空间。然后存档、退出游戏，再删除 DLL。发电量、食物和寿命不需要处理。

[size=5]配置[/size]
窗口按键默认不绑定，因为老鼠按钮就能打开窗口。设置 [font=Courier New]PanelKey[/font] 后也可以用键盘打开。在输入框里打字时该按键不起作用。如需修改按键或老鼠笼设置，请在游戏关闭时编辑 [font=Courier New]BepInEx\config\com.dev.survivallog.rathub.cfg[/font]，或使用 Mod Manager 的「模组」界面。配置文件中每项设置都有中文说明，完整说明见 [url=https://github.com/AnExiledDev/SurvivalLog-RatHub/blob/main/CONFIG.md]CONFIG.md[/url]（英文）。

[size=5]反馈[/size]
发现 bug 或有好点子？欢迎来 [url=https://discord.gg/pDrQtqbZgb]Survival Log 非官方模组 Discord[/url] 打个招呼，或在这里留言。报告 bug 时，请附上 [font=Courier New]BepInEx\LogOutput.log[/font]，如果打开了 [font=Courier New]LogToFile[/font]，也附上 [font=Courier New]BepInEx\rat-hub.log[/font]。
想直接联系我，可以在 Discord 上给 [b]exiled.dev[/b] 发消息，我在 [url=https://discord.gg/pDrQtqbZgb]Survival Log 非官方模组 Discord[/url] 和 [url=https://discord.gg/MZGg4gQAUe]Survival Log 官方 Discord[/url] 里。也可以在 X 上找我：[url=https://x.com/AnExiledDev]@AnExiledDev[/url]。我的模组也发布在 [url=https://steamcommunity.com/id/AnExiledDev/myworkshopfiles?appid=4164790]Steam 创意工坊[/url]。

[size=5]源代码与许可[/size]
基于 MIT 许可开源：[url=https://github.com/AnExiledDev/SurvivalLog-RatHub]github.com/AnExiledDev/SurvivalLog-RatHub[/url]
