# NOTICE — 第三方来源

本项目的材质数学来自 **Atrium Desktop**，按其 MIT 许可证使用：

```
Atrium Desktop — https://github.com/wynter-yaxley/atrium-desktop
Copyright (c) Atrium Desktop contributors
License: MIT
```

具体参考了以下文件（原始实现见其仓库）：

| 来源文件 | 本项目的对应部分 |
| --- | --- |
| `native/core/render/shaders/glass.hlsl` | `src/LiquidGlass/GlassCompositor.cs` 的折射、色散、提亮、染色、高光、sheen、暗带 |
| `settings/Atrium.Settings/GlassPreview.cs` | 逐像素 CPU 实现与 `GlassSpec.For()` 参数映射 |
| `settings/Atrium.Settings/CornerProfile.cs`、`native/core/render/corner_profile.h` | `src/LiquidGlass/CornerProfile.cs` |
| `native/core/render/glass_renderer.cpp`（mip 与采样策略） | `src/LiquidGlass/GlassBackdrop.cs`、`GlassCompositor.cs` |
| `native/core/settings.h`（Material 默认值） | `src/LiquidGlass/GlassMaterial.cs` 的 Liquid 预设 |

与 Atrium 的差异（全部是"去掉用不到的分支"，数学未改）：

- 不实现多块玻璃熔化（smin）、Dock 上浮波峰、标签尾巴、按压涟漪；
- 抓屏从 DXGI Desktop Duplication 换成 GDI `BitBlt` 一块矩形；
- 呈现从 DirectComposition 交换链换成 WPF `WriteableBitmap`。

本项目与 Apple 无关；"Liquid Glass" 是 Apple 在 iOS 26 / macOS Tahoe 中引入的设计语言名称，
此处仅用于描述材质风格。未使用任何 Apple 私有 API。