# 阶段 4：动画与美术实施报告

日期：2026-11-17

## 实施结论

已按约定顺序完成“风格化高品质”阶段 4 的代码、资源与测试接入：

1. 资源规范与性能预算；
2. 第一人称双手与同步动画；
3. 武器/靶子/环境细节材质；
4. 可保存环境、反射探针和烘焙入口；
5. 分阶段机械音效、弹壳落地和脚步声；
6. 性能与原生回归。

这完成了程序化动画与资源增强，不等同于人工角色骨骼动画、完整商业级 PBR 模型包或已完成光照烘焙。

## 1. 资源规范与导出

- 新增 `Docs/ART_PIPELINE.md`，定义材质槽、纹理、动画同步、池化和性能规范。
- 新增 `Assets/Editor/ProceduralAssetExporter.cs`：
  - `FPS Practice/Export Procedural Meshes` 导出步枪、手枪、靶子、碰撞网格和靶场网格；
  - 保留现有资产 GUID 和引用；
  - `FPS Practice/Bake Range Lighting` 提供实际烘焙入口。
- 纹理生成脚本固定随机种子，可重复生成。

## 2. 第一人称双手与动画

新增 `FirstPersonRig`：

- 每只手包含手掌、四指、拇指和袖口，分别有 Glove/Sleeve/Skin 材质。
- 双手是武器模型子节点，不使用世界坐标追赶，因此不会与武器独立漂移。
- 支持状态：Idle、Move、ADS、Fire、Reload、Equip、Inspect。
- 动画状态由实际武器状态驱动：
  - `WeaponState` 提供换弹进度；
  - `WeaponController` 提供切枪进度与 ADS；
  - `WeaponView` 提供开火回弹、移动和检查；
  - `PracticeSession/Initialization` 统一暂停。
- G 键进入检查动画。

新增 `Rig_CreatesHandsAndSynchronizesState` 原生测试，验证双手数量、父子关系及 Reload/ADS 状态。

## 3. 细节材质与纹理

新增可复现纹理及生成脚本：

- `WeaponDetail.png`、`WeaponRoughness.png`、`WeaponAO.png`；
- `TargetDetail.png`；
- `RangeConcrete.png`、`RangeMetal.png`、`RangeRubber.png`。

接入：

- Gunmetal、Polymer、Grip 的细节/粗糙度/AO；
- 六种靶面材质的细节纹理；
- 混凝土、金属和橡胶环境材质。

纹理为 512×512，低对比，不遮挡靶心、瞄具或标识；粗糙度/AO 使用线性数据，BaseColor 使用 sRGB。

## 4. 灯光与可保存环境

- 环境生成对象改为 `HideFlags.None`，允许保存和烘焙。
- `InitializeExistingEnvironment` 会复用已保存对象，避免重复生成。
- 静态环境可参与烘焙，动态靶、武器和特效不参与静态烘焙。
- 添加 `Range Reflection Probe`，Baked、64 分辨率，覆盖整个靶场。
- 发光灯具材质改为 BakedEmissive。
- 场景启用手动烘焙；Unity 6000 使用 `m_BakeOnSceneLoad: 0`，旧版对应 `m_GIWorkflowMode: 0`。
- 三组无阴影点光源继续保留，避免无意义的实时光照开销。

当前已用 Unity 6000.6.11f1 完成导入、测试、构建和实际烘焙，已生成 1 张 Lightmap 和 1 个反射探针。

## 5. 音效与视觉反馈

新增：

- `ReloadInsert.wav`：弹匣插入；
- `ReloadCharge.wav`：拉栓/上膛；
- `ShellDrop.wav`：弹壳落地；
- `Footstep.wav`：脚步。

行为同步：

- 换弹在约 45% 和 88% 进度播放阶段音效；
- 弹壳到达地面后停住，仅触发一次落地声；
- 脚步由真实移动速度和落地状态驱动；
- 暂停时动画、音效进度与逻辑保持一致。

所有音频均为 44.1kHz、单声道、16-bit PCM，使用固定随机种子生成并检查无削波。

## 6. 性能与回归

最终五轮离线验证均通过：

- 每轮 297 项资源/静态检查，累计 **1,485 项次通过**；
- 每轮 19 个核心逻辑测试，累计 **95 项次通过**；
- 5 次编译全部通过；
- `git diff --check` 无空白错误。

最新微基准：

- Rifle：约 0.510 ms/build；
- Sidearm：约 0.221 ms/build；
- Target visual：约 0.130 ms/build；
- Target collision：约 0.018 ms/build；
- Range environment：约 0.870 ms/build；
- WeaponState：约 5.7 ns/call，1,000,000 次操作约 40 bytes 累计分配。

微基准不包含 Unity 渲染、GPU、PhysX cooking 或真实帧时间。

## 验证边界与剩余工作

工程现有 **50 个 Unity 原生测试**，已使用 Unity 6000.6.11f1 全部执行通过；已实际烘焙 1 张 Lightmap 和 1 个反射探针。

需要在 Unity 中继续验收：

1. 双手比例、握持位置、ADS 瞄具对齐及穿模。
2. 开火、换弹、切枪和检查的动画手感及暂停恢复。
3. 细节材质、纹理 UV、灯光、反射和实际烘焙效果。
4. 弹壳落地、脚步与换弹阶段音效。
5. uGUI、历史导出及持续射击下的真实 CPU/GPU/GC 表现。

若继续追求写实商业级画面，还需要正式的绑定手臂/武器模型、人工动画、UV/PBR 贴图和最终光照烘焙；这些资源未在本离线环境中伪造完成。
