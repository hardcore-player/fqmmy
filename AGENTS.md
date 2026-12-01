# GunArmy workspace instructions

Before inspecting, planning, or changing this project, read:

`Assets/GunArmy/PROJECT_HANDOFF.md`

Project-specific collaboration rules:

- 遵守项目根目录 [AGENTS.md](../../AGENTS.md) 的美术保护规则：严格禁止未经用户明确允许压缩或拉伸美术资源。运行时布局和导出流程同样适用。
- 未经用户明确允许，不得构建出包、平台导出或重新打包。代码、资源修改和验证的授权不视为打包授权。
- 目的、范围和预期结果明确的指令直接执行并验证。只有需求或实现取舍存在实质不确定性时，才先与用户讨论方案。
- The user's reply `1` means continue and approve the current proposal.
- Keep changes scoped to GunArmy. Preserve unrelated files and existing user work.
- 项目美术的唯一有效来源是项目根目录的 `美术尺寸更正版/`。根目录 `界面/` 中全部资源已作废，导入、界面实现、启动页和打包均不得引用其内容，也不得使用工程内或备份中的旧副本补缺。工程内使用的美术须能对应到新版目录中的素材。
- Do not install or activate an external platform SDK, change the active build target, or start a platform upload without explicit approval.
- Re-check current official Douyin or WeChat documentation before platform integration because SDK versions and publishing requirements can change.
- Keep platform SDK types outside the core gameplay assembly and connect them through `IGunArmySdkBridge`.

