# 来源与许可

本仓库是一个 Skill，随包两种实现：WPF 桌面材质库与 Web 玻璃组件。文字说明为本仓库撰写；代码与素材来自下列项目。

## 1. Web 组件与预设（MIT）

- 位置：`assets/web/`（`core.js`、`optics.js`、`glass.css`、`button.js`、`tabs.js`、`track.js`、`slider.js`、`switch.js`、`surface.js`、`recipe.js`）、`assets/presets/`，以及官网 `site/glass/` 的同一份代码副本。
- 许可：MIT。版权与完整许可文本见同目录 [LICENSE-MIT](LICENSE-MIT)，各源文件头部也保留了原始声明；这些声明需随代码一起保留。
- 本仓库的说明文字为原创。

## 2. LiquidGlass（WPF 材质库，MIT）

- 位置：`assets/wpf/`（类库、示例、测试与可复现规范）。
- 仓库：<https://github.com/JudeKwong/Liquid-Glass-Skill>
- 材质数学移植自 **Atrium Desktop**，按其 MIT 许可使用：

```
Atrium Desktop — https://github.com/wynter-yaxley/atrium-desktop
Copyright (c) Atrium Desktop contributors
License: MIT
```

具体参考了以下文件（原始实现见其仓库）：

| 来源文件 | 本仓库的对应部分 |
| --- | --- |
| `native/core/render/shaders/glass.hlsl` | `assets/wpf/src/LiquidGlass/GlassCompositor.cs` 的折射、色散、提亮、染色、高光、sheen、暗带 |
| `settings/Atrium.Settings/GlassPreview.cs` | 逐像素 CPU 实现与 `GlassSpec.For()` 参数映射 |
| `settings/Atrium.Settings/CornerProfile.cs`、`native/core/render/corner_profile.h` | `assets/wpf/src/LiquidGlass/CornerProfile.cs` |
| `native/core/render/glass_renderer.cpp`（mip 与采样策略） | `assets/wpf/src/LiquidGlass/GlassBackdrop.cs`、`GlassCompositor.cs` |
| `native/core/settings.h`（Material 默认值） | `assets/wpf/src/LiquidGlass/GlassMaterial.cs` 的 Liquid 预设 |

与 Atrium 的差异（全部是「去掉用不到的分支」，数学未改）：

- 不实现多块玻璃熔化（smin）、Dock 上浮波峰、标签尾巴、按压涟漪；
- 抓屏从 DXGI Desktop Duplication 换成 GDI `BitBlt` 一块矩形；
- 呈现从 DirectComposition 交换链换成 WPF `WriteableBitmap`。

## 3. 与 Apple 无关

「Liquid Glass」是 Apple 在 iOS 26 / macOS Tahoe 中引入的设计语言名称，此处仅用于描述材质风格。本仓库未使用任何 Apple 私有 API。
