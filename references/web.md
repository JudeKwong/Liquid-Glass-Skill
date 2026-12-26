# Web 接入 · Liquid Glass 玻璃组件 3.0.1（MIT）

`assets/web/` 里的十个文件是随包的实现（上游 Liquid Glass **3.0.1**），直接拷进项目、保留文件头的 MIT 声明即可用。纯 JS/CSS，无构建步骤；`optics.js` 在有 WebGL 时做真实折射，没有就退到 CSS 分层外观。

| 文件 | 作用 |
| --- | --- |
| `glass.css` | 必需。`.qg-*` 类、分层回退外观、容器与导航镜片样式、焦点与强制色模式 |
| `core.js` | 必需。`window.LiquidGlass`：注册、配置、弹簧、手势、帧调度、取样源 |
| `optics.js` | 可选。WebGL 折射；**3.x 新增** `sharedBackdrop` / `liveBackdrop` |
| `surface.js` | **3.x 新增**。通用玻璃容器 `surface`（面板、卡片、工具栏、输入栏外壳） |
| `recipe.js` | **3.x 新增**。可选，动态读可移植 JSON 配置 `GlassRecipe` |
| `button.js` / `tabs.js` / `track.js` | 组件。`track.js` 是滑块与开关的公共实现 |
| `slider.js` / `switch.js` | 两行胶水，把 `track.js` 注册成 `slider` / `switch` |

## 加载与挂载

```html
<link rel="stylesheet" href="glass/glass.css">
<script src="glass/core.js"></script>
<script src="glass/optics.js"></script>   <!-- 需要完整折射时 -->
<script src="glass/surface.js"></script>  <!-- 需要玻璃容器时 -->
<script src="glass/button.js"></script>
<script src="glass/tabs.js"></script>
<script src="glass/track.js"></script>
<script src="glass/slider.js"></script>
<script src="glass/switch.js"></script>

<script>
  // 必须 DOM 就绪之后
  const glass = window.LiquidGlass;
  glass.button('#play', { play: true, material: 0, reflection: 'soft' });
  glass.surface('#card', { material: 0.82, backdrop: document.querySelector('#photo') });
</script>
```

同一页只装一套版本（`core.js` 自带 `version==='3.0.1'` 幂等保护；2.0.0 的运行库与 3.x 不能混挂）。

## 各组件要求

| 组件 | 目标元素 | 额外要求 |
| --- | --- | --- |
| `button` | 真实 `button`/`a` | 图标用**直接子级** `svg`/`img`/`[data-qg-glyph]`，才会跟着按压平移缩放；`play:true` 才用播放键的脉冲手感；原长按菜单接管时调 `handle.consume()` |
| `tabs` | 容器 | 项为 `[data-qg-tab]` 或 `[role=tab]`（也可用 `items` 传选择器）；加号标 `data-qg-action` 不参与导航；图文可分别标 `data-qg-icon` / `data-qg-text`（3.x 导航镜片）；`onSelect(index, node)` 优先于 `.click()` |
| `slider` | `input[type=range]` | 必须**已经挂在表单/父节点里**再挂载；`defer:true` + `onPreview/onCancel` 用于媒体进度 |
| `switch` | `input[type=checkbox]` | 同上；拖到一半松手按最终位置确认 |
| `surface` | 能容纳子元素的布局节点 | 不能是 `input/textarea/img/canvas/video/svg/table` 等；玻璃层追加在**末尾**（注意 `:last-child` 选择器）；默认静态不提交操作，只有跟随反光 |

```html
<button id="play" class="qg-btn"><svg …/></button>
<nav id="tabbar" role="tablist">
  <button role="tab" aria-selected="true"><span data-qg-icon>…</span><span data-qg-text>首页</span></button>
  <button role="tab"><span data-qg-icon>…</span><span data-qg-text>发现</span></button>
</nav>
<div id="card">…真实内容…</div>
<input id="vol" type="range" min="0" max="100" />
<input id="loop" type="checkbox" />
```

```js
glass.tabs('#tabbar', { onSelect: (i, el) => render(i), keyboard: true });
glass.slider('#vol', { onPreview: v => label(v) });
glass.switch('#loop');
glass.surface('#card', { material: 0.82, radius: 20 });
```

## 3.x 新能力

**玻璃容器 `surface`** —— 给已有面板、卡片、搜索栏外壳加一层玻璃，前景仍是宿主的真实内容，尺寸随布局变。

- 圆角默认从 CSS 读，也可 `radius: 20`（CSS 像素）或 `radius: [28, 28, 8, 8]`（左上、右上、右下、左下），过大的角会按比例缩；
- 特殊外形 `clip: 'polygon(...)'` 只裁玻璃层，不改命中区；
- `interactive: true` 只加外壳按压反馈，点击仍靠原事件；`glint` 默认开（跟随光标的反光），`glint:false` 关；
- 嵌套用 `nesting`：`blend`（默认，静止随外层、按住过渡到自身材质）、`through`（静止也清澈，常配 `material:0`）、`inherit`（始终随外层材质）。子控件默认取最近容器明确给出的 `backdrop`，再回落全局；`backdrop: null` 单独停用本地取样；
- **展开/收起**：`panel.expand(open)`、`panel.expansion` 读位置、`panel.seekExpansion(p)` 接管、`panel.releaseExpansion(speed)` 松手继续，`onExpansion(p, alpha)` 回调驱动宿主尺寸/透明度；真实尺寸、焦点、读屏与点击仍归宿主。

**共享取样** —— `const layer = glass.sharedBackdrop(host, (ctx, w, h) => …)` 把一个局部画面复用给多个组件；内容变了 `layer.invalidate()`，不用了 `layer.dispose()`。动态画面（canvas / video）用 `glass.liveBackdrop(source, { maxAge: 200 })`。

**可移植配置 `recipe.js`**（`schema: 3`）—— 工作台导出的 JSON 只带视觉属性，不含选择器/回调/图片：

```js
const draft = GlassRecipe.parse(text);
GlassRecipe.verifyTargets(draft, { music: { card: 'surface', play: 'button' } });
const style = GlassRecipe.resolve(draft, 'music', 'button', 'play', 'dark'); // 取显式属性
const handle = glass.button('#play', { ...style, play: true, backdrop: photo });
```

合并顺序 `defaults → 场景 defaults → 组（groups.<type>）→ 单件（items.<id>.style）`，每层先常规值再当前主题的 `dark`/`light`。删覆盖用 `undefined`，别写空值。随包三份场景预设：`assets/presets/music.json`、`messages.json`、`reading.json`；`project.example.json` 是项目记录模板，`defaults.json` 是内置默认与范围。

**导航镜片（tabs）** —— 3.x 的连续栏按住会放大图标/文字并遮住镜片下的原副本。`tabMode: 'smooth' | 'lens' | 'original'`，图标/文字倍率 `tabIconScale` 1–1.2、`tabTextScale` 1–1.15，`tabMask`、`tabAccent` 开关。想完全保留旧栏就 `tabMode:'original'`。

## 公开 API

| 调用 | 说明 |
| --- | --- |
| `glass.configure(opts)` | 页面级默认值，浅合并，改完自动重绘 |
| `glass.button(el, opts)` / `.tabs` / `.slider` / `.switch` / `.surface` | 挂载，返回句柄；同节点同类型再挂 = `update(opts)`，不重建 |
| `glass.sharedBackdrop(host, paint)` / `glass.liveBackdrop(source, {maxAge})` | 复用局部画面 / 动态画面取样 |
| `glass.refresh()` / `glass.destroy()` / `glass.get(el)` | 重采样 / 清整页 / 查句柄 |
| `glass.version` / `glass.inspect()` | `'3.0.1'` / 诊断清单（每个实例的 `renderer`、`quality`、警告） |
| `GlassRecipe.parse(text)` / `.verifyTargets(draft, targets)` / `.resolve(draft, scene, type, id, dark)` | 3.x 的配置 JSON |
| `handle.update(change)` | 单实例浅合并；`{ reflection: undefined }` = 恢复继承 |
| `handle.destroy()` | 撤销本实例的层、监听、Observer、样式变量 |
| `handle.sync()` | 代码改了滑块/开关的值之后同步显示 |
| `handle.refresh()` | 背景图、字体、布局变化后重采样 |
| `handle.quality` / `handle.renderer` | 3.x 实际生效的画质与渲染路径（`'webgl'` / `'layered'`） |
| `handle.expand(open)` / `.expansion` / `.seekExpansion(p)` / `.releaseExpansion(speed)` | 仅 `surface` 的展开控制 |

## 常用 options

| 键 | 取值 | 说明 |
| --- | --- | --- |
| `reflection` | `soft` / `subtle` / `crystal` | 反光强度 0.56 / 0.29 / 1.0 |
| `appearance` | `persistent` / `interaction` | 常驻 / 按住才显现 |
| `material` | 0–1 | **3.x**：水晶 0 ↔ 磨砂 1；容器默认 0.82；不传则沿用旧光学配方 |
| `clarity` / `smoothing` | 0–1 | **3.x**：背景原色保留 / 圆角曲线过渡（默认 0，即旧观感） |
| `shine` | 0–2 | **3.x**：反光强度倍率（默认 1） |
| `damping` | 0.65–1.5 | **3.x**：弹簧阻尼倍率（默认 1） |
| `ambient` / `glint` | bool | **3.x**：固定环境补偿 / 跟随光标反光（默认开） |
| `nesting` | `blend` / `through` / `inherit` | **3.x**：嵌套材质关系 |
| `contentMotion` | `auto` / `follow` / `subtle` / `fixed` | **3.x**：图标文字是否跟着形变 |
| `quality` | `auto` / `high` / `standard` / `light` | 见下表 |
| `theme` | `auto` / `dark` / `light` | 也可写 `dark:{}` / `light:{}` 例外 |
| `thickness` `refraction` `frost` `opacity` `elasticity` `follow` `stretch` `release` | 0–2（`follow`/`release` 0.35–2） | 默认 1，各管一维 |
| `reduceMotion` / `highlight` / `darkInk` / `backgroundColor` | bool / 颜色 | `darkInk` 在前景色自动判定不对时手动指定 |
| `backdrop` | 元素 / 函数 / `null` | 见下节 |
| `play` / `keyboard` / `reselect` / `onSelect` / `getSelected` / `items` | 组件专用 | `play` 只给播放键；`keyboard` 宿主没有方向键逻辑时才开 |
| `tabMode` / `tabIconScale` / `tabTextScale` / `tabMask` / `tabAccent` | 仅 tabs | 见上「导航镜片」 |
| `radius` / `clip` / `interactive` / `onExpansion` | 仅 surface | 见上「玻璃容器」 |

## backdrop：决定「有没有完整折射」

```js
// 1) 元素：按 getBoundingClientRect 整块拉伸绘制；图片未加载完当帧放弃
glass.button('#play', { backdrop: document.querySelector('#photo') });

// 2) 函数：自己往 2D 上下文里画，坐标是视口 CSS 像素（上下文已平移到局部区域）
glass.button('#play', {
  backdrop: (ctx, bounds) => { ctx.drawImage(photo, 0, 0, bounds.width, bounds.height); }
});

// 3) 局部复用 / 动态来源
const layer = glass.sharedBackdrop(host, (ctx, w, h) => drawLocalScene(ctx, w, h));
const live = glass.liveBackdrop(video, { maxAge: 200 });
```

- 只能**读**不能写：采样区域要排除玻璃自身，否则递归拖影。
- 跨域图片会污染 canvas，代码会重置补丁画布并走 CSS 分层；不要用代理绕过跨域限制。
- 内部固定 32px 外扩、单边 ≤4096px。
- 图片加载/内容重绘/字体或布局变化后 `refresh()`；滚动与 resize 会自动处理；连续画布用 `liveBackdrop`。

## 画质档位

| `quality` | 输出像素比上限 | 采样倍率 | 结果 |
| --- | --- | --- | --- |
| `auto`（默认） | 2 | min(dpr, 1.4) | 有 WebGL 且给了 backdrop 就走折射 |
| `high` | 3 | min(dpr, 1.4) | 最清晰，最贵 |
| `standard` | 1.25 | 1 | 降采样背景 |
| `light` | — | — | 不碰 optics，纯 CSS 分层 |

全部实例共用一个 WebGL 上下文；只有运行中的实例排帧，空闲不耗电。3.0.1 修了「降低画质或背景卡住时导航文字看不清」的问题——镜片不会盖住导航的文字副本。

## 回退

| 情况 | 表现 |
| --- | --- |
| 无 WebGL / 上下文丢失 / 着色器编译失败 | 自动用 `.qg-lens:not(.qg-rendered)` 的分层 CSS，交互与读屏不受影响 |
| 没有 backdrop / 跨域 / 帧不可读 | 分层近似：有方向性反光和弹性，镜片下的内容不真正弯曲 |
| `forced-colors` | 隐藏 canvas，保留描边 |

回退不是失败，但要**告诉用户差了哪一步**。`glass.inspect()` 能看出每个实例实际走的路径。

## React / Vue / WebView

```js
// React
useLayoutEffect(() => { const h = glass.button(ref.current, opts); return () => h.destroy(); }, []);
// Vue
onMounted(() => { handle = glass.switch(el.value); });
onBeforeUnmount(() => { handle?.destroy(); });
```

- 卸载前先 `destroy()`，再交给框架移除节点，避免「先移除外壳再重挂」。
- 受控输入保留原 `onChange` / `v-model`；宿主改了值或被拒绝后调 `sync()`。
- 不要每次 render 重新挂载——弹簧速度与按住状态会丢。

## 常见问题

1. DOM 没就绪就挂载 → 报 target not found。
2. 换图/换字体/布局变化后没 `refresh()` → 折射错位。
3. 把玻璃画进背景 → 递归、拖影。
4. 父容器 `overflow:hidden` → 浮起被裁。
5. `> *` 这类直接子代选择器被 `track.js` 的外壳破坏；`surface` 的玻璃层追加在末尾，`:last-child` 选择器要复查。
6. `onSelect` 和原 click 各提交一次 → 切换两次。
7. `destroy()` 前没撤业务监听 → 重复挂载、泄漏。
8. 视频只在实际帧变化时 `handle.refresh()`，别每帧刷；改用 `liveBackdrop`。
9. 同页混挂 2.0.0 与 3.x 运行库 → 只保留一套。
10. 给 `surface` 传了 `input`/`img` 等叶子元素 → 会抛 `Use a layout container around this element`，换成外层容器。