# GunArmy workspace instructions

Before inspecting, planning, or changing this project, read:

`Assets/GunArmy/PROJECT_HANDOFF.md`

Project-specific collaboration rules:

- Explain the exact proposed modification before changing code and wait for user consent.
- The user's reply `1` means continue and approve the current proposal.
- Keep changes scoped to GunArmy. Preserve unrelated files and existing user work.
- Do not install or activate an external platform SDK, change the active build target, or start a platform upload without explicit approval.
- Re-check current official Douyin or WeChat documentation before platform integration because SDK versions and publishing requirements can change.
- Keep platform SDK types outside the core gameplay assembly and connect them through `IGunArmySdkBridge`.

