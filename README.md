# Changelog
## DFC
### 3.3.0
- C# 类型命名空间不再带 `Barotrauma.` 前缀，外部脚本按 `DSSIFactionCraft.*` 引用。
- 运行前提：需要在 **LuaCsForBarotrauma** 的设置中勾选 *DisableLuaSandbox*；未关闭时 Mod 会在日志中提示并跳过 Lua 侧初始化。
### 3.2.0
- 适配游戏 1.15.33.2：C# 部分改为**原生插件**（`PluginInfo.xml` + `IBarotraumaPlugin`）加载，Lua 仍由 LuaCsForBarotrauma 执行，`ModConfig.xml` 不再声明程序集。
- 物品组件改为在插件初始化时向宿主注册，地图开发工具与潜艇中的 DFC 组件重新可被识别与解析。
- 内置地图组件**新增派系**、**新增职业**、**新增装备**、**新增出生点集**的标识属性改名为 *FactionIdentifier*、*JobIdentifier*、*GearIdentifier*、*SpawnPointSetIdentifier*；旧潜艇与存档中写在 `identifier` 上的值会自动迁移到新属性。
- 物品染色改用宿主入槽事件，不再依赖 *item.equip* 钩子；地图开发工具物品的属性修改权限改由插件处理。
- 依赖声明新增 **LuaUtilityBelt**、**Moses** 与 **LuaCsForBarotrauma**。
- 调试命令、派系/职业/装备分配、重生覆盖、WIFI 初始化与本地化等逻辑保持原有行为。
### 3.1.9
- 内置地图组件**新增职业**添加属性*GiveJobItems*、*GiveIdCardTags*，用于决定是否为角色生成原版职业装备以及给予id卡标签，默认值为**true**（向前兼容）。
- 修复了单人模式下 *!spawncharacter* 命令无法将生成的角色添加到船员列表的问题。
### 3.1.8
- DFC实例*update*接收*deltaTime*作为第一个参数。
- 修复了一些游戏内弹窗对话在游戏巡回结束后也响应的问题。
### 3.1.7
- 添加钩子*onPretaskJoinFaction*，调用于玩家加入阵营前，可以在此处修改玩家能加入的阵营，传递的参数为DFC实例、玩家客户端、可选择的阵营列表、对话框选项文本。
### 3.1.6
- 允许在内置地图组件**DFC初始化器**中设置分队模式决定方式*SelectionModeDecideWay*（字符串类型，有效值“Manual”、“Random”、“ManualThenRandom”、“Vote”），为空时回退为Mod中的配置。
- 内置地图组件**新增派系**添加回调 *onPlayerParticipate*，在玩家参与到阵营时调用，传入参数为客户端。
### 3.1.5
- Mod设置内可以修改分队模式决定方式（手动、随机、先手动再30s后随机、投票），需要管理员权限。
- 内置地图组件**新建派系**允许改写重生相关功能：
    - 属性**OverrideStartRespawningMessageChunk**，返回一个lua函数，调用于重生开始倒计时，接收的参数有派系id、派系名称、重生等待时间，返回值为发送给玩家的消息文本，文本为空（nil，而非""）时将不发送任何消息。该属性未设置时，默认发送“xx阵营yy秒后重生……”。
    - 属性**GetRespawnLimitPerTimeChunk**，返回一个lua函数，用于设置本批次重生时的最大人数（按阵亡时间排序），接收的参数有派系id、派系死亡人数、派系总人数，返回值为此次可重生的限定最大人数，为nil时所有人重生，为0时无人重生。
    - 属性**OverrideRespawnedMessage**，返回一个lua函数，重生时调用，接收的参数有派系id、派系名称、重生的玩家id列表，返回值为发送给玩家的消息文本，文本为空（nil，而非""）时将不发送任何消息。该属性未设置时，默认发送“xx阵营已重生！”。
- 单人模式
    - 调试命令的入口从聊天框改到控制台，现在按下tab能自动补全了，输入“!dfc”查看所有命令。
    - 强化调试效果，*!assignjob*能够直接生成角色。
    - 新增调试命令 *!spawncharacter*，可指定派系、职业、出装，从而一步生成角色。
- 派系、职业、出装在分配时，相应的回调*onJoined*, *onAssigned*, *action*接收客户端作为第2个参数。
- 修复了客户端死亡记录在重生时没有正确清除的问题