# 来源与许可

本仓库是一个 Skill，随包两种实现：WPF 桌面材质库与 Web 玻璃组件。文字说明为本仓库撰写；代码与素材来自下列项目。

## 1.  Liquid Glass 3.0.1（MIT）

- 引入范围：`assets/web/`（`core.js`、`optics.js`、`glass.css`、`button.js`、`tabs.js`、`track.js`、`slider.js`、`switch.js`，3.0.0 起新增 `surface.js`、`recipe.js`）与 `assets/presets/`（`defaults.json`、`project.example.json`、`music.json`、`reading.json`、`messages.json`）。
- 上游 README 把 2.0 与 3.0 原创的 `assets/web/`、`assets/presets/` 声明为 MIT；本仓库只取这一范围。官网 `site/glass/` 是同一份代码的副本。
- **未引入**：上游的 `SKILL.md`、`references/`（GPL-3.0-only），以及与本仓库无关的 Android 源码、体验馆与对照图。本仓库的说明文字是重新写的，不是上游文档的翻译或改写副本。
- 上游体验馆与对照图中的照片遵循 Unsplash 许可，未随本仓库分发。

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
