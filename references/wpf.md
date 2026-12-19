# WPF 接入 · LiquidGlass 材质库

随包的 `assets/wpf/src/LiquidGlass/` 是唯一需要的东西：纯 CPU 合成、零第三方依赖，只依赖 WPF。
它做的是**透过一块圆角玻璃看你窗口背后的真实桌面**——不是模糊你自己界面里的内容。

## 0. 先过一遍前置条件

| 检查 | 不满足时 |
| --- | --- |
| TFM 能到 `net10.0-windows10.0.19041.0`，或降到 `net8.0-windows`（库没用 net10 专有 API） | 换方案，别硬改 |
| 宿主项目 `UseWPF=true` | 必须开 |
| 窗口能 `WindowStyle="None"` + `AllowsTransparency="True"` | 少了透明会整块盖住玻璃 |
| 系统 ≥ Win10 2004（19041），DWM 合成开着 | `ExcludeFromCapture` 返回 false → 走不透明外观 |
| 玻璃面积不大（≤ 约 420×96 是原始设计场景） | 大面积会吃满 UI 线程 |

## 1. 引用

```xml
<ItemGroup>
  <!-- 路径按你把 LiquidGlass 目录放在哪来写 -->
  <ProjectReference Include="..\src\LiquidGlass\LiquidGlass.csproj" />
</ItemGroup>
```

跨项目复用时：把 `assets/wpf/src/LiquidGlass/` 整个目录（8 个 `.cs` + csproj）拷进解决方案，或做子模块；源码也发布在
<https://github.com/JudeKwong/Liquid-Glass-Skill>。没有 NuGet 包。

## 2. 最小骨架

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:lg="clr-namespace:LiquidGlass;assembly=LiquidGlass"
        WindowStyle="None" AllowsTransparency="True" Background="Transparent">
  <Grid>
    <!-- 玻璃在最底层，尺寸=卡片尺寸 -->
    <lg:LiquidGlassLayer x:Name="Glass" CornerRadius="36"/>
    <!-- 内容叠在上面，负责命中测试与视觉 -->
    <Border Background="Transparent">
      <StackPanel Margin="24">…</StackPanel>
    </Border>
  </Grid>
</Window>
```

```csharp
public MainWindow()
{
    InitializeComponent();
    Glass.Material = GlassMaterial.Liquid();
    Glass.Material.Shadow = 0;          // 卡片用法必须；inset=0 时投影只剩边沿黑圈
    Glass.IsActive = false;             // 先别开，等排除抓屏成功

    Loaded += (_, _) =>
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        var excluded = DesktopBackdropCapture.ExcludeFromCapture(hwnd, true);
        if (!excluded) return;          // 绝不半透明残影：保持 IsActive=false
        Glass.IsActive = true;
    };

    Closed += (_, _) =>
    {
        Glass.IsActive = false;         // 先停定时器
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) DesktopBackdropCapture.ExcludeFromCapture(hwnd, false);
    };
}
```

`ExcludeFromCapture` 的实质是 `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)`：让 DWM 在捕获路径里挖掉这个窗口，`BitBlt` 才拿得到「背后的桌面」。它必须在 `HWND` 存在之后、第一次抓屏之前调用；`Closed` 里要还原，否则这个窗口在别人的截图/录屏里会一直是块黑洞。

## 3. 五条布局约定

1. **叠放**：玻璃是 `Grid` 的第一个子元素（最底层），内容在它上面。图层构造时已 `IsHitTestVisible=false`，鼠标天然穿透。
2. **要拖窗口**：在内容层放一个 `Background="Transparent"` 的 `Border` 接 `MouseLeftButtonDown → DragMove()`；不要给玻璃本身挂事件。
3. **圆角**：`CornerRadius` 单位 DIP，填卡片圆角值即可（内部会夹到短边一半）。**不要**再套 `Clip`/`ClipToBounds` 裁圆角，合成器已用解析覆盖率抗锯齿，二次裁切会出双边锯齿。
4. **尺寸**：`LiquidGlassLayer` 没有重写 `MeasureOverride`，不会自适应内容。放进 `Grid`/`Canvas` 或用 `Width/Height`；放进 `StackPanel` 会量到 0 高。
5. **外投影自己画**：`inset=0` 下没有真实外投影，需要的话在内容层用 `DropShadowEffect`，并保持 `Shadow=0`。

## 4. API 速查

命名空间 `LiquidGlass`，程序集 `LiquidGlass`。

| 类型 | 用途 | 关键成员 |
| --- | --- | --- |
| `LiquidGlassLayer : FrameworkElement` | 唯一要放进 UI 的类型 | `Material`、`CornerRadius`（默认 28）、`IsActive`（默认 false）、`HasFailed`（只读）、`ResetFailure()`、`RequestRedraw()` |
| `GlassMaterial` | 材质参数 | 见下表；`Liquid()`、`Frosted()`、`ForPreset(name)`、`Clone()`、`Normalize()` |
| `GlassSpec` | 像素级着色参数（`record struct`） | `For(material, pixelsPerDip, cornerRadiusDip, insetDip)`；图层内部固定 `insetDip: 0` |
| `DesktopBackdropCapture` | GDI 抓屏 + 排除出捕获 | `Capture(x, y, w, h, backdrop)`、`Dispose()`、**`static ExcludeFromCapture(hwnd, exclude)`** |
| `GlassBackdrop` | 背景纹理 + mip 链 | `Base`、`Mips`、`EnsureSize(w, h)`、`BuildMips()` |
| `GlassCompositor` | 逐像素合成 | `DrawOverlay(bg, dst, winX, winY, winW, winH, spec)`（`dst` 预乘 BGRA，调用前清零） |
| `GlassDiagnostics` | 日志出口 | `static Action<string>? Log`；默认静默，回调异常被吞 |
| `GlassSelfTest` | 免窗口自检 | `Verify()`、`RenderGolden()`、`ExpectedHash` |
| `GlassMode` | 宿主层的四态字符串 | `Off / LiquidPreset / Frosted / Custom`、`Normalize`、`IsEnabled`；不参与渲染 |

注意：`LiquidGlassLayer` 的三个属性都是普通 CLR 属性，**不是依赖属性** → 不能 `Binding`、不能用 Storyboard 动画、不能放进 `Style` setter 动态切。

## 5. 参数

| 字段 | Liquid | Frosted | 夹取范围 | 视觉作用 |
| --- | --- | --- | --- | --- |
| `Transparency` | 0.95 | 0.72 | 0–1 | 1 = 完全不染色；0 = 全染色 |
| `Blur` | 0.50 | 1.00 | 0–1 | ≥0.25 即全模糊，再往上只是加深 LOD |
| `Refraction` | 30 | 8 | 0–80（DIP） | 边沿最大采样位移 |
| `Edge` | 24 | 10 | 1–80（DIP） | 折射带宽度 |
| `Dispersion` | 0.30 | 0.10 | 0–1 | R/B 采样位移的相对差（只在清晰通道生效） |
| `Highlight` | 0.80 | 0.55 | 0–1.5 | 边沿高光 + vibrancy 提亮 |
| `Shadow` | 0.30 | 0.28 | 0–1 | 图层用法置 0 |
| `Tint` | `0xFFFFFF` | `0xF2F4FA` | 低 24 位 | `0xRRGGBB`，染色 |

调参方向：

| 想要 | 调 |
| --- | --- |
| 更像纯水（透且清楚） | `Transparency 1.0` + `Blur 0` + `Refraction` 小 |
| 更糊 | `Blur` 0.25 → 1.0 |
| 边沿更有存在感 | `Refraction` 与 `Edge` 同抬，比值 1–1.8（如 40/32） |
| 色散更明显 | 先把 `Blur` 降到 0.25 以下（否则色散不参与），再 `Dispersion` 0.3→0.5 或抬 `Refraction` |
| 更亮更果冻 | `Highlight` ≤1.2 |
| 冷/暖色调 | `Tint`（如 `0xEAF2FF` / `0xFFF4E6`）+ `Transparency ≤0.85` |
| 小控件（按钮、胶囊） | `CornerRadius = 高度/2`，`Refraction 6–12`、`Edge 8–12`、`Dispersion 0.1` |

经验边界：`Refraction > 60` 且 `Edge < 20` 会翻折出「重复纹理」；`Dispersion > 0.6` 在细字上出彩虹描边。

## 6. 三种搭配的配方

```csharp
static GlassMaterial Recipe(int choice)
{
    var m = GlassMaterial.Liquid();
    switch (choice)
    {
        case 1:  // 自然融合：常驻、克制
            m.Highlight = 0.62; m.Refraction = 26; m.Edge = 22; break;
        case 2:  // 低调微光：更实、弱反光；显现靠按住时把图层 Opacity 动画到 1
            m.Highlight = 0.45; m.Blur = 0.70; m.Refraction = 14; m.Edge = 14; break;
        default: // 晶莹通透：强高光、色散明显、更清楚
            m.Highlight = 0.95; m.Refraction = 34; m.Edge = 26; m.Dispersion = 0.40; m.Blur = 0.15; break;
    }
    m.Shadow = 0;      // 卡片用法
    m.Normalize();
    return m;
}
```

第 2 种要落地成「按住才出现」，必须在图层外层包一个容器并对它的 `Opacity` 做 120–160 ms 淡入淡出（`LiquidGlassLayer` 自身没有动画）；`IsActive` 单独控制抓屏开关，别拿它做淡入。

**色散只在清晰通道**：`Dispersion` 只参与 `BlurMix < 1` 的那部分，也就是 `Blur < 0.25`。`Blur ≥ 0.25` 时色散完全不生效——这也是第 1、2 种配方不给 `Dispersion` 的原因。

## 7. 失败与生命周期

```
IsActive=true 且 IsLoaded 且 IsVisible 且 !HasFailed → 启动 DispatcherTimer（Render 优先级，50ms）
  每 tick：抓屏 → 稀疏哈希 → 同帧则跳过 → mip → 合成 → 写 WriteableBitmap → InvalidateVisual
失败（尺寸 >4096 / PointToScreen 抛错 / Capture 返回 false）→ HasFailed=true、停表、只记一条 Warn
```

- 失败是**粘性**的：不调 `ResetFailure()` 或重新置 `IsActive=true` 就不会恢复。显示器切换、远程会话恢复、主题切换后建议调一次。
- 失败后图层什么都不画 → 宿主必须准备自己的不透明底色，否则就是「全透明窗口 + 空」。
- `IsActive=false` 会停表、不抓屏，可当「关闭玻璃」开关用；置 true 时顺带清失败标记。
- `Unloaded` 停表，`Loaded`/`IsVisibleChanged` 重启动。

## 8. 性能与刷新

- 单帧实测（16 核，含 mip 与写字节）：`200×72` 0.7ms、`420×96` 2.2ms、`840×192` 8.1ms、`1200×800` 31.5ms。
- 定时器静止 50ms（20fps）；`RequestRedraw()` 或尺寸变化后 700ms 内切 16ms（60fps）。**全部在 UI 线程算**，大图层会卡界面。
- 桌面没变化时用 512 字节稀疏哈希 + `spec ==` 值比较整帧跳过（mip 也省）。
- 位置变化不会主动重绘，靠 50ms 轮询跟随 → 拖窗口时最多滞后约 50ms；尺寸变化有 700ms 快速模式兜底。
- DPI 变化会重建位图；库只读 `DpiScaleX`，混 DPI 双屏下横纵缩放不同会有 1px 级误差，宿主建议声明 PerMonitorV2。

## 9. 坑

1. 抓屏排除失败还硬开 `IsActive` → 玻璃把自己折进去，越折越花。
2. Win10 2004 以下不支持 `WDA_EXCLUDEFROMCAPTURE`，函数直接返回 false。
3. `Shadow > 0` 在图层用法下只剩边沿黑圈。
4. 玻璃只对**屏幕**生效：想给窗口内的图片/视频加玻璃是错方向。
5. 硬件覆盖层、全屏独占 DX、DRM 受保护内容抓出来是黑块/冻结帧——`HasFailed` 不会置位，表现为「黑玻璃」。
6. 远程桌面、锁屏、会话切换期间可能抓屏失败；恢复后要 `ResetFailure()`。
7. `WDA_EXCLUDEFROMCAPTURE` 是全局的：用户截图、OBS、会议共享时这个窗口是黑洞，必要时提供关闭开关。
8. 同一窗口叠两层玻璃会互相把对方折进去。
9. 每边 >4096 px 直接失败，别把玻璃铺满 4K 窗口。
10. `LiquidGlassLayer` 内部持有的 `DesktopBackdropCapture` 不随 `Unloaded` 释放 → 频繁 new 图层会积累 GDI 句柄，**复用同一个实例**。
11. `Tint` 写 `0xAARRGGBB` 会被掩成低 24 位。
12. 别在玻璃窗口上再堆 `BlurEffect`/`DropShadowEffect`，分层窗口的软件合成会成倍变贵。

## 10. 自检

```powershell
# 在 assets/wpf/ 下运行（global.json 在这一层）
dotnet run --project samples\LiquidGlass.Demo -- --selftest   # 打印哈希，退出码 0/1
dotnet test tests\LiquidGlass.Tests\LiquidGlass.Tests.csproj  # 32 个用例
```

`GlassSelfTest.Verify()` 不依赖窗口与桌面会话，可进 CI；期望哈希 `09268A4DD95E087A65E4130C68B001BE6A427908A4B26D1144015B6F6B53B7FB`。
注意仓库 `global.json` 锁了 .NET 10 SDK（10.0.404）；只有 .NET 8 的机器要临时工程 `net8.0-windows` + `UseWPF` 才能编译验证。
