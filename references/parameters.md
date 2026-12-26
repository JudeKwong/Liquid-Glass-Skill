# 参数与口语微调

两端参数名不同、语义一一对应。改之前先问清「哪个页面、哪一组、哪一个实例」，只动用户指的那一维。

## 语义对照

| 语义 | Web（`glass.*` options） | WPF（`GlassMaterial`） |
| --- | --- | --- |
| 反光强度 | `reflection: soft/subtle/crystal` | `Highlight`（0–1.5） |
| 材质：水晶 ↔ 磨砂 | `material` 0–1（3.x；容器默认 0.82） | 用 `Liquid()` / `Frosted()` 两套预设表示 |
| 背景原色保留 | `clarity` 0–1（3.x） | 无独立项，靠 `Transparency` / `Blur` 近似 |
| 圆角曲线过渡 | `smoothing` 0–1（3.x） | `CornerProfile` 的连续圆角（始终开启） |
| 反光倍率 | `shine` 0–2（3.x） | 无独立项 |
| 弹簧阻尼 | `damping` 0.65–1.5（3.x） | 自实现弹簧的 `ζ` |
| 容器玻璃 | `glass.surface(el, …)`（3.x） | `LiquidGlassLayer` 整窗材质 |
| 导航镜片放大 | `tabMode` / `tabIconScale` / `tabTextScale`（3.x） | 无对应项 |
| 常驻 / 按住才显现 | `appearance: persistent/interaction` | 图层外层 `Opacity` 动画 |
| 玻璃厚度 | `thickness`（0–2） | `Edge` + `Refraction` 同抬 |
| 镜片弯曲幅度 | `refraction`（0–2） | `Refraction`（0–80 DIP） |
| 磨砂 | `frost`（0–2） | `Blur`（0–1） |
| 表面覆盖 / 通透度 | `opacity`（0–2） | `Transparency`（0–1，反向） |
| 弹性 | `elasticity` | 自实现的弹簧振幅系数 |
| 跟手 | `follow` | 自实现的弹簧 `ω` 倍率 |
| 形变幅度 | `stretch` | 自实现的 `sx/sy` 系数 |
| 回弹快慢 | `release` | 自实现的 `ω` 除率 |
| 画质 | `quality: auto/high/standard/light` | 无（CPU 固定，靠面积与刷新率省） |
| 染色 | `theme` / `backgroundColor` | `Tint` + `Transparency` |
| 色散 | `reflection: crystal` 最强 | `Dispersion`（0–1） |
| 投影 | CSS 阴影 | `Shadow`（卡片用法置 0） |

## 词表

| 用户说 | Web | WPF |
| --- | --- | --- |
| 反光太白，弱一档 | `reflection` 降一档：crystal → soft → subtle；已是 subtle 就只收窄亮边 | `Highlight` −0.15；别循环回强档 |
| 反光太白（3.x） | 先试 `shine` ↓（0.8）；再降 `reflection` | 同左 |
| 平时别亮，按住再出来 | `appearance:'interaction'` | 外层 `Opacity` 静止 0、按住 1；检查静止时选中态可辨 |
| 再透明一点 | `opacity` −0.1~0.2 | `Transparency` +0.03，必要时 `Blur` −0.1 |
| 磨砂重了 | 该实例 `material ↓`（往 0 走）或 `frost ≈ 0.75` | `Blur` 0.25 以下才有「刚起雾」的观感 |
| 原色被压暗、像瓶底 | 水晶上试 `clarity:1` | — |
| 圆角接得不自然 | 保持半径，试 `smoothing:1`（正圆/胶囊不吃） | 已内置连续圆角 |
| 玻璃更厚，背景别太扭 | `thickness → 1.15`，`refraction` 保持或 0.9 | `Edge` +4，`Refraction` 持平 |
| 边沿再明显一点 | `thickness` +0.1 | `Refraction` +4 且 `Edge` +4（比值 1–1.8） |
| 色散再花一点 | `reflection: crystal` | 先把 `Blur` 降到 0.25 以下，再 `Dispersion` +0.1 或抬 `Refraction` |
| 轻点更 Q 弹 | `elasticity` +0.15 | 弹簧 `sx/sy` 系数 ×1.15，注意别超过 1.12 的整体形变 |
| 更跟手，别拉太长 | `follow → 1.1` 或 `stretch → 0.8` | 拖动弹簧 `ω` ×1.1，位移上限不变 |
| 回弹慢一点 | `release → 1.12` | 回弹段 `ω` ÷1.12 |
| 弹得太多 | `damping → 1.1`（0.65–1.5，越小越晃） | 提高对应段的 `ζ`（0.78 → 0.85） |
| 图标文字跟着抖 | `contentMotion:'fixed'`（或 `subtle`） | 不适用 |
| 导航文字被镜片盖住 | 3.0.1 已修；仍想保留原样用 `tabMode:'original'` | — |
| 白天柔和、夜里微光 | `dark:{ reflection:'subtle' }` 例外 | 主题切换时换一套 `Highlight` |
| 图标别跟着变胖 | — | 图标反向缩放 `mark = 1 + .058a` 必须加 |
| 恢复默认 | 删掉这一层的覆盖，继承上层 | 重新赋 `GlassMaterial.Liquid()` |

一律**从小幅变化起步**（默认 1；普通项 0–2；`follow`/`release` 0.35–2）。用户只说「反光」时不要顺手改速度或重新挂载。

## 四层合并

```
内置默认 → 项目默认 → 组件类型 → 单个实例
```

每层先合并常规值，再合并该层当前主题的例外（`dark:{}` / `light:{}`）；例外按属性保留。回到上层 = 删掉覆盖，**不要把当时的默认值写死**。

Web 有现成 API：`glass.configure(项目默认)`、`glass.button(el, {组件覆盖})`、`handle.update({实例覆盖})`。
WPF 没有配置系统：宿主自己做一份 settings（`GlassMode` 的四态就是最小版本），按同一层级合并后构造 `GlassMaterial`。

## 数值范围

- Web 普通项 0–2，`follow`/`release` 0.35–2，`damping` 0.65–1.5，`clarity`/`smoothing`/`material` 0–1，非有限值回落 1。
- WPF：`Transparency` 0–1、`Blur` 0–1、`Refraction` 0–80、`Edge` 1–80、`Dispersion` 0–1、`Highlight` 0–1.5、`Shadow` 0–1；`Normalize()` 会夹。
- 越界不是「更强」，是失真：`Refraction > 60` 且 `Edge < 20` 会翻折出重复纹理。

## 记录与迁移

在项目里留一份可查的配置，别只活在对话里：

```json
{
  "schema": 1,
  "runtime": "3.0.1",
  "platform": "web | wpf",
  "mode": "adaptive",
  "settings": { "reflection": "soft", "dark": { "reflection": "subtle" } },
  "bindings": [
    { "id": "player.play", "component": "button",
      "options": { "reflection": "crystal" }, "originalStyle": "…", "hostAction": "togglePlay" }
  ]
}
```

`assets/presets/project.example.json` 是可用的起点（MIT，随包）。

**升级**：装新版本 Skill ≠ 改已有项目；只有用户明确要求才迁移。先备份或用版本控制，再逐个实例迁移：停旧事件与旧动画 → 接新实现 → 验证 → 删确实闲置的旧片段。

**移除**：删该层的覆盖只回落到上层；「去掉这个按钮的玻璃」只恢复这一个 → Web 先 `destroy()` 再撤接线，保留业务监听；WPF 把 `IsActive=false` 并还原 `ExcludeFromCapture`。共享源码在最后一个引用消失后才删。
