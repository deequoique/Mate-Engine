# Mate Engine 模块地图与重构讨论

这份文档用于我们讨论 Mate Engine 的精简重构。它基于当前 README、`PET_REMOTE_CHANGES.md`、目录结构、包清单，以及对主要运行时代码的第一轮阅读。

## 当前重构目标

你这次需要保留的是桌宠引擎的主要框架：

- 桌宠 Avatar 的加载、动作、动画状态。
- 拖拽、待机、跳舞、睡眠、隐藏、缩放等基础行为。
- 与桌面环境的交互判断，例如窗口坐下、任务栏坐下、桌面碰撞/吸附、遮挡处理。
- 表情、Blendshape、语音口型这类和角色表现直接相关的能力。
- 最小必要的设置与菜单，用来控制核心行为。

明确不作为核心目标的部分：

- Mod / Workshop / Steam 上传下载。
- Steam DRM、Steam 版本门控、Discord Rich Presence、系统托盘等外围平台集成。
- AI 聊天、LLMUnity、远程控制 PetRemote，除非后续决定保留为可选适配层。
- 编辑器导出工具、SDK、示例工程、第三方包内部代码。

## 项目当前形态

Mate Engine 是一个 Unity 桌面宠物应用。当前完整项目包含很多功能：透明桌面窗口、VRM/`.me` 模型加载、桌宠动作、窗口/任务栏交互、设置菜单、舞蹈播放器、Mod、Workshop、AI、远程控制、系统托盘、Steam、Discord 等。

问题是这些功能大多按 Unity 资源目录组织，而不是按清晰的架构层组织。很多脚本之间通过单例、静态方法、场景查找、Inspector 引用相互连接，所以直接删除外围功能有风险。重构应该先明确核心边界，再逐步裁剪。

## 顶层区域说明

| 区域 | 路径 | 当前作用 | 重构判断 |
| --- | --- | --- | --- |
| 核心运行时代码 | `Assets/MATE ENGINE - Scripts` | Avatar、设置、菜单、平台 API、工具脚本混在一起 | 重点梳理，保留核心，拆出外围 |
| 场景 | `Assets/MATE ENGINE - Scenes` | 主场景、动画测试、截图/更新场景 | 保留主场景，后续可清理非核心场景 |
| Avatar 资源 | `Assets/MATE ENGINE - Avatar` | 默认 Avatar 的 VRM、Prefab、材质、贴图、Blendshape | 保留一套最小默认 Avatar |
| 动画资源 | `Assets/MATE ENGINE - Animations` | 待机、拖拽、跳舞、交互动画 | 核心保留 |
| 自定义舞蹈 | `Assets/MATE ENGINE - Custom Dance Player` 和 `AvatarDancePlayer.cs` | 自定义舞蹈加载、播放、同步 | 只保留基础动作播放需要的部分 |
| 设置和菜单 | `Assets/MATE ENGINE - Scripts/Settings` | 保存设置、设置面板、菜单阻塞状态、快捷键 | 保留最小设置系统 |
| PetRemote | `Assets/PetRemote` | 外部远程控制协议适配 | 暂时非核心，可后续作为可选模块 |
| Mod SDK / 导出工具 | `Assets/MATE ENGINE - Mod SDK`、`Assets/Editor` | Mod、模型、舞蹈导出和编辑器工具 | 非核心，后续移除或隔离 |
| 平台集成 | `Assets/MATE ENGINE - Scripts/APIs`、`Assets/MATE ENGINE - System Tray`、`Assets/Scripts/Steamworks.NET` | Steam、Workshop、Discord、Win32、系统托盘 | 只保留桌面窗口碰撞所需的 Win32 能力 |
| AI / LLM | `Assets/LLMUnity` 及 AI 相关脚本 | 本地 LLM、聊天、气泡、Markdown | 非核心，建议隔离或移除 |
| 第三方 Shader / 包 | `Assets/MATE ENGINE - Shaders`、`Assets/MATE ENGINE - Packages`、`Assets/Packages` | VRM、Shader、DLL、第三方依赖 | 谨慎处理，只删除确认无依赖的部分 |
| StreamingAssets | `Assets/StreamingAssets` | 自定义舞蹈、语音等运行时内容 | 根据保留功能裁剪 |

## 核心模块说明

### 1. Avatar 加载与生命周期

主要文件：

- `Assets/MATE ENGINE - Scripts/VRMLoader/VRMLoader.cs`
- `Assets/MATE ENGINE - Scripts/VRMLoader/AvatarLibraryMenu.cs`
- `Assets/MATE ENGINE - Scripts/VRMLoader/LaunchMateEngineInstance.cs`

当前作用：

- 启动时读取保存的模型路径。
- 支持默认模型、随机模型、DLC 引用、`.vrm`、`.me`、Prefab 等来源。
- 通过 VRM / UniVRM / UniGLTF 加载模型。
- 加载完成后给模型补 Mate Engine 需要的组件。
- 保存当前模型路径。
- 通知 PetRemote 重新绑定 Avatar。

重构判断：

- `VRMLoader` 当前承担了太多职责：文件选择、设置保存、VRM 导入、AssetBundle、模型初始化、远程通知都在一起。
- 我们应该先抽出一个 Avatar 生命周期模块，统一管理“当前 Avatar 是谁”、“什么时候加载完成”、“哪些系统需要重新绑定”。
- 对你的目标来说，模型加载是核心，但 `.me`、DLC、Workshop 不是第一阶段核心。

### 2. Avatar 动作与交互

主要文件：

- `AvatarAnimatorController.cs`
- `AvatarWindowHandler.cs`
- `AvatarTaskbarController.cs`
- `AvatarMouseTracking.cs`
- `HandHolder.cs`
- `AvatarGravityController.cs`
- `AvatarSleepController.cs`
- `AvatarHideHandler.cs`
- `AvatarSwayController.cs`
- `AvatarLocomotionController.cs`

当前作用：

- 控制待机、拖拽、跳舞、男女动画模式。
- 检测音频并触发跳舞。
- 处理鼠标跟踪、手部跟踪、重力、睡眠、隐藏、晃动、移动。
- 判断窗口坐下、任务栏坐下、吸附、遮挡和桌面坐标。

重构判断：

- 这是你要保留的核心。
- `AvatarWindowHandler` 是桌面碰撞/窗口判断的关键，但里面混合了 Win32 枚举、坐标换算、坐下状态、遮挡 Quad、动画参数等逻辑。
- 建议把它拆成：
  - 桌面窗口探测服务。
  - Avatar 吸附/坐下判断。
  - Avatar 坐下动画状态。
  - 遮挡渲染处理。

### 3. 表情、Blendshape、语音反应

主要文件：

- `UniversalBlendshapes.cs`
- `BlendshapeManager.cs`
- `BlendshapeUIBlock.cs`
- `PetVoiceReactionHandler.cs`
- `AvatarRandomMessages.cs`
- `AvatarBubbleHandler.cs`

当前作用：

- 统一不同 Avatar 的表情和口型控制。
- 提供 Blendshape 编辑 UI。
- 根据声音或动作触发表情。
- 显示随机消息和气泡。

重构判断：

- 表情和口型属于桌宠表现核心，可以保留。
- 随机消息、AI 气泡、远程控制表情可以后续作为可选层。
- 建议抽出一个 `AvatarExpression` 能力接口，供动作、语音、UI 调用。

### 4. 动作 / 舞蹈 / Motion

主要文件：

- `AvatarDancePlayer.cs`
- `AvatarDancePlayerTools.cs`
- `AvatarDancePlayerUtils.cs`
- `AvatarDanceSync.cs`
- `AvatarSyncDanceTools.cs`
- `AvatarDanceSafetyZone.cs`
- `AvatarDanceShapeConverter.cs`
- `MEDanceModCreator.cs`

当前作用：

- 从 `StreamingAssets/CustomDances` 和 Mods 目录发现舞蹈。
- 加载舞蹈动画和音频。
- 替换 Animator 里的占位 Clip。
- 管理舞蹈 UI 和播放状态。
- 多 Avatar 文件同步跳舞。
- 给 PetRemote 暴露 motion 列表和播放入口。

重构判断：

- “动作播放”是核心，“自定义舞蹈包、Mod 导入、Workshop 上传、多实例同步”不是第一阶段核心。
- 建议保留一个最小 Motion Player：能切换动作、播放动画、停止动作。
- 自定义舞蹈发现、UI 列表、同步、导出可以先隔离。

### 5. 设置、保存和菜单

主要文件：

- `SaveLoadHandler.cs`
- `MenuActions.cs`
- `SettingsMenu/*`
- `KeyBindHandler.cs`
- `IgnoredAppsManager.cs`
- `FPSLimiter.cs`
- `LanguageDropdownHandler.cs`

当前作用：

- 把设置保存到 `Application.persistentDataPath/settings.json`。
- 支持多实例不同保存文件。
- 设置面板绑定各种 UI 控件。
- 应用 Avatar、音频、画面、平台、AI、Mod 等设置。
- 菜单打开时阻止移动、手部跟踪、反应等。

重构判断：

- 保留最小设置：Avatar 大小、FPS、是否可拖拽/坐窗口、音量、置顶、基础动画参数。
- 移除或隔离 AI、Mod、Workshop、Discord、Steam 等设置项。
- `SaveLoadHandler.SettingsData` 当前过大，应按核心领域拆分。

### 6. 桌面/平台能力

主要文件：

- `WinApi.cs`
- `DwmApi.cs`
- `AvatarWindowHandler.cs`
- `AvatarTaskbarController.cs`
- `SystemTray/*`
- `SteamWorkshopHandler.cs`
- `DiscordPresence.cs`
- `SteamDRM.cs`

当前作用：

- Win32 窗口枚举、坐标、透明窗口、置顶、DWM。
- 系统托盘。
- Steam / Workshop / Discord。

重构判断：

- 对你的目标来说，只保留桌宠和桌面发生交互所需的平台能力。
- 应保留：
  - 窗口枚举。
  - 当前桌面坐标转换。
  - 透明窗口 / 置顶所需最小代码。
  - 任务栏/窗口碰撞判断所需 API。
- 可移除或隔离：
  - Steam。
  - Workshop。
  - Discord。
  - 系统托盘。
  - DRM / 版本门控。

### 7. Mod / Workshop / SDK

主要文件：

- `MEModLoader.cs`
- `MEModHandler.cs`
- `SteamWorkshopHandler.cs`
- `SteamWorkshopAutoLoader.cs`
- `Assets/MATE ENGINE - Mod SDK/*`
- `Assets/Editor/ModExporterWindow.cs`
- `Assets/Editor/MEModelExporter.cs`
- `Assets/Editor/MESDK.cs`

当前作用：

- 加载 `.me` Mod。
- 导出模型、Mod、舞蹈包。
- 上传 Steam Workshop。
- 提供 SDK 组件。

重构判断：

- 这部分不属于你当前目标。
- 不建议第一步直接删除全部文件，因为场景和脚本可能还有引用。
- 应先做依赖扫描，再分阶段移除引用，最后删除模块。

### 8. AI / 远程控制

主要文件：

- `Assets/LLMUnity/*`
- `AISystemPromptBinder.cs`
- `MarkdownTextAutoConverter.cs`
- `DeleteAIHistory.cs`
- `Assets/PetRemote/*`

当前作用：

- LLMUnity 提供本地 LLM。
- AI 绑定 Avatar 提示词和聊天表现。
- PetRemote 提供外部 socket 控制。

重构判断：

- 都不是桌宠核心。
- PetRemote 结构相对独立，可以先保留但不接入主核心，后续需要再作为 adapter 接回。
- LLMUnity 体量较大，建议在确认没有核心依赖后隔离或移除。

## 当前最重要的耦合点

现在代码中最需要小心的连接方式：

- 很多模块直接读写 `SaveLoadHandler.Instance.data`。
- 很多模块通过 `FindFirstObjectByType` 或场景名字找当前 Avatar。
- `MenuActions` 用静态方法提供全局阻塞状态。
- `AvatarWindowHandler` 同时处理桌面窗口、Avatar 坐下、动画参数、遮挡渲染。
- `VRMLoader` 同时处理加载、保存、初始化和通知。
- Mod、Workshop、Dance、Avatar Library 之间共享 `.me` / metadata 概念，但没有统一模型。

## 建议重构路线

### 阶段 0：基线保护

已经完成：

- 当前版本已提交到 git。
- 已创建新分支 `core-desktop-pet-refactor`。

接下来不要直接大删文件，先做依赖确认。

### 阶段 1：定义核心范围

目标：

- 明确哪些脚本是桌宠核心。
- 明确哪些脚本是外围模块。
- 给每个核心流程画出调用链。

建议输出：

- `docs/core-refactor-plan.zh-CN.md`
- 核心脚本清单。
- 可移除模块清单。
- 高风险引用清单。

### 阶段 2：Avatar 生命周期服务

目标：

- 建立统一的当前 Avatar 上下文。
- 替代各处反复 `FindFirstObjectByType` 和场景搜索。

建议抽象：

- 当前 Avatar Root。
- 当前 Animator。
- 当前 Blendshape 控制器。
- 当前 Window Handler。
- Avatar 加载完成事件。
- Avatar 卸载前事件。

### 阶段 3：桌面交互模块拆分

目标：

- 保留并整理桌面碰撞/窗口判断。
- 降低 `AvatarWindowHandler` 复杂度。

建议拆分：

- `DesktopWindowService`：窗口枚举、过滤、矩形信息。
- `DesktopCoordinateService`：桌面坐标和 Unity 坐标转换。
- `AvatarSnapController`：判断是否吸附/坐下。
- `AvatarOcclusionController`：遮挡 Quad 渲染。

### 阶段 4：动作核心化

目标：

- 保留最小动作系统。
- 去掉和 Mod、Workshop、自定义舞蹈导出强绑定的部分。

建议保留：

- Idle。
- Drag。
- Dance / Motion 播放。
- Sit。
- Sleep。
- Hide。

建议隔离：

- Custom Dance UI。
- 多实例同步。
- Dance Mod 导出。
- Remote motion 协议。

### 阶段 5：设置系统瘦身

目标：

- 保留核心设置。
- 删除或隔离非核心设置。

建议保留：

- Avatar 大小。
- FPS。
- 音量。
- 是否置顶。
- 是否启用窗口坐下。
- 是否启用跳舞。
- 动画切换时间。

建议移除或隔离：

- Steam。
- Workshop。
- Discord。
- AI。
- Mod。
- 远程控制。

### 阶段 6：删除外围模块

只有在确认场景和代码引用都清掉之后，再删除：

- `Assets/MATE ENGINE - Mod SDK`
- Workshop 相关脚本。
- Steam 相关脚本。
- Discord 相关脚本。
- LLMUnity。
- PetRemote，如果确定不需要远程控制。
- 多余 Editor 导出工具。

## 第一轮建议保留的核心模块

优先保留：

- `VRMLoader`
- `AvatarAnimatorController`
- `AvatarWindowHandler`
- `AvatarTaskbarController`
- `AvatarMouseTracking`
- `AvatarGravityController`
- `AvatarSleepController`
- `AvatarHideHandler`
- `UniversalBlendshapes`
- `BlendshapeManager`
- `SaveLoadHandler`
- `MenuActions`
- 必要的 `SettingsHandler*`
- 必要的 `WinApi` / `DwmApi`

优先隔离或移除：

- `SteamWorkshopHandler`
- `SteamWorkshopAutoLoader`
- `SteamDRM`
- `DiscordPresence`
- `SystemTray`
- `MEModLoader`
- `MEModHandler`
- `MATE ENGINE - Mod SDK`
- `LLMUnity`
- `PetRemote`
- Mod / Workshop / SDK 相关 Editor 工具

## 我建议下一步怎么做

下一步不要直接删模块。先做一次代码依赖扫描，生成三个清单：

1. 核心桌宠必需脚本。
2. 可隔离外围脚本。
3. 删除前必须先解除引用的高风险脚本。

然后我们从 `AvatarWindowHandler` 和 `VRMLoader` 两个入口开始拆。原因是它们分别对应你最关心的两个核心：桌面碰撞判断和 Avatar 主生命周期。
