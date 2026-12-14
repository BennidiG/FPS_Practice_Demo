# 阶段 1–7 执行与验证报告

日期：2026-12-13

## 完成结论

已按顺序执行后续优化清单第 1–7 步，并完成实际 Unity、Player、离线及发布验证。

- Unity 原生测试：**52/52 个用例**（28 EditMode、24 PlayMode；其中 1 个仅渲染模式跳过）。
- 图形化编辑器模拟：**52/52 通过**。
- 独立 Player 60/120/144/240 FPS 模拟：每组 **47/47 通过**。
- 五轮离线回归：每轮 **368 项**检查、22 个核心测试，全部通过。
- 发布流水线：**RELEASE VERIFICATION PASS**。
- Windows x64 独立包和 `BUILD_INFO.json` 已生成。

## 1. 真实画面、输入与 ADS

- 按程序化模型实际照门坐标校准 ADS：步枪 `Y=-0.116`，手枪 `Y=-0.085`。
- 新增 `WeaponView.GetSightPosition()`，验证照门与相机眼位对齐。
- 增加 ADS 截图、设置页截图和最终场景截图。
- 使用 Unity EventSystem 验证按钮点击与 Slider 值变化。
- 验证 FOV、音量、画质、帧率、舒适度、左右手、暂停、恢复及设置页显隐。
- 加入 `-simulate` 才启用的独立 Player 模拟入口，正常试玩不会自动执行测试。

产物：

- `ValidationResults/gameplay-simulation-ads.png`
- `ValidationResults/gameplay-simulation-settings.png`
- `ValidationResults/gameplay-simulation-start.png`
- `ValidationResults/gameplay-simulation-final.png`

## 2. 灯光与靶场烘焙

- 静态标记靶场生成几何和已保存对象。
- 灯光明确设为 Baked；编辑器专用属性通过 `#if UNITY_EDITOR` 隔离，避免 Player 编译引用不存在的 API。
- 实际执行烘焙并保存场景。

验证结果：

- **1 张 Lightmap**。
- **1 个烘焙反射探针**。
- `SampleScene` 已保存 `LightingDataAsset`。
- 场景使用 `m_BakeOnSceneLoad: 0`，保持手动烘焙工作流。

日志：

- `ValidationResults/range-lighting-bake.log`
- `ValidationResults/range-lighting-validation.log`

## 3. 音频分轨与语音池

`FeedbackController` 改为固定 AudioSource 语音池：

- 枪声最多 6 路；
- 机械、命中、环境最多 4 路；
- 脚步最多 2 路；
- 总语音池大小可配置；
- 最老语音抢占，避免全自动射击时无限叠加；
- 支持枪声、命中、机械、脚步、环境独立音量；
- 暂停时暂停声音，恢复时继续；
- 减少闪光选项可关闭枪口/命中闪光。

原生 `VoicePool_LimitsChannelsAndPausesAudio` 已验证语音上限和暂停恢复。未将状态测试冒充为人工试听。

## 4. 画质、帧率与滚动性能统计

新增：

- Low/Medium/High 画质预设；
- 60/120/144/240 FPS 上限切换；
- F9 画质切换；
- 240 帧滚动窗口；
- F8 面板 P50/P95/P99、最差帧、超阈值帧数、射击和重生耗时。

### 独立 Player 实测

每组均为真实 Player 模拟，47/47 项检查通过。数据包含场景启动开销，不能视为所有设备的性能保证。

| 目标 FPS | 帧时间 P50 | P95 | P99 | 最差帧 | 托管内存差值 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 60 | 16.67 ms | 16.67 ms | 39.25 ms | 218.64 ms | 2,600,960 B |
| 120 | 12.15 ms | 13.01 ms | 34.10 ms | 215.78 ms | 2,535,424 B |
| 144 | 12.14 ms | 12.96 ms | 36.65 ms | 240.94 ms | 2,617,344 B |
| 240 | 12.24 ms | 12.76 ms | 36.29 ms | 232.10 ms | 2,535,424 B |

报告文件：

- `ValidationResults/gameplay-simulation-fps-60.txt`
- `ValidationResults/gameplay-simulation-fps-120.txt`
- `ValidationResults/gameplay-simulation-fps-144.txt`
- `ValidationResults/gameplay-simulation-fps-240.txt`

120/144/240 目标上限并不保证达到对应帧率，当前机器上仍需结合目标设备 Profiler 判断瓶颈。

## 5. 玩法与边界加固

- 动态轨迹受阻时尝试多个幅度和多方向脱离候选，避免目标卡在障碍边缘。
- 增加 1.5 米脱离候选，处理目标已处于非法位置的情况。
- 新增 `MotionRecoveryCount`，验证目标能够恢复运动。
- 弹壳新增真实 Environment 层墙体碰撞测试。
- 增加零延迟重生、单样本百分位、暂停、重置和历史隔离回归。
- 原生 `DynamicTargets_RecoverFromBlockedTrajectory` 和 `Shell_StopsAtObstacle` 均通过。

## 6. 可访问性、设置与数据安全

- 设置版本号升级为 2，旧配置可读取并补默认值。
- 键位冲突检测和重复绑定提示。
- 新增画质/帧率动作、历史清空动作，当前 15 个可重绑定操作。
- 舒适度模式：减少枪口闪光、镜头摆动和视觉后坐力。
- 左手视角切换。
- 独立音频页和音频专用重置，不影响灵敏度或画质。
- 历史 JSON/CSV 使用 `.tmp` 临时文件替换，并保留 `.bak`。
- `PersistenceEnabled=false` 同时禁止历史读取和写入。
- 支持旧 `DefaultCompany/FPS_Practice_Demo` 历史目录迁移。
- History 页面 Delete 清空历史，测试不删除用户文件。

## 7. 发布、CI 与仓库整理

- 新增 `Tools/verify-release.ps1` 统一验证入口。
- 新增 `BUILD_INFO.json`：Unity 版本、产品名、公司名、版本号、构建时间和场景数。
- 构建脚本支持编辑器专用设置隔离、场景保存和 Windows x64 构建。
- 独立包启动冒烟通过。
- `Library/Temp/Logs/obj/UserSettings/Build/Builds` 仅从 Git 索引移除，工作区文件和源码改动均保留。
- `.gitignore` 增加 `Assets/_Recovery/`，避免恢复场景进入版本控制。

发布结果：

- `Build/FPS_Practice_Demo/FPS_Practice_Demo.exe`
- `Build/FPS_Practice_Demo/BUILD_INFO.json`
- `ValidationResults/release-verification.txt`

## 本轮输入、稳态与统计增强

- 新增真实首次渲染可见时间近似校准，并验证初始目标时间戳。
- 新增按武器和距离分桶的反应时间、TTK 和命中率，写入 `weaponBreakdown`。
- 独立 Player 连续射击 30 秒：稳态 P50/P95/P99 为 **12.10/12.43/12.57ms**，最差帧 **13.06ms**，无超过 16.67ms 的帧。
- 真实 Windows 输入验收因系统锁屏被标记为 **BLOCKED**，解锁后可运行 `-input-sim`，详见 `Docs/INPUT_PERFORMANCE_ACCURACY_REPORT.md`。

## 仍需人工或后续设备完成的工作

- 实际人工视觉复核、音频试听和真实鼠标/键盘操作体验。
- 不同硬件上的 120/144/240Hz Profiler 和独立帧预算验收。
- 正式 FBX 手臂/武器、骨骼动画、完整 UV/PBR 和最终商业级美术。
- 高级训练分析、场景编辑器、训练计划、排行榜和云存档。

这些不属于本次 1–7 步的未完成代码阻塞项，而是后续人工验收或阶段 8–10 的扩展任务。
