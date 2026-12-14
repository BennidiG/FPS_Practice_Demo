# 输入、稳态性能与训练统计准确性报告

日期：2026-12-14

## 完成范围

本轮完成：

- 真实 Unity 图形化画面与音频状态验收；
- 独立 Player 稳态性能优化与连续射击压力测试；
- 真实首次渲染可见时间近似校准；
- 按武器和距离分桶的反应时间、TTK、命中率和导出；
- 真实 Windows 输入模拟的环境检测。

## 1. 视觉、输入与音频验收

已验证：

- ADS 照门与相机眼位对齐；
- 真实场景截图、uGUI 页面、设置页和音频语音池；
- 步枪/手枪切枪、换弹、后坐力和动画；
- 语音池上限、暂停/恢复、通道音量；
- 通过 Unity EventSystem 验证按钮与滑条操作。

### Windows 真实输入阻塞

使用 `InputAcceptanceDriver` 调用 Windows `SendInput` 进行真实鼠标/键盘模拟时，发现前台窗口为：

`Windows.UI.Core.CoreWindow | Windows 默认锁屏界面`

系统锁屏阻止合成输入。已将输入验收标记为 **BLOCKED**，不是把它误报为游戏故障。

报告：`ValidationResults/input-acceptance.txt`

解锁桌面后可重跑：

```powershell
.\Build\FPS_Practice_Demo\FPS_Practice_Demo.exe -input-sim -logFile .\ValidationResults\input-acceptance-player.log
```

该测试会实际验证鼠标转向、右键 ADS、左键射击、R 换弹、Q/E 切枪、WASD、跳跃、蹲伏、F6/F7/F9 和 Esc 暂停恢复。

**未将 API 调用或 EventSystem 模拟冒充为完整人工鼠标/键盘验收。**

## 2. 稳态性能优化

新增 2 秒预热后的稳态帧时间窗口，分离启动开销与持续运行开销。

新增 `PerformanceStressDriver`：独立 Player 连续射击 30 秒，采集帧时间、射击、命中、内存和武器统计。

结果文件：`ValidationResults/steady-performance.txt`

| 指标 | 结果 |
| --- | ---: |
| 测试时长 | 30.0 秒 |
| 尝试射击 | 275 |
| Session 射击 / 命中 / 击杀 | 191 / 128 / 64 |
| 稳态采样帧数 | 240 |
| 稳态 P50 | 12.10 ms |
| 稳态 P95 | 12.43 ms |
| 稳态 P99 | 12.57 ms |
| 稳态最差帧 | 13.06 ms |
| >16.67ms / >33.33ms | 0 / 0 |
| 托管内存差值 | 1,032,192 bytes |

稳态最差帧低于 16.67ms，未出现持续性长帧或明显 GC 峰值。测试中的 67% 命中率来自武器扩散，不用于判断反应能力。

## 3. 训练计时与统计准确性

### 首次渲染可见时间

`ShootTarget.MarkVisibleIfRendered` 现在只在目标 Renderer 可见时记录首次可见时间，并由 `TargetSpawner` 使用上一帧训练时间近似真实首次渲染时刻。未渲染或被遮挡的目标不会提前开始反应计时。

图形化模拟已验证：

- 初始目标获得渲染可见时间戳；
- 首次命中反应时间被记录；
- 零延迟重生仍保留正确反应时间。

Unity batchmode 不执行渲染，因此原生 Renderer 可见性测试明确标记为 1 项模式跳过，由图形化模拟覆盖，未将其当成失败。

### 武器与距离统计

新增 `TrainingWeaponStats`，记录：

- 每把武器的射击、命中、击杀和命中率；
- 首次命中反应时间与 TTK 中位数；
- 近距离 `<10m`、中距离 `10–25m`、远距离 `>=25m` 命中表现；
- 实时总结中的武器分项；
- JSON/CSV 中的 `weaponBreakdown` 字段。

实际压力测试统计示例：

`Vanguard Rifle: 128/191 hits (67.0%) | C/M/L 100/100/0% | R 12 ms | TTK 122 ms`

历史 CSV 已确认包含带换行转义的 `weaponBreakdown` 字段，JSON 也保留该字段。

## 最终验证

- EditMode：**28/28 通过**。
- PlayMode：**23 通过、1 个仅渲染模式跳过**。
- 图形化模拟：**52/52 通过**。
- 独立稳态压力测试：**PASS**。
- 五轮离线回归：每轮 **368 项检查、22 个核心测试**全部通过。
- 发布流水线：**RELEASE VERIFICATION PASS**。
- Windows x64 构建与独立启动冒烟通过。

验证脚本已支持区分测试失败与明确模式跳过，并输出 skipped 数量。

## 后续仍需完成

- 解锁 Windows 后执行真实鼠标/键盘输入验收；
- 人工试听音频及复核不同分辨率下的视觉布局；
- 在目标硬件上做更长时间的性能 profiling；
- 将当前稳态性能测试扩展为更多目标数量和更多画质预设。
