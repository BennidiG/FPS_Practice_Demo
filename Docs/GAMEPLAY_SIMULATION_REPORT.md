# Unity 图形化 Gameplay 模拟验证报告

日期：2026-12-13

## 执行方式

使用本机 Unity `6000.6.11f1` 的真实编辑器图形化 PlayMode，打开 `Assets/Scenes/SampleScene.unity`，由运行时驱动调用真实场景组件完成操作。

不是离线桩、不是只读静态检查，也不是只运行单元测试。

## 模拟结果

**38/38 项模拟检查通过，Unity 退出码 0。**

覆盖：

- 场景引用、uGUI 页面和设置页；
- 初始六目标池；
- 真实 hitscan 命中、目标扣血、反应时间和目标复用；
- 步枪切手枪、切枪装备时间、弹药消耗；
- 手动换弹开始、实际换弹完成和弹匣恢复；
- 暂停时训练时钟、目标位置和射击输入冻结；
- 恢复训练；
- uGUI 设置页打开/关闭；
- 真实训练总结页面；
- Dynamic Flick 开始、目标运动及暂停冻结；
- Tracking 三目标场景；
- Reaction 单目标场景和真实射击；
- JSON/CSV 历史导出及文件存在性；
- 训练结束后总结与射击拒绝；
- 两张实际渲染截图。

## 模拟中发现并修复的问题

1. **单样本百分位数越界**  
   只有一次反应样本时，`TrainingAnalytics.Percentile` 会访问第二个元素，导致总结页面抛出 `ArgumentOutOfRangeException`。现在单样本直接返回该值，并补充 0.5/0.95 回归断言。

2. **持久化测试污染**  
   模拟实际导出历史后，测试创建 Session 时重新读入用户历史，导致测试数量断言失败。现在 `PersistenceEnabled=false` 同时禁止读取和写入，测试在 Session 激活前设置该状态，不删除用户历史文件。

3. **模拟运行器生命周期**  
   使用运行时 `Start()` 自动启动，避免编辑器域重载造成驱动未创建。

4. **Unity 6000 空白层 YAML**  
   空白层使用合法的 `- ''` 表示，避免把 YAML 列表项误清理为非法形式。

## 实际性能采样

采样来自 **Unity Editor 图形化 PlayMode**，包含启动和编辑器开销，不能直接当作独立 Player 帧率。

| 指标 | 数值 |
| --- | ---: |
| 采样帧数 | 436 |
| 帧时间 P50 | 7.28 ms |
| 帧时间 P95 | 13.82 ms |
| 帧时间 P99 | 20.18 ms |
| 最差帧 | 774.59 ms |
| >16.67 ms / >33.33 ms | 6 / 3 |
| 托管内存差值 | 23,388,160 bytes |

最差帧发生在编辑器启动/索引阶段，不是连续射击阶段。需要独立 Player 或 Unity Profiler 才能判断真实目标设备的帧率预算。

日志中有一次 `UnityEditor.Search.SearchDatabase` 索引异常，堆栈属于 Unity 编辑器搜索系统，不来自训练脚本；模拟后续全部通过。

## 历史导出

实际写入目录：

`C:/Users/Cherry/AppData/LocalLow/DefaultCompany/FPS_Practice_Demo/FpsPractice`

验证文件：

- `training-history.json`
- `training-history.csv`

JSON 中包含本次模拟的 Reaction 场景。

## 截图

- [启动场景截图](../ValidationResults/gameplay-simulation-start.png)
- [最终场景截图](../ValidationResults/gameplay-simulation-final.png)

截图由 Unity 实际渲染输出，供进一步人工视觉复核。

## 复现命令

Unity 菜单：`FPS Practice/Run Gameplay Simulation`

命令行：

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
$project = 'C:\Users\Cherry\Desktop\FPS_Practice_Demo'
$arguments = @('-projectPath',$project,'-executeMethod','FpsPractice.EditorTools.GameplaySimulationRunner.RunGameplaySimulation','-logFile',"$project\ValidationResults\gameplay-simulation-unity.log")
Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
```

结果文件：

- [模拟报告](../ValidationResults/gameplay-simulation.txt)
- [Unity 日志](../ValidationResults/gameplay-simulation-unity.log)
