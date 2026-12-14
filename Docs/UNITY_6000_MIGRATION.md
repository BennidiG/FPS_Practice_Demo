# Unity 6000.6.11f1 迁移与发布验证报告

日期：2026-12-13

## 版本检测结果

本机发现并已验证以下更新编辑器：

- 原工程版本：Unity `2021.3.8f1c1`。
- 本机可用版本：Unity `6000.6.11f1`。
- 可执行文件：`C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe`。
- 文件版本：`6000.6.11.3441527`。
- 版本修订：`34837772f4f8`。

已将工程适配到本机可用的更新版本，而不是仅修改版本号。

## 备份与回滚

升级前完整备份位于：

`C:\Users\Cherry\Desktop\FPS_Practice_Demo_Backup_2021.3.8f1c1`

备份排除了可重新生成的 Library、Temp、Logs、obj、UserSettings、ValidationResults 和 Build 目录。

## 依赖升级

| 组件 | 旧版本 | 当前版本 |
| --- | --- | --- |
| Unity | 2021.3.8f1c1 | 6000.6.11f1 |
| uGUI | 1.0.0 | 2.6.0 |
| Test Framework | 1.1.31 | 1.8.0 |
| NUnit | 1.0.6 | 2.1.0 |
| TextMeshPro | 3.0.6 | 移除独立 shim，使用 uGUI 内置 TMP |

移除了项目未使用的 Collab、旧 IDE 集成、Timeline、VisualScripting 以及本机没有且未使用的 Cloth、Vehicles、VR 模块。

删除了不参与构建的旧 `Assets/TextMesh Pro/Examples & Extras` 示例资源，避免旧示例脚本阻塞 Unity 6000 编译；备份中仍保留原始文件。

## API 与代码适配

- `ReflectionProbe`：使用 `UnityEngine.Rendering` 中的枚举和 `size` 属性，`resolution=64`。
- `Mask.showGraphic` 更新为 `Mask.showMaskGraphic`。
- 内置字体从已移除的 `Arial.ttf` 更新为 `LegacyRuntime.ttf`。
- 测试代码使用 `UnityEngine.TestTools.UnityTest`。
- 对象实例标识使用 `EntityId` / `GetEntityId()`，不再把新 ID 隐式转换为 int。
- 对象查找使用 `FindAnyObjectByType` / `FindObjectsByType`。
- 独立控制器不再被无设置组件时的鼠标锁定状态阻止物理和后坐力更新。
- `CharacterController.minMoveDistance=0`，修复极小帧时间下漏报地面接触的问题。
- 修复旧的无效编辑器脚本 `.meta`，由 Unity 重新生成有效 GUID。
- 验证脚本改为等待 Unity 进程结束后读取新 XML，避免读取旧测试报告。

## 序列化升级

- `PhysicsManager`：`serializedVersion 11 → 24`。
- 天空纹理：`TextureImporter serializedVersion 2 → 13`。
- 构建场景已用 Unity 6000 重新打开并保存。
- 烘焙保持手动模式：Unity 6000 场景字段为 `m_BakeOnSceneLoad: 0`；离线检查兼容旧 `m_GIWorkflowMode: 0`。
- 新增 `Assets/Editor/ProjectBuildPipeline.cs`，提供序列化升级、场景保存和 Windows 构建入口。

## 真实 Unity 验证

### EditMode

- **27/27 通过**。

### PlayMode

- PlayMode：**23 通过、1 个仅渲染模式跳过**，当前原生测试合计 **52 个用例**。

覆盖：目标池、零延迟反应时间、动态靶暂停、重力、后坐力、ADS、武器切换、手部动画、弹壳池、场景生成、uGUI 页面、uGUI 设置页和历史记录。

### 离线回归

- **5/5 通过**。
- 每轮 **368 项**资源/静态检查，累计 **1,840 项次**。
- 每轮 **22 个核心逻辑测试**，累计 **110 项次**。

## Windows 独立构建

- 构建目标：Standalone Windows x64。
- 构建结果：**成功**。
- 构建大小：**127,166,514 bytes**。
- 可执行文件：`Build/FPS_Practice_Demo/FPS_Practice_Demo.exe`。
- 构建入口：Unity 菜单 `FPS Practice/Build Windows 64-bit`。

命令：

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
$project = 'C:\Users\Cherry\Desktop\FPS_Practice_Demo'
$args = @('-batchmode','-projectPath',$project,'-executeMethod','FpsPractice.EditorTools.ProjectBuildPipeline.BuildWindows64','-quit','-logFile',"$project\ValidationResults\unity-build.log")
Start-Process -FilePath $unity -ArgumentList $args -Wait -PassThru -NoNewWindow
```

独立包在 `-batchmode -nographics` 下启动并初始化成功，日志没有脚本异常。Player 不保证响应 `-quit`，测试进程已在初始化验证后结束；这不等同于完整的图形化试玩验收。

## 原生测试命令

```powershell
powershell -ExecutionPolicy Bypass -File Tools/run-unity-tests.ps1 -UnityPath "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
```

该脚本现在等待 Unity 进程结束，再读取 EditMode/PlayMode XML 结果。

## 图形化 Gameplay 模拟补充

已使用真实 Unity 图形化 PlayMode 完成 **52/52 项模拟检查**，包括射击、切枪、换弹、暂停、动态靶、uGUI 设置、总结、历史导出和实际截图；独立 Player 在 60/120/144/240 FPS 下分别完成 **47/47 项检查**。

模拟中修复了单样本百分位数越界、持久化测试隔离和运行器生命周期问题。详见 `Docs/GAMEPLAY_SIMULATION_REPORT.md`。

## 验证边界与后续建议

- 已验证真实编译、场景打开、PhysX、uGUI 初始化、原生测试、Windows 构建、实际烘焙和图形化模拟。
- 尚未完成人工视觉复核、音频试听、真实鼠标输入和不同硬件上的 120/144/240Hz 性能 profiling。
- 本次未迁移到 URP/HDRP，保留 Built-in Render Pipeline，避免为版本升级引入不必要的渲染返工。
- 初始导入出现的旧缓存和旧纹理警告已通过缓存刷新与显式序列化写入处理；最终构建、测试和模拟成功。
