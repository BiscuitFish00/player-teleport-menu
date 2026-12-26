# Player Teleport Menu

**PTM 0.3** · [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3863439232) · [Commands and permissions / 指令与权限](PTM-0.3.md) · [MIT](LICENSE.txt)

Teleport to a teammate or bring them to you in **s&box Sandbox**. Hold **C**, choose a shortcut, then select a player by name or Steam avatar. Each shortcut keeps its own recent players. Icons hide in singleplayer and move around other addons.

## For players

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3863439232) and enable the addon in Sandbox multiplayer.

| Action | Default chat command | Who can use it by default |
| --- | --- | --- |
| Go to Alex | `/goto Alex` | Everyone |
| Bring Alex to you | `/bring Alex` | Authorized players, admins and the host |
| Move Alex to Bob | `/teleport Alex Bob` | Host only |

Hosts can change each action under **C → PTM → Permissions**. Use **Player access** to grant or revoke teleport access without granting Sandbox admin rights. Only actions set to **Authorized players & admins** use this list.

## 中文

在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3863439232) 订阅并在 Sandbox 多人游戏中启用。按住 **C**，点击传送图标，再从列表里选择玩家。两个图标分别记录最近使用的玩家，单人时自动隐藏。

默认所有人都能前往其他玩家身边。房主、管理员和已授权玩家可以拉人。指定两名玩家传送仅限房主。

房主可在 **C → PTM → 权限设置** 中调整每项操作。在 **玩家授权** 中勾选或取消勾选即可授权或撤销，不会授予 Sandbox 管理员权限。详见[设置和指令说明](PTM-0.3.md)。

## Development / 开发

Clone this repository and open [player_teleport_menu.sbproj](player_teleport_menu.sbproj) in s&box dev. Run the testing scene and open the C menu. The editor preview shows both shortcuts with one player. Use a second client to test permissions and movement.

用 s&box dev 打开项目文件，运行测试场景。编辑器支持单人预览图标，实际传送和权限测试需要第二个客户端。

- [Addon script and embedded icons / 插件脚本与内嵌图标](Assets/Scripts/PlayerTeleportMenu.csx)
- [English, 简体中文, 繁體中文](Assets/language/ptm.lang)
- [Testing scene / 测试场景](Assets/scenes/testing_scene.scene)

## Credits / 致谢

Original Garry's Mod Teleport Menu and icons by **Arttu (arttuc)**. Adapted for s&box by **OsanasaNyuuin**.

[Original Workshop addon](https://steamcommunity.com/sharedfiles/filedetails/?id=3537609906) · [Original source](https://github.com/arttuc/gmod-addons/tree/master/teleportmenu) · [MIT license and copyright notices](LICENSE.txt)
