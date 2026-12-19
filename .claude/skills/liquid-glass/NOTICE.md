# 来源与许可

本 Skill 把两条液态玻璃的实现路线合成一套可执行说明：**WPF 桌面**走真实抓屏折射，**Web** 走可弯曲背景的组件。
文字说明为本仓库重新撰写；随包分发的代码来自下列项目。

## 1.  Liquid Glass 2.0（MIT）

- 迁入范围：`assets/web/core.js`、`optics.js`、`glass.css`、`button.js`、`tabs.js`、`track.js`、`slider.js`、`switch.js`，以及 `assets/presets/defaults.json`、`project.example.json`。
- **未迁入**：上游的 `SKILL.md`、`references/`、`assets/LiquidGlass.html`、`assets/android/`、`scripts/`、体验馆与对照图。前两者按上游声明为 GPL-3.0-only；Android 源码虽为 MIT，但与 WPF 无关，保持精简。本 Skill 的说明文字是重新写的，不是上游文档的翻译或改写副本。
- 上游体验馆与对照图中的照片遵循 Unsplash 许可，未随本 Skill 分发。

## 2. LiquidGlass（WPF 材质库，MIT）

- 仓库：<https://github.com/JudeKwong/LiquidGlass>
- 本 Skill **不复制**该库源码：`references/wpf.md` 指向仓库内的 `src/LiquidGlass/`，跨项目使用时按其中说明取用。
- 该库的材质数学移植自 Atrium Desktop（MIT，<https://github.com/wynter-yaxley/atrium-desktop>），详见仓库根目录 `NOTICE.md`。

## 3. 合并时改动了什么

- 统一了「三种搭配」「反光 / 显现时机 / 材质 / 手感四维独立」「记录与迁移」等说法，并给出两端的等价参数。
- 给 WPF 补了一套按压/回弹实现配方（上游只覆盖 Web 与 Android，WPF 侧的弹簧与状态机是本仓库新写的）。
- 上游的 GPL 文档未参与本 Skill 的正文。