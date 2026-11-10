# GunArmy 平台与数值接入说明

## 数值配置

运行时会优先加载 `Resources/GunArmyBalanceConfig.asset`，找不到时使用代码中的默认值。

在团结编辑器中通过 `Assets > Create > GunArmy > Balance Config` 创建配置，并将其保存为：

`Assets/GunArmy/Resources/GunArmyBalanceConfig.asset`

## 平台选择

- 团结编辑器始终使用 `GunArmyEditorPlatform`，即使当前激活了抖音子平台宏；登录、分享、激励视频、内购入口和好友排行均提供本地模拟结果。
- 不带小游戏宏的普通构建也使用 `GunArmyEditorPlatform`。
- 微信小游戏：识别团结官方宏 `MINIGAME_SUBPLATFORM_WEIXIN`，也兼容手动测试宏 `GUNARMY_WECHAT`。
- 抖音小游戏：识别团结官方宏 `MINIGAME_SUBPLATFORM_DOUYIN`，也兼容手动测试宏 `GUNARMY_DOUYIN`。

正式构建应通过团结小游戏 Build Settings 激活一个子平台，让编辑器自动提供官方宏；不要同时激活微信和抖音，也不需要额外手工添加测试宏。

两个小游戏适配类不直接引用第三方类型，因此没有 SDK 也可以正常编译。导入对应官方 SDK 后，在独立脚本或独立程序集内实现 `IGunArmySdkBridge`，并在 `BeforeSceneLoad` 阶段调用：

```csharp
GunArmyPlatformBridgeRegistry.Register(new YourWeChatOrDouyinBridge());
```

桥接实现需要提供：

- 初始化
- 登录
- 激励视频
- 分享
- 内购订单入口（商品发放必须在正式平台桥接中完成验单）
- 好友排行榜读取与分数提交
- 短震动
- 云存档
- 前后台生命周期通知

SDK未绑定前，微信和抖音适配壳会安全返回失败，不会误发双倍奖励。

## 本地存档

本地数据使用 `PlayerPrefs + JSON`，当前键名为 `GunArmy.Save.v6`。读取时会自动迁移 `GunArmy.Save.v5`、`GunArmy.Save.v4`、`GunArmy.Save.v3`、`GunArmy.Save.v2` 和 `GunArmy.Save.v1`，但不会删除旧键。v6 保存待领取离线收益和每日分享奖励状态；平台云存档接口收到相同 JSON，可在正式 SDK 接入后实现跨设备同步。

## 启动场景

正式启动场景为：

`Assets/GunArmy/Scenes/GunArmy.unity`

场景本身保持为空，由 `GunArmyBootstrap` 在场景加载后创建游戏根对象。该场景必须作为第一个启用场景保留在 `ProjectSettings/EditorBuildSettings.asset` 中。

## 构建检查

编辑器菜单 `GunArmy > Validate Mini Game Build` 会检查竖屏设置、关键 Sprite、启动场景、构建场景顺序以及自定义／官方平台宏冲突。正式构建前也会自动执行相同检查并在发现阻断问题时停止构建。

## 抖音首阶段接入（2026-09-18）

- 用户提供的小游戏 AppID：`tt9585e3380bfe2c9307`。当前尚未创建／激活抖音 Build Profile；正式构建前要把该值填入抖音构建面板的游戏 AppID。AppID 不是服务端密钥，不应把 AppSecret 写进客户端。
- 当前项目已引用本地 TTSDK 6.9.4。`Platform/Douyin/GunArmyDouyinSdkBridge.cs` 在独立 `GunArmy.Douyin` 程序集中接入初始化、非强制登录、短震动、主动分享及激励视频；激励视频使用广告位 `2j03e6fwmo6mrpbeli`，只有 `OnClose` 报告完整观看且观看次数大于0时才回调成功。主动分享通过 `TT.ShareAppMessage` 调起普通分享面板，仅成功回调允许每日分享奖励，失败、取消和重复请求均不发奖。支付、好友平台榜与云存档仍返回失败，不伪造成功。核心玩法程序集只引用 `GunArmy.Platform` 接口程序集。
- 抖音 WebGL 客户端通过 `tt.connectSocket` 发送／接收 JSON 文本包。上线前将 `Resources/GunArmyDouyinNetworkConfig.json` 的 `webSocketUrl` 填成已备案且加入抖音小游戏安全域名白名单的 `wss://域名/gunarmy/`。空值时保持离线，不尝试 localhost。
- 服务端仍使用原 Select/TCP 协议。可选 `--ws-port 19091` 开启仅绑定 `127.0.0.1` 的 WebSocket 转发端口；需由部署环境的 HTTPS 反向代理提供 TLS/WSS 并代理 `/gunarmy/`，不要将此明文端口直接暴露公网。真实登录身份与现有 `guest-*` 玩家 ID 的绑定尚未实现，当前只做联机通道准备，不能据此认定生产级账号安全。
- 本次未升级 SDK、切换构建目标、平台 Build 或上传。官方 2026-09-17 已发布 TTSDK 6.9.4，正式构建前再核对与团结版本的兼容性及新包体设置。
