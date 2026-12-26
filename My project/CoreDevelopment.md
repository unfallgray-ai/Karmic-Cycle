# 《因果轮回》Unity 核心程序开发

## 第一阶段 · 工程检查与目录

2026-12-26，使用 Unity 6000.7.0f1。工程根目录为 `My project`。本阶段仅建立编译边界与测试入口，不改变玩法、场景和项目设置。项目管理的 B11 全项启动验收仍单独跟踪。

| 路径（相对 Assets） | 用途 |
| --- | --- |
| KarmicCycle/Runtime/Core | 纯 C# 规则与状态。程序集 KarmicCycle.Core 禁用引擎引用和自动引用，使用方通过程序集定义显式引用 |
| KarmicCycle/Tests/EditMode | 编辑器测试。独立引用核心程序集，使用工程已有的 Unity Test Framework 1.9.0 |
| Village | 山村试走，由地图对话维护。核心程序不引用 VillageWalk、场景或地图数据 |

按[六层职责](../docs/06｜技术设计文档（TDD）/24｜程序模块与职责总览.md)逐步增加目录。第二阶段先在 Core 下按需增加 Data、Gameplay、Simulation 和 Foundation，分别存放数据、规则、模拟和通用支持。流程协调放在 Runtime/Application，场景组件与输入放在 Runtime/Presentation，文件读写放在 Runtime/Persistence。后三者等有实际代码时再建立，禁止核心反向调用表现层。测试以对应功能划分。

## 工程检查

- 独立副本批处理编译成功。EditMode 的 CoreIsIndependentOfUnityAndSceneScripts 测试 1 项通过，0 失败，0 跳过。未执行 PlayMode、独立打包或玩法验收。
- 包管理器提示 com.unity.analytics 3.8.2 已弃用，本轮未改变依赖。编辑器退出时报告调试端口 3312 无法监听，未影响本次测试。

- 已有 Packages 两份清单、ProjectSettings 和山村试走资源。默认输入使用旧输入管理器，本轮未更换输入方案。
- 构建列表指向缺失的 Assets/Scenes/SampleScene.unity。首个独立构建前需要确定正式入口并修正列表。山村试走是独立样例，未登记为正式启动场景。
- 本轮检查时 Village 尚未进入当前 Git 基线。仅检出核心程序提交无法恢复山村试走。

## 复测与恢复

用对应版本打开工程，在 Window → General → Test Runner 的 EditMode 中运行 KarmicCycle.Core.Tests。无需加载场景或设置参数。CoreAssemblyMarker 用于定位核心程序集。若边界测试失败，检查程序集名称、引用和脚本所在目录，将 Unity 相关代码放到外部适配层。

本轮无存档和数据迁移。恢复第一阶段之前的状态时，只回退本轮提交中的 KarmicCycle 目录、对应 .meta 和本记录。若后续模块已引用核心，先核对这些依赖。

## 第二阶段 · 核心程序架构与数据结构

从基线 `d89e875` 开始。入口是 `Runtime/Core/GameSession.cs`，每局一个对象，由调用方在主线程持有和释放。没有静态全局世界、自动启动脚本或场景依赖。以下配置名仅作测试示例。

```csharp
using System;
using KarmicCycle.Core;
using KarmicCycle.Core.Data;

public static class SessionExample
{
    public static WorldSnapshot Run(Action<string, Exception> log)
    {
        using var game = new GameSession(log);
        game.StartNew("hero");
        var key = new CharacterKey(game.World.Id, Guid.NewGuid());
        game.RegisterCharacter(key, "villager");
        game.Pause();
        return game.World.Capture();
    }
}
```

- `StartNew` 与 `Restore` 仅允许从 Ready 进入 Running。Pause 和 Resume 在 Running 与 Paused 间切换。暂停时可读取世界和导出快照。Dispose 终止会话，释放订阅和世界引用，可重复调用。无效操作抛出异常，由调用方处理。
- `Data/WorldState.cs` 维护主角与人物索引。配置编号可复用，实例编号由调用方首次生成并在重试时沿用。世界编号和实例编号共同定位角色。同键同配置返回原对象，不重复通知。同键异配置或跨世界写入会被拒绝。
- `Data/WorldSnapshot.cs` 的版本 1 只携带世界编号、主角引用和角色实例与配置的对应关系。GUID 输出为 32 位 N 格式。配置编号只检查格式，配置库存在性留待配置接入。快照与运行数据分离。恢复时构建候选世界，全部通过才赋值，失败后可在 Ready 状态重试。恢复后默认运行，不重放登记通知。
- `Foundation/SessionEvents.cs` 按订阅顺序同步发出状态变化和角色登记通知，订阅返回值可单独释放。通知期间只读，后续写操作应在通知返回后执行。日志回调接收事件类型名和可为空的异常。监听器出错不会阻断后续监听器，最近一次错误可从 LastError 查询。角色登记事件编号仅标识本次通知，永久因果记录和后果重试留待第八阶段。
- 本阶段没有游戏平衡参数、磁盘读写、场景绑定或正式角色属性。回退时只撤销第二阶段的文件与本节，不涉及存档迁移。下一阶段可按 CharacterKey 将人物数据绑定到独立的 Unity 表现对象。

### 第二阶段验证记录（2026-12-26）

Unity 6000.7.0f1 隔离副本编译成功，EditMode 14 项通过，0 失败，0 跳过。含第一阶段边界回归、生命周期、跨世界与重复登记、暂停快照恢复、八种损坏输入、监听器和日志故障。测试源码见 Tests/EditMode/GameSessionTests.cs。临时报告位于 Library/CoreCheck01/stage2.xml，清理缓存后可按前文重新执行。同步 Unity 补全的目录与程序集导入设置，保留原 GUID。未执行 PlayMode 和独立构建。

## 第三阶段 · 角色实体与移动控制

从 `0fc1b89` 开始。打开 [MovementLab](Assets/KarmicCycle/Scenes/MovementLab.unity)，按 Play，点击 Game 窗口。场景只保存入口对象，运行时生成练习场、角色、光照和相机。WASD 或方向键移动，任一 Shift 奔跑，滚轮缩放，P 暂停或继续。暂停时仍能调整镜距。退出 Play 即释放本局，再次进入从中心开始。

| 文件（Runtime/Presentation） | 职责与参数 |
| --- | --- |
| MovementLab.cs | 负责测试会话、键鼠输入、临时模型与步态。高墙和石墩遮挡脚点时只保留阴影，碰撞不变。 |
| CharacterMotor.cs | 绑定世界内已有角色，按地面方向归一化后交给 CharacterController 移动。实际位移决定待机、行走、奔跑和八向朝向。临时速度为每秒 3 和 5.5 个 Unity 单位，可修改组件默认值。 |
| ExploreCamera.cs | 固定俯角 30°、水平旋转 45°。以脚点为中心平滑跟随并前看，按视口限制镜头。滚轮每格改变 0.1 倍，范围 0.65～1.50。 |

2026-12-26 在 Unity 6000.7.0f1 隔离副本用 Test Runner 运行 KarmicCycle.Movement.Tests 的 PlayMode 10 项与 KarmicCycle.Core.Tests 的 EditMode 14 项，全部通过。覆盖八向、步跑切换、暂停、角色绑定、贴墙滑动、遮挡恢复、石墩、边界、镜距、16∶9 和 32∶9。30 与 120 帧用固定时间步模拟，未测真实性能。报告与静帧暂存于 Library/CoreCheck01 下的 PlayMode3.xml、EditMode3.xml 和 preview.png。

自动化向 Tick 注入输入，未实测键鼠手感或打包。场地仅验证平地，未接入山村、美术、坡地或位置持久化。运行时位置由角色 Transform 持有。若编辑模式只有入口属正常情况，运行后无画面时先查 Console 与入口组件。恢复时仅回退本阶段新增的表现程序集、测试场景、PlayMode 测试、对应元数据和本节。

## 第四阶段 · 世界时间

基线 `284a2d7`。在 [MovementLab](Assets/KarmicCycle/Scenes/MovementLab.unity) 中按 Play，练习场从首日 08:00 开始。数字键 1、2、3 分别切换到 60、600、3600 倍，T 前进一小时，Y 前进三个月，P 暂停或恢复。倍率只影响时钟。日期、季节、时辰和倍率显示在左上角。优先使用系统微软雅黑，缺失时显示英文。光照按日内时刻变化，未设定地域与季节日照差异。

### 程序接口与边界

- `Runtime/Core/Time/WorldCalendar.cs` 暂按每月 30 日、每年 12 月，以首月为春季起点。每时辰八刻，子时从 23 点起，午夜换日。按[时间规则](../docs/03｜世界观设定集（World%20Bible）/08｜时间规则.md)换算会、元和各级劫数。每量劫作为一个存储分段，分段本身不触发剧情。
- `GameSession.Tick` 只接收有效帧时长。默认每秒推进 60 游戏秒，按 SetTimeRate 调整。暂停忽略帧时长，退出不补算。`AdvanceTime` 接收整数游戏秒，返回实际经过秒数和中断标志。调用方按实际值结算，后续需要继续时再提交剩余时长。
- `WorldClock.Schedule` 经会话调用，使用世界内稳定编号和绝对到期秒。按时间、编号顺序处理，到第一个中断时刻停止，同秒全部提交，再通知 DeadlineReached。通知携带原到期时间。去重范围是时钟派发，业务后果与重试由后续事件系统负责。
- `TrackLife` 按角色一次性登记基准年龄、已耗寿元和余寿。余寿为 null 表示永生。主角余寿耗尽时停止时间，其他已登记人物的自然消耗止于余寿耗尽。未配置角色不推测年龄或寿元。延寿、燃寿、死亡流程和人物行为尚未接入。
- 快照 v2 的时钟使用历法版本 1，记录量劫分段、段内年份、年内秒、帧余量、倍率、生命基准和事件队列。旧 v1 数据无时钟，恢复到零时刻并保留原角色。未知历法或损坏数据会被拒绝，原快照保持不变。恢复前版本时保留旧快照，v1 程序无法读取 v2。

2026-12-26 在 Unity 6000.7.0f1 隔离副本运行 EditMode 28 项、PlayMode 12 项，均通过。包含跨午夜、四季、暂停、事件中断、余寿截止、跨两量劫、溢出、旧版兼容、异常快照、光照与 Unity JSON 往返。报告暂存于 Library/CoreCheck01 下的 EditMode4b.xml 和 PlayMode4b.xml。可在 Test Runner 重跑两个程序集。未人工验收快捷键、显示效果或独立构建，磁盘存档留待第五阶段。

## 第五阶段 · 本地存档与读档

基线 `cd05723`。本阶段仅用于 [MovementLab](Assets/KarmicCycle/Scenes/MovementLab.unity) 普通模式练习。打开场景点 Play，再点 Game 窗口。每次启动创建新世界，读取旧进度需要主动按键。

| 按键 | 操作 |
| --- | --- |
| F6 | 在三个手动槽之间切换 |
| F5 | 手动保存。已有档时四秒内再按一次才覆盖 |
| F9 | 读取当前手动槽 |
| F7 | 按本机修改时间从新到旧循环选择各世界的自动档 |
| F8 | 读取选中的自动档，未选择时读取最近一份 |

正常运行每 60 秒、按 Y 跨季后，以及正常退出时存在未保存变化时，尝试写入当前世界的自动档。暂停不累计间隔。读档会替换当前会话，先手动保存希望保留的进度。恢复后默认运行、角色待机，保留脚点、朝向和镜距偏好。时间、寿元和事件来自世界快照，不使用本机时间补算。

### 文件与恢复

- 数据位于当前系统用户的 `Application.persistentDataPath/KarmicCycle/MovementLab`，手动档命名为 `manual-1.sav` 至 `manual-3.sav`，自动档按世界编号隔离。世界与主角编号一并核验。练习场尚无多人生、账号切换、云端同步与沉浸或硬核回档。
- `Runtime/Persistence/LocalSaves.cs` 使用格式头、SHA-256 校验和 UTF-8 JSON。校验用于发现意外损坏，不作为防篡改措施。单文件上限 32 MiB。写入同目录临时文件，刷新并重新读取校验，通过后替换主档，保留一代 .bak。中断残留的 .tmp 不参与读取。
- 主档缺失或校验失败时尝试备份。成功后显示恢复提示，再保存时保留可用备份，损坏主档单独留作 .bad。未知新版、模式或槽位冲突时拒绝覆盖。若两份都损坏，先复制整个目录留证，改用其他槽位。详见 Console 日志。
- `Runtime/Presentation/MovementLab.Saves.cs` 检查场地边界和障碍物，再绑定候选会话，重置动作、相机和光照。v1 世界快照缺失的时间从零开始，显式再保存时写入 v2。此兼容针对当前文件容器内的快照，不导入任意裸 JSON。
- 回退程序前单独备份存档目录。上一阶段没有磁盘读档入口，代码回退不会删除本地存档。

### 第五阶段验证记录（2026-12-26）

Unity 6000.7.0f1 独立副本的 EditMode 28 项、PlayMode 26 项全部通过。新增 14 项覆盖正常恢复、多世界自动档、三种损坏恢复、残留临时文件、拒绝未知版本、归属与模式、落脚点、双档损坏、写入失败和旧版迁移。首次测试发现 JsonUtility 将旧快照的缺失时钟展开成空对象，已限定仅接受无有效字段的空时钟并回归。通过 Test Runner 运行 LocalSaveTests 可重复这些用例。

另在隔离副本打包 Windows x64 测试程序。首进程移动并写入手动槽 1，正常退出时写入自动档。第二进程分别恢复两份文件并核对世界编号、离原点 1.375 个单位、游戏时刻 28815 秒、年龄 115 秒和 10 秒后的定时中断。验证采用临时测试入口和临时目录，不改变正式构建列表。报告位于 Library/CoreCheck01 下的 PlayMode5.xml、EditMode5.xml、first5.log 和 second5.log。未进行人工快捷键体验验收或物理断电测试。

## 第六阶段 · 物品与背包

基线 `64fb899`。在 [MovementLab](Assets/KarmicCycle/Scenes/MovementLab.unity) 按 Play。出生点周围有草药 6 株、干粮 3 份和木剑 1 柄，向屏幕下方走可找到 2 块矿石。这些是练习场的测试样品。位置、拾取距离、品质、木剑和食物等重量仅用于验证。

| 操作 | 方法 |
| --- | --- |
| 打开或关闭行囊 | B，关闭也可用 Esc。打开行囊时滚轮滚动列表，游戏继续计时 |
| 拾取 | E 将最近的整批物品放进背篓，左 Shift + E 只取一件。拾取距离 1.75 个场景单位，不能穿墙拾取 |
| 转移与放下 | 列表按钮每次处理一件。放下后可原地捡回，离开后按世界落点保存 |
| 装备 | 木剑先入篓，再装备到手中。卸下需有背篓空间，也可直接放下 |
| 使用 | 食用一份已携带的干粮，扣除实物并记录已食用份数。尚未接入饥饿、恢复或战斗数值 |
| 存读档 | 沿用 F5 和 F9。旧世界 v1、v2 在练习场读入时补一组样品，存为 v3 后按原记录恢复 |

### 数据与恢复

- `Runtime/Core/Inventory/ItemTypes.cs` 定义样品配置、批次、交接记录与落点。重量使用克，容积单位为 0.01 格，地面坐标按毫米保存。来源编号在世界内唯一，重试使用原交接编号。
- `PlayerInventory.cs` 处理校验、拆分和合并。同源、同归属、同位置的批次可合并，独立武器不拆分。木制背篓自重 1.4 kg，20 格，建议 20 kg，极限 30 kg。布包自重 0.3 kg，8 格，建议 5 kg，极限 8 kg。界面显示容量与极限，超过建议承重时显示感叹号。计入手持物，每件只计重一次。
- `GameSession.PlaceItem` 生成带唯一来源的地面物品，`MoveItem` 复核玩家、距离和原位置，成功才发出 InventoryChanged。练习场的 `MovementLab.Inventory.cs` 负责输入、遮挡检查、地面模型、手持表现和临时界面。未接入正式开局、NPC 借用交易、嵌套容器、属性负重惩罚或装备耐久。
- 世界快照 v3 保存行囊格式 1，按顺序重建成功操作，不重放外部通知。该方案适合当前原型，操作记录随游戏时长增加。调整样品数值或规则前应保留原版恢复逻辑并验证迁移。回退源码前另存 v3 档案，第五阶段程序会拒绝未知新版。

### 第六阶段验证记录（2026-12-26）

Unity 6000.7.0f1 隔离副本中 EditMode 41 项、PlayMode 29 项全部通过。新增 16 项覆盖容积与承重、批次拆合、跨世界拒绝、来源去重、食用、装备、面板开关与模型刷新、损坏记录、旧档和磁盘往返。在 Test Runner 运行 InventoryTests 和 LocalSaveTests 可复测。报告暂存于 Library/CoreCheck01 下的 EditMode6c.xml 与 PlayMode6c.xml。

Windows x64 临时测试程序首次保存后退出，第二个进程读回同编号的手持木剑、背篓中 4 株草药、布包中 2 株草药及 2 份干粮、已食用 1 份，携行共 3150 克。见 first6.log 与 second6.log。自动化通过接口操作，隐藏窗口截图为黑帧，未确认实际界面外观及手动键鼠交互。

## 第七阶段 · NPC 与交互

基线 `e40cd1f`。在 Unity 6000.7.0f1 中打开 [InteractionLab](Assets/KarmicCycle/Scenes/InteractionLab.unity)，按 Play 并点击 Game 窗口。沿用 MovementLab 的移动、行囊和时间控制。两个场景的手动档和自动档分开，交互场景使用 `Application.persistentDataPath/KarmicCycle/InteractionLab`。

| 操作 | 结果 |
| --- | --- |
| Tab | 切换 1.75 单位内且未被障碍挡住的目标。开局优先选择行人 |
| F | 交谈或结束交谈。进入对话后暂停常规走动与帧计时 |
| 1 / 2 | 对话中搬开倒木或明确选择离开。每局只决定一次，救助后行人站起，倒木消失 |
| 3 | 从随身布包或背篓交出一份干粮。当前测试每人只收一次 |
| Esc | 关闭对话，未做的选择仍保持未决定 |
| F5 / F9 | 手动保存或载入。选择与成功赠送也触发本世界自动保存 |

### 验证与接续

1. 开局拾取干粮，按 F 后按 Esc，再按 F 检查两种选项仍在。按 1 救人，按 3 赠粮。结束交谈后重新打开，对方应记得救助和干粮。保存、读档并检查余下两份。另开一局按 2，回访应保留离开分支。
2. 用 Tab 选择采药人。练习场暂定 08:30 出发，五个游戏分钟后到达采药点，18:00 原路返回。用 T 跳时可检查作息。时钟被中断时只按实际到达的时刻计算位置。模型沿测试空地直线移动，朝向由行程和交谈对象决定。
3. `Runtime/Core/Social` 以既有 CharacterKey 关联角色档案，分开保存是否相识、上次交谈时刻和首次决定。相识与感激来自实际接触、救助和收礼记录。干粮交接使用原物品系统，整份转移保留编号，拆分沿用交接编号。双方提交后再发送 InventoryChanged 和 InteractionCompleted。读档重建时不再发送。
4. 世界快照升级到 v4。旧版 MovementLab 存档仍可在原场景读取。交互场景校验两名 NPC 的身份、作息角色、时间及收礼归属，拒绝缺失或重复档案。回退程序前单独备份 v4 档案。

当前仅实现两名测试人物、固定路线和基础记忆。修炼后回访与近路线索留给事件和修炼模块。尚未接入正式山村、动态寻路、六维关系数值或全世界人口模拟。

### 第七阶段验证记录（2026-12-26）

Unity 隔离副本 EditMode 53 项、PlayMode 33 项均通过。新增 16 项涵盖身份复用、误操作、对话取消、两种决定、距离和暂停、作息中断、跨量劫定位、整份与拆分赠礼、坏档案拒绝、目标切换及磁盘重载。Test Runner 中运行 NpcTests 和 InteractionTests 可复测。报告在 Library/CoreCheck01 下的 EditMode7b.xml 与 PlayMode7b.xml。

Windows x64 隔离构建用两个独立进程测试。第一进程拾取三份干粮、救人、赠送一份并保存。第二进程读档核对行人与赠礼编号、感激状态及余下两份干粮，重复赠送和改选均未生效。日志见 first7.log 和 second7.log。测试程序通过接口触发操作，未人工验收键鼠操作或界面外观。未更改共享构建列表。
