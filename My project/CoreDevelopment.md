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
