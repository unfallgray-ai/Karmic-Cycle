# Unity 引擎版本

[06｜技术设计文档（TDD）](README.md) / 01　草案

## Windows 构建目标（A87）

当前工程 ProjectSettings/ProjectVersion.txt 记录 6000.7.0f1。正式锁定引擎及跨版本存档兼容范围仍按 B08 评审。

以 Windows x64 为首发构建，Windows 11 64 位为主要验证环境，Windows 10 22H2 x64 为兼容候选。引擎的 [Windows 支持说明](https://docs.unity3d.com/6000.7/Documentation/Manual/windows-requirements-and-compatibility.html)仅作为构建参考。候选发行版本还要复核客户端、插件、驱动与游戏实测结果。Windows 7、8、8.1 和 32 位不纳入支持，ARM 另评估。

## 开发工具与依赖评审（A239–A245）

主引擎采用 Unity，开发语言为 C#。沿用 Visual Studio Community 2026。Unity Personal 资格与插件许可按[软件工具预算](../01｜项目立项文档（PDD）/12｜开发成本预算.md#开发软件插件与-ai-工具成本)复核。长期引擎版本仍按 B08 评审。

现有包清单声明了数据分析、内购、多人服务等依赖。逐项核实实际调用、版本兼容性、维护情况、许可与移除影响，避免据此推断第一部已启用相应服务。
