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
