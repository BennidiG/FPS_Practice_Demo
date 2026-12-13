# 阶段 4 美术资源与性能规范

## 目标与约束

- Unity 6000.6.11f1，Built-in Render Pipeline。
- 目标画面：1080p、120 FPS；先满足输入和帧时间，再增加细节。
- 开火、换弹、切枪和命中路径禁止 Instantiate/Destroy。
- 靶子、弹孔、弹壳、枪口/命中特效必须使用固定池。
- 所有资产命名使用 PascalCase；材质槽顺序不得擅自改变。
- 原始网格保留程序化生成方式，定稿后使用 `FPS Practice/Export Procedural Meshes` 导出到 `Assets/Generated/Models`，保留原资产 GUID 和引用。

## 材质槽约定

### 武器

0 Gunmetal、1 Polymer、2 Accent、3 Grip、4 Sight。枪管朝局部 +Z，使用米制尺寸。

### 靶子

0 Outer、1 White、2 Red、3 Gold、4 Dark、5 Blue。局部 Y 为厚度轴，-Y 为正面。

### 靶场

0 Floor、1 Wall、2 Metal、3 Accent、4 SafetyYellow、5 Rubber、6 Light、7 White、8 WarningRed。

## 纹理

- 武器/靶子细节：512×512，必要时升级 1K；Normal/Roughness/AO 不强制外部资源。
- BaseColor 使用 sRGB；Roughness/AO 使用线性数据，sRGBTexture=0。
- 环境使用低对比 Trim/Detail Texture，不能遮挡靶道和瞄具。
- 禁止无授权下载资产；自制纹理使用固定随机种子，生成脚本必须可复现。

## 动画与同步

- 开火、换弹、切枪、ADS、检查使用实际武器状态驱动，不创建独立计时器。
- 换弹进度来自 WeaponState，切枪进度来自 WeaponController，暂停来自 Initialization/PracticeSession。
- 第一人称双手是武器模型子节点，禁止世界坐标追赶。

## 灯光

- 静态环境可烘焙；动态靶、武器、弹孔和弹壳不烘焙。
- 灯光以冷色顶灯为主，保留三组无阴影点光源，避免过量实时灯。
- 烘焙入口：`FPS Practice/Bake Range Lighting`。当前离线环境未执行烘焙。
- 发光靶心、瞄具和枪口闪光不得影响准星可读性。

## 验收

1. 无粉色材质、丢失引用、空动画状态或重复对象。
2. 连续开火与切枪没有新增对象池外实例。
3. ADS、换弹、切枪、检查状态不冲突。
4. F8 与 Unity Profiler 中无持续 GC/PhysX cooking 峰值。
5. 实机画面与性能验收前，不将程序化细节称为完整商业级美术。
