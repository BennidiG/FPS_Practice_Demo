# P0/P1/P2 修复与验证报告

日期：2026-12-13

## 修复结论

已完成审计中列出的 P0、P1、P2 修复与遗留清理，并补充设置页 uGUI 化。最终执行五轮离线回归，全部通过。

## P0：零延迟反应时间归零

### 根因

`WeaponController.TryShoot` 在击杀目标后先调用 `RespawnTarget`。零延迟重生会立即执行 `PlaceTarget` 和 `ConfigureForSpawn`，把 `SpawnTime` 重置为当前时间，导致随后计算反应时间/TTK 为 0。

### 修复

- 在重生前保存 `float spawnTime = target.SpawnTime`。
- 使用捕获值计算 `TimeNow - spawnTime`。
- `PracticeSession.RegisterShot` 对时间差再做非负钳制。
- `ShootTarget` 增加首次可见时间标记：`MarkVisible`、`HasVisibleTime`。
- `TargetSpawner.LateUpdate` 只在目标首次进入可见帧时记录时间，不再把放置时间误当作真实可见时间。

新增 `ZeroDelayRespawn_PreservesReactionTime` PlayMode 回归测试，验证零延迟重生仍保留反应时间。

## P1：一致性与可访问性加固

### 输入与计时

- Q 切枪增加 `WeaponCount > 0` 防御。
- 新增统一 `InputBindings`，支持跳跃、冲刺、蹲伏、换弹、检查、场景切换、重置、总结、性能、设置、武器切换和 UI 页面切换。
- 键位使用 PlayerPrefs 持久化；非法 `KeyCode.None` 自动回退默认键。
- `MoveCamera` 只在实际鼠标输入时计算瞄准误差。
- `TargetSpawner.GetMinimumAimError` 改为点积取最大值后只计算一次 Acos，减少逐目标三角函数开销。

### 历史写盘

- 训练记录反复查看或导出会更新同一场记录，不重复追加。
- 历史 JSON/CSV 写入加入 1 秒防抖。
- 手动导出会立即强制写入。
- `PersistenceEnabled = false` 可关闭磁盘持久化，适合隐私模式和测试。
- 损坏历史 JSON 不会直接清空当前内存记录。

### 弹壳碰撞

`ImpactEffectPool` 在地面检测之外增加 `Physics.SphereCast`，对 Environment 层障碍物进行碰撞检测，弹壳不再只检查 Y 地面。

### 可访问性设置

新增并持久化：

- cm/360 灵敏度；
- counts/cm 输入校准；
- 移动速度；
- FOV（45–100）；
- 主音量；
- 准星尺寸；
- 准星颜色（红/绿/青/白）；
- 全部主要操作键位。

设置页已新增 `TrainingSettingsUI`，使用真正的 Overlay uGUI 控件：Slider、Button、Text、CanvasScaler 和 GraphicRaycaster。`Initialization.OnGUI` 仅作为无组件时的回退。

设置页支持：

- General/Keys 两个标签页；
- 滑条实时修改；
- 准星颜色循环；
- 恢复默认设置；
- 15 个动作的点击重绑定；
- 暂停/恢复；
- 修正键位列表与底部按钮重叠的问题。

新增 `SettingsUI_BuildsControlsAndTogglesVisibility` 原生测试，验证 11 个滑条、15 个键位按钮及设置页显隐。

当前工程共有 **52 个原生测试用例**（28 个 EditMode、24 个 PlayMode），其中本次新增零延迟反应时间、首次可见时间和 uGUI 设置页测试。

## P2：遗留清理

- 删除 `GameSettings` 中已被新 cm/360 体系替代的旧鼠标灵敏度常量和 `SanitizeMouseSensitivity`。
- 测试统一迁移到 `AimSensitivity`。
- 移除运行时对旧鼠标灵敏度 API 的依赖。
- 保留 `GameSettings` 的移动速度校验与有限数值工具。

## 验证结果

最终五轮均为 PASS：

| 轮次 | 资源/静态检查 | 编译 | 核心逻辑测试 |
| --- | ---: | --- | ---: |
| 1 | 368 通过 | 通过 | 22/22 |
| 2 | 368 通过 | 通过 | 22/22 |
| 3 | 368 通过 | 通过 | 22/22 |
| 4 | 368 通过 | 通过 | 22/22 |
| 5 | 368 通过 | 通过 | 22/22 |

累计：**5 次编译、1,840 项次资源/静态检查、110 项次核心逻辑测试**。

覆盖：

- 零延迟反应时间；
- 首次可见时间只赋值一次；
- cm/360 与 counts/cm 校验；
- 键位默认值、重绑定与非法键回退；
- 历史导出、PB、CSV/JSON；
- 后坐力、模型网格、轨迹、命中区域；
- uGUI 设置页结构、显隐与场景引用。

源代码与设置文件的 `git diff --check`（排除生成的 Library 缓存）无空白错误。

## 后续 Unity 6000 实际验收

本机随后检测并使用 **Unity 6000.6.11f1** 完成真实验证：

- EditMode **27/27** 通过，PlayMode **19/19** 通过。
- 零延迟反应时间、uGUI 设置页、弹壳池、重力、后坐力、动态靶和历史记录均已实际执行。
- Windows x64 独立构建成功，详见 `Docs/UNITY_6000_MIGRATION.md`。

## 图形化模拟补充修复

随后使用 Unity 6000.6.11f1 图形化 PlayMode 完成 **52/52 项模拟检查**：

- 修复单样本反应时间导致 `TrainingAnalytics.Percentile` 越界的问题。
- 修复模拟导出历史后，原生测试重新读取用户历史造成的隔离问题。
- `PersistenceEnabled=false` 现在同时禁止读取和写入历史，测试在 Session 激活前完成配置。
- 模拟运行器改为运行时 `Start()` 启动，避免编辑器域重载导致驱动未创建。

详见 `Docs/GAMEPLAY_SIMULATION_REPORT.md`。

仍需人工确认图形化画面、不同分辨率下的 UI 布局、真实鼠标输入、音频试听、历史文件长期写入和 120/144/240Hz 性能 profiling。
