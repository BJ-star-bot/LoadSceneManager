# LoadSceneManager 解决方案

本仓库给出了一个在 Unity 项目中可复用的「场景切换 + UI 过渡」解决方案。它由 `LoadSceneManager` 负责调度，配合加载 UI、过场动画控制器以及按钮/事件触发器组件工作。下面是对整体方案与使用步骤的说明。

## 场景与配置
- 所有可切换的场景在 `SceneConfigure.cs` 中通过 `SceneIds` 枚举维护，并在 `SceneMapping` 中映射到 Build Settings 里的场景名称。
- 将需要参与切换的 Unity 场景添加到 Build Settings，名称需与 `SceneId2Name` 中一致。
- UI 场景默认为 `UIScene`。若希望更换，只需要在 Build Settings 与 `LoadSceneManager.UI_SCENE_NAME`（或 `SceneMapping`）里统一名称即可。

## LoadSceneManager
`LoadSceneManager` 通过单例存在于游戏中，负责：
1. 过渡动画（`TransitionController`）和加载进度 UI（`LoadingProgressUI`）的初始化。
2. 顺序执行：黑幕淡入 → 假加载阶段 → `SceneManager.LoadSceneAsync` → 场景激活 → 黑幕淡出。
3. 根据需要附加 UI 场景、卸载旧场景、刷新光照探针与环境。

使用方式：
```csharp
LoadSceneManager.Instance.LoadScene(SceneIds.library);
```
在切换发生时会触发 `OnSceneChangeBegin`/`OnSceneChangeEnd` 事件，方便外部监听状态。

## UI 过渡
- `TransitionController` 挂在加载 UI 画布上，负责黑幕淡入淡出与进度条显示。Inspector 中可以连接 `Image`、`CanvasGroup`、`Slider`、`TMP_Text` 等引用，也可以代码里调用 `BindProgressUI`。
- `LoadingProgressUI` 驱动具体的进度数值：分阶段权重、平滑速度、假进度曲线都可在 Inspector 上配置。必要时可关闭 `enableFakeProgress`。

若希望替换 UI：
1. 在 `Resources/UI/` 下准备一个新的加载画布预制体，内含上述两个脚本需要的组件。
2. 在 `LoadSceneManager.transitionCanvasPath` 指向新的资源路径。

## 触发切换
- `LoadSceneEventButton`：挂在 `Button` 上，Inspector 选择目标 `SceneIds`，点击按钮即进入指定场景。
- `LoadSceneEventTrigger`：适合在 Timeline、对话系统或动画事件中调用，可通过 `Teleport()`、`TeleportByName(string)`、`TeleportById(int)` 等方法触发，支持设置延迟与是否加载 UI 场景。

## 其他辅助
- `RandomTextPicker`：在加载界面上随机展示文案。将文本放在 `textPool` 列表即可自动轮询。
- `sceneUnload` 列表可在加载前填入需要卸载的附加场景，`LoadSceneManager.UnloadScenes()` 会批量卸载。

## 集成步骤速查
1. 把 `LoadSceneManager`、`TransitionController`、`LoadingProgressUI` 等脚本拖入工程，确保 `LoadSceneManager` 放在一个常驻对象上并 `DontDestroyOnLoad`。
2. 在 `SceneConfigure.cs` 中登记所有可切换场景，并确认 Build Settings 中已添加对应场景文件。
3. 在 `Resources` 下准备过渡画布预制体（包含黑幕 Image、进度条 UI）并绑定脚本，更新 `transitionCanvasPath`。
4. 在需要的按钮或剧情事件中使用 `LoadSceneEventButton` / `LoadSceneEventTrigger`。
5. （可选）自定义加载提示文本、假进度参数、光照刷新策略等。

至此，一个包含黑幕淡入淡出、可配置进度 UI、按钮/剧情触发、多场景管理的完整加载方案就搭建完成了。
