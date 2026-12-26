---
name: liquid-glass
description: 把界面做成液态玻璃。WPF 窗口用本仓库的 C# 材质库（真实桌面折射、色散、边沿高光），Web 页面用随包的 MIT 组件（JS/CSS，可选 WebGL 折射）。含三种视觉搭配、按压/拖动/回弹手感、口语调参词表与验收清单。
whenToUse: 用户说「做成液态玻璃」「玻璃拟态」「OriginOS 那种按压反光」「给这个窗口加玻璃」，或要求在 WPF 窗口 / Web 页面里加玻璃按钮、底栏、滑块、开关、整窗玻璃时。
when_to_use: 用户说「做成液态玻璃」「玻璃拟态」「OriginOS 那种按压反光」「给这个窗口加玻璃」，或要求在 WPF 窗口 / Web 页面里加玻璃按钮、底栏、滑块、开关、整窗玻璃时。
metadata:
  version: 1.0.1
---

# 液态玻璃 · Liquid Glass

一套说法，两条实现路径：**WPF 桌面**用抓屏折射做出真的「透过玻璃看桌面」，**Web** 用可弯曲背景的组件。无论哪条，默认保留宿主原有的布局、图标、主题、品牌色和业务入口。

## 先定三件事

1. **平台**：WPF 桌面 / Web 页面 / 只讨论设计。
2. **能不能真做**，不满足就走「不透明外观」或「分层外观」，别硬上：
   - WPF：目标框架能否 `net10.0-windows10.0.19041.0`（可降到 `net8.0-windows`）？窗口能否 `AllowsTransparency`？系统是否 Win10 2004+？
   - Web：背景可不可读（同源图片 / canvas / 自定义绘制）？跨域或读不到时，镜片下的内容不会按完整路径弯曲，要如实说。
3. **范围**：整窗一块玻璃、几个控件，还是只调已有的玻璃。

缺关键目标、可能动业务或需要大改结构时，用普通人能答的话问一句；其余直接做，已有选择不重复问。

## 三种搭配

手感相同，只差**反光强度**与**显现时机**。第一次泛指「做成液态玻璃」时先给这三句让用户挑，并推荐第 1 种；用户说「选 1，播放键用 3」就按组合落地。

| # | 名称 | 观感 | WPF（`GlassMaterial`） | Web（options） |
| --- | --- | --- | --- | --- |
| 1 | 自然融合（默认） | 主要操作常驻柔和玻璃，亮边克制，略带环境色 | Liquid + `Highlight .62`、`Refraction 26`、`Blur .50` | `reflection:'soft'`、`appearance:'persistent'` |
| 2 | 低调微光 | 静止接近原样，按住才浮起一圈细光 | 按住时 `Opacity` 0→1；`Highlight .45`、`Blur .70` | `reflection:'subtle'`、`appearance:'interaction'` |
| 3 | 晶莹通透 | 常驻玻璃有强方向高光，边沿色散明显 | Liquid + `Highlight .95`、`Refraction 34`、`Dispersion .40`、`Blur .15` | `reflection:'crystal'`、`appearance:'persistent'` |

WPF 的色散只在 `Blur < 0.25` 时可见（模糊通道不做通道分离），所以只有第 3 种带色散。

**反光、显现时机、材质（厚/磨砂/透明）、手感（弹/跟手）四个维度彼此独立**：改一个不许把其他三个重置回默认。

## 只读要用的部分

| 要做的事 | 读 |
| --- | --- |
| WPF 接入：骨架、API、参数、性能、坑 | `references/wpf.md` |
| Web 接入：加载顺序、API、backdrop、回退 | `references/web.md` |
| 材质分层与「该长什么样」 | `references/design.md` |
| 按压/拖动/折返/回弹、WPF 弹簧配方、无障碍 | `references/interaction.md` |
| 用户口语 → 参数 | `references/parameters.md` |
| 验收清单与常见失败 | `references/validation.md` |

## 固定骨架

### WPF（本仓库库，命名空间 `LiquidGlass`）

```xml
<Window WindowStyle="None" AllowsTransparency="True" Background="Transparent">
  <Grid>
    <lg:LiquidGlassLayer x:Name="Glass" CornerRadius="36"/>
    <Border Background="Transparent"><!-- 内容叠在上面 --></Border>
  </Grid>
</Window>
```

```csharp
Loaded += (_, _) =>
{
    var hwnd = new WindowInteropHelper(this).Handle;
    Glass.Material = GlassMaterial.Liquid();   // 或 Frosted()，再按上表微调
    Glass.Material.Shadow = 0;                 // 卡片用法必须，否则只剩边沿黑圈
    Glass.IsActive = DesktopBackdropCapture.ExcludeFromCapture(hwnd, true);
};

Closed += (_, _) =>
{
    Glass.IsActive = false;
    DesktopBackdropCapture.ExcludeFromCapture(new WindowInteropHelper(this).Handle, false);
};
```

四条不能省的：`AllowsTransparency`、`ExcludeFromCapture` 成功后才 `IsActive`、`Shadow = 0`、`HasFailed` 时宿主必须有自己不透底的背景。

### Web（随包 MIT 组件 3.0.1，`assets/web/`）

```html
<link rel="stylesheet" href="glass/glass.css">
<script src="glass/core.js"></script>
<script src="glass/optics.js"></script>
<script src="glass/surface.js"></script>   <!-- 面板 / 卡片 / 搜索栏外壳 -->
<script src="glass/button.js"></script>
<script>
  LiquidGlass.button('#play', { play: true, material: 0, reflection: 'soft' });
  LiquidGlass.surface('#card', { material: 0.82, radius: 20 });
</script>
```

- 保留真实的 `button` / `a` / `input[type=range]` / `input[type=checkbox]` 和业务监听；玻璃只加一层装饰（`aria-hidden`、`pointer-events:none`）。
- 要完整折射就传 `backdrop`（同源 canvas / img，或 `(ctx, bounds)` 回调）；没有就走 CSS 分层外观，并说明「有方向性反光与弹性，但镜片下的内容不会真正弯曲」。
- 3.x：`material`（0 水晶 ↔ 1 磨砂）、`clarity`、`smoothing`、`shine`、`damping` 是新维度；`surface` 还能展开/收起、嵌套用 `nesting`。动态背景用 `liveBackdrop`，多个组件共用取样用 `sharedBackdrop`。
- 需要读可移植配置（`assets/presets/music.json` 等 `schema:3` JSON）就再加载 `recipe.js`，走 `GlassRecipe.parse → verifyTargets → resolve`。
- 改参数用 `update()`，不要重新挂载；卸载前 `destroy()`。

## 手感（两端同源）

按压是欠阻尼弹簧，位移用**控件宽度的比例**，不是像素：

| 过程 | ω / ζ |
| --- | --- |
| 按压鼓起 | 28 / .78 |
| 拖动跟随 | 37×follow / .78 |
| 轻点回弹（鼓起过 71% 之后） | 20/release / .59 |
| 连续栏吸附 | 17.8/release / .85 |

- 回弹途中再按：从当前位置和速度接着走，不重置。
- 一次有效轻点只提交一次；拖出、失焦、禁用、多指一律回到真实状态。
- 减少动态效果时去掉位移与追光，保留选中态、颜色和即时反馈。

## 调参词表（节选）

| 用户说 | 动作 |
| --- | --- |
| 反光太白 | 反光降一档：crystal → soft → subtle；已是 subtle 就只收窄亮边 |
| 平时别亮，按住再出来 | 显现时机切 `interaction`；检查静止时选中态/开关位置仍看得见 |
| 再透一点 | Web `opacity` −0.1~0.2；WPF `Transparency` +0.03（配合 `Blur` 降） |
| 玻璃更厚 | WPF 同时抬 `Refraction` 与 `Edge`（比值 1~1.8）；Web `thickness` 1→1.15 |
| 更糊 | WPF `Blur ≥ 0.25` 即全模糊；Web `frost` +0.2 |
| 更 Q 弹 | 只加弹性：Web `elasticity` +0.15；WPF 见 interaction 的弹簧配方 |
| 回弹慢一点 | `release` → 1.12（只拖慢轨迹，不延后提交） |
| 白天柔和、夜里微光 | 只加该主题下的反光例外，不动全局 |

完整词表与四层合并规则见 `references/parameters.md`。

## 验收

- 四种背景各按一次：纯黑、深灰、浅色、复杂照片；图标与文字始终可读。
- 动过渲染或参数映射 → WPF 跑 `GlassSelfTest.Verify()`，哈希必须是 `09268A4D…53B7FB`。
- 一次手势一次提交、拖出取消、回弹可接手、键盘与读屏可用。
- 不把演示面板、示例照片、体验馆、机器路径带进交付物。

## 资源与许可

- WPF 库源码：本 Skill 随包的 `assets/wpf/src/LiquidGlass/`（MIT）。
- Web 组件：本 Skill `assets/web/`（MIT，**保留文件头声明**）；预设 `assets/presets/`。
- 详见同目录 `NOTICE.md` 与 `LICENSE-MIT`。
