# Unity 图形化 Gameplay 模拟验证报告

日期：2026-12-13

## 执行方式与结果

使用 Unity `6000.6.11f1` 的真实图形化 PlayMode，以及独立 Windows Player，执行真实场景组件、PhysX、动画、uGUI、音频状态和文件导出。

- 编辑器图形化模拟：**52/52 通过**。
- 独立 Player 60/120/144/240 FPS 模拟：每组 **47/47 通过**。
- 不是离线桩，也不是只运行单元测试。

## 编辑器模拟覆盖

- 场景引用、uGUI 页面和设置页；
- 六目标池、真实 hitscan 命中、扣血、反应时间和复用；
- 初始目标获得真实渲染可见时间戳；
- ADS FOV、照门对齐和截图；
- 枪声语音池上限；
- 切枪、装备时间、弹药和换弹；
- 暂停/恢复训练时钟、目标和射击；
- uGUI 设置页打开/关闭；
- Audio 页点击、音量滑条、FOV 滑条；
- 画质、帧率、舒适度和左右手按钮；
- 总结、Dynamic Flick、Tracking、Reaction；
- JSON/CSV 导出、结束训练和射击拒绝；
- 启动、ADS、设置和最终截图。

## 编辑器性能采样

| 指标 | 数值 |
| --- | ---: |
| 采样帧数 | 459 |
| P50 | 9.48 ms |
| P95 | 15.48 ms |
| P99 | 58.23 ms |
| 最差帧 | 710.04 ms |
| >16.67 ms / >33.33 ms | 14 / 7 |
| 托管内存差值 | 23,793,664 bytes |

编辑器启动/索引阶段包含在采样中，不能直接等同于独立 Player 帧率。

## 独立 Player 性能采样

每组均为真实独立 Player 的 `-simulate -simulationFps=<fps>` 运行，47/47 项检查通过。结果包含启动开销，目标 FPS 上限不是实际帧率保证。

| 目标 FPS | P50 | P95 | P99 | 最差帧 |
| --- | ---: | ---: | ---: | ---: |
| 60 | 16.67 ms | 16.67 ms | 39.25 ms | 218.64 ms |
| 120 | 12.15 ms | 13.01 ms | 34.10 ms | 215.78 ms |
| 144 | 12.14 ms | 12.96 ms | 36.65 ms | 240.94 ms |
| 240 | 12.24 ms | 12.76 ms | 36.29 ms | 232.10 ms |

详细报告：`ValidationResults/gameplay-simulation-fps-*.txt`。

## 过程中修复的问题

1. **单样本百分位数越界**：单样本直接返回该值，并加入回归断言。
2. **持久化测试污染**：禁用持久化时同时禁止读取和写入；测试在 Session 激活前配置。
3. **模拟生命周期**：运行时 `Start()` 启动，避免编辑器域重载导致驱动未创建。
4. **Unity 6000 YAML 空白层**：使用合法的 `- ''`，避免 Safe Mode。
5. **动态靶受阻停顿**：增加多幅度、多方向、1.5 米脱离候选。
6. **编辑器/Player 烘焙 API 差异**：烘焙设置通过 `#if UNITY_EDITOR` 隔离。
7. **Player 启动场景**：`-simulate` 下从 StartScene 自动进入 SampleScene，正常启动不受影响。
8. **性能报告元数据**：独立记录启动请求 FPS，避免设置恢复默认覆盖报告目标。

## 实际历史导出

当前 Player 导出目录：

`C:/Users/Cherry/AppData/LocalLow/FpsPractice/FPS Practice Demo/FpsPractice`

旧 `DefaultCompany/FPS_Practice_Demo/FpsPractice` 目录仍支持读取和迁移。

验证文件：

- `training-history.json`
- `training-history.csv`
- 原子替换临时文件和 `.bak` 备份机制。

## 截图与复现

- [启动截图](../ValidationResults/gameplay-simulation-start.png)
- [ADS 截图](../ValidationResults/gameplay-simulation-ads.png)
- [设置页截图](../ValidationResults/gameplay-simulation-settings.png)
- [最终截图](../ValidationResults/gameplay-simulation-final.png)

Unity 菜单：`FPS Practice/Run Gameplay Simulation`

独立 Player：

```powershell
.\Build\FPS_Practice_Demo\FPS_Practice_Demo.exe -simulate -simulationFps=120 -logFile .\ValidationResults\standalone-simulation-fps-120.log
```

模拟输出：`ValidationResults/gameplay-simulation.txt` 和 `ValidationResults/gameplay-simulation-fps-*.txt`。

## 稳态压力测试

独立 Player 连续射击 30 秒，预热 2 秒后采样：

- P50/P95/P99：12.10 / 12.43 / 12.57 ms。
- 稳态最差帧：13.06 ms。
- 超过 16.67ms 的帧数：0。
- 托管内存差值：1,032,192 bytes。
- 武器分项已写入 `session.WeaponStatsSummary` 和历史 `weaponBreakdown`。

详见 `ValidationResults/steady-performance.txt`。

## 真实 Windows 输入说明

已加入 `InputAcceptanceDriver`，可模拟真实鼠标转向、ADS、射击、换弹、切枪、移动、跳跃、蹲伏和键盘 UI 操作。

当前桌面前台为“Windows 默认锁屏界面”，系统阻止合成输入，因此真实输入验收被标记为 **BLOCKED**，不是游戏逻辑失败。解锁后运行：

```powershell
.\Build\FPS_Practice_Demo\FPS_Practice_Demo.exe -input-sim -logFile .\ValidationResults\input-acceptance-player.log
```

详见 `Docs/INPUT_PERFORMANCE_ACCURACY_REPORT.md`。
