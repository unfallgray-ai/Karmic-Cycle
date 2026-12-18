# Git版本管理

[09｜项目管理文档](README.md) / 13

每轮修改完成后，检查项目资料和 Unity 工程两个工作区。分别核对暂存范围，在有本轮改动的仓库直接提交到本地 Git，无需再次询问。排除无关改动，提交后报告各自的提交编号与范围。推送远程仓库按项目负责人的另行指示执行。

| 仓库位置 | 管理范围 |
| --- | --- |
| 项目根目录 | README、设计文档、进度与版本记录 |
| `My project/` | Unity 工程的 Assets、Packages、ProjectSettings、配套配置及资源元数据。缓存、日志与用户设置沿用工程的 .gitignore |

两个仓库各自保留提交历史。根仓库可能显示未跟踪的 `My project/`，工程实际状态用 `git -C "My project" status --short` 核对。恢复工程时需单独取得 Unity 仓库。
