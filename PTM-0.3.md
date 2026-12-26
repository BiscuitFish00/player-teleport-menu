# Player Teleport Menu 0.3

## 中文

按住 C，打开顶部 PTM 菜单。房主在「玩家授权」勾选玩家即可授权，再次点击即可撤销。离线授权按 SteamID64 显示，方便撤销。授权仅适用于「权限设置」中选择了「已授权玩家及管理员」的操作，不会授予 Sandbox 管理员权限。

默认情况下，所有人可以传送至玩家，已授权玩家、管理员和房主可以拉来玩家，只有房主可以指定两名玩家传送。设为「禁用」后，房主也不能使用该操作。

「最近使用人数」分别限制两个列表。只显示在线玩家，默认各保留 5 人，设为 0 会清空并关闭记录。房主设置和授权保存在房主本机，各玩家的图标偏好和最近记录单独保存。

## English

Hold C and open PTM. As host, check a name under Player access to grant access or uncheck it to revoke. Offline grants appear by SteamID64. Access applies only to actions set to Authorized players & admins under Permissions. It does not grant Sandbox admin rights.

By default everyone can go to a player. Authorized players, admins and the host can bring players. Only the host can teleport one player to another. Disabled blocks everyone, including the host.

Each shortcut keeps its own recent list and shows online players only. The default is five per list. Zero clears and disables history. Host settings and grants are saved on the host machine. Each player keeps local icon preferences and history.

## 指令 / Commands

| 聊天 / Chat | 控制台 / Console |
| --- | --- |
| `/goto Alex` | `say teleportmenu_goto Alex` |
| `/bring Alex` | `say teleportmenu_bring Alex` |
| `/teleport Alex Bob` | `say teleportmenu_teleport Alex Bob` |

两种入口都受聊天指令开关、权限和冷却限制。聊天前缀可选 `/`、`!` 或 `.`。控制台必须保留 `say`，插件脚本无法注册独立的原生指令。

Both forms respect the chat command toggle, permissions and cooldown. The chat prefix can be `/`, `!` or `.`. Keep `say` in the console because addon scripts cannot register standalone native commands.
