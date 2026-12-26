# 更新记录

## 1.1.0 — 2026-12-26

同步上游 Liquid Glass **3.0.1** 的 MIT 部分（`assets/web/`、`assets/presets/`）。

- Web 组件升到 3.0.1：`core.js`、`optics.js`、`button.js`、`tabs.js`、`track.js`、`glass.css` 全部更新
- 新增 `surface.js`：通用玻璃容器 GlassSurface（圆角 / clip / 嵌套 / 展开收起 / 跟随反光）
- 新增 `recipe.js`：`schema:3` 可移植配置（`GlassRecipe.parse / verifyTargets / resolve`）
- 新增预设 `music.json`、`reading.json`、`messages.json`；`defaults.json`、`project.example.json` 更新
- 新参数：`material`、`clarity`、`smoothing`、`shine`、`damping`、`ambient`、`glint`、`nesting`、`contentMotion`，
  连续栏 `tabMode` / `tabIconScale` / `tabTextScale` / `tabMask` / `tabAccent`
- 取样：`glass.sharedBackdrop()`、`glass.liveBackdrop()`；诊断 `glass.inspect()`、`handle.quality` / `handle.renderer`
- 文档：`references/web.md` 重写；`parameters.md`、`design.md`、`SKILL.md`、`README.md`、`NOTICE.md` 同步
- 官网：组件换 3.0.1，Playground 新增 GlassSurface 卡片与「材质」滑杆
- 未引入：上游 GPL-3.0-only 的 `SKILL.md` / `references/`、Android 源码、工作台与照片

## 1.0.0 — 2026-12-19

首个正式版本：Skill 结构、WPF 库与 Web 组件（2.0.0）、三套搭配、验收清单；官网与 Playground。