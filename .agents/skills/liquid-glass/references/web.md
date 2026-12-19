# Web 接入 · Liquid Glass 玻璃组件（MIT）

`assets/web/` 里的八个文件是随包的实现，直接拷进项目、保留文件头的 MIT 声明即可用。纯 JS/CSS，无构建步骤；`optics.js` 有 WebGL 时做真实折射，没有就退到 CSS 分层外观。

| 文件 | 作用 |
| --- | --- |
| `glass.css` | 必需。`.qg-*` 类、分层回退外观、焦点与强制色模式 |
| `core.js` | 必需。`window.LiquidGlass`：注册、配置、弹簧、手势、帧调度 |
| `optics.js` | 可选。WebGL 折射；不引就是分层外观 |
| `button.js` / `tabs.js` / `track.js` | 组件。`track.js` 是滑块与开关的公共实现 |
| `slider.js` / `switch.js` | 两行胶水，把 `track.js` 注册成 `slider` / `switch` |

## 加载与挂载

```html
<link rel="stylesheet" href="glass/glass.css">
<script src="glass/core.js"></script>
<script src="glass/optics.js"></script>   <!-- 需要完整折射时 -->
<script src="glass/button.js"></script>

<script>
  // 必须 DOM 就绪之后
  const glass = window.LiquidGlass;
  glass.button('#play', { reflection: 'soft', appearance: 'persistent' });
</script>
```

同一页只装一套版本（`core.js` 自带 `version==='2.0.0'` 幂等保护）。

## 各组件要求

| 组件 | 目标元素 | 额外要求 |
| --- | --- | --- |
| `button` | 真实 `button`/`a` | 图标用**直接子级** `svg`/`img`/`[data-qg-glyph]`，才会跟着按压平移缩放；原长按菜单接管时调 `handle.consume()` |
| `tabs` | 容器 | 项为 `[data-qg-tab]` 或 `[role=tab]`（也可用 `items` 传选择器）；独立「加号」标 `data-qg-action` 不参与导航；`onSelect(index, node)` 优先于 `.click()` |
| `slider` | `input[type=range]` | 必须**已经挂在表单/父节点里**再挂载；`defer:true` + `onPreview/onCancel` 用于媒体进度 |
| `switch` | `input[type=checkbox]` | 同上；拖到一半松手按最终位置确认 |

```html
<button id="play" class="qg-btn"><svg …/></button>
<nav id="tabbar" role="tablist">
  <button role="tab" aria-selected="true">首页</button>
  <button role="tab">发现</button>
</nav>
<input id="vol" type="range" min="0" max="100" />
<input id="loop" type="checkbox" />
```

```js
glass.tabs('#tabbar', { onSelect: (i, el) => render(i) });
glass.slider('#vol', { onPreview: v => label(v) });
glass.switch('#loop');
```

## 公开 API

| 调用 | 说明 |
| --- | --- |
| `glass.configure(opts)` | 页面级默认值，浅合并，改完自动重绘 |
| `glass.button(el, opts)` / `.tabs` / `.slider` / `.switch` | 挂载，返回句柄；同节点同类型再挂 = `update(opts)`，不重建 |
| `handle.update(change)` | 单实例覆盖；`{ reflection: undefined }` = 恢复继承 |
| `handle.destroy()` | 撤销本实例的层、监听、Observer、样式变量 |
| `handle.sync()` | 代码改了滑块/开关的值之后同步显示 |
| `handle.refresh()` / `glass.refresh()` | 背景图、字体、布局变化后重采样 |
| `glass.get(el)` / `glass.destroy()` | 查句柄 / 清整页 |
| `glass.version` | `'2.0.0'` |

## 常用 options

| 键 | 取值 | 说明 |
| --- | --- | --- |
| `reflection` | `soft` / `subtle` / `crystal` | 反光强度 0.56 / 0.29 / 1.0 |
| `appearance` | `persistent` / `interaction` | 常驻 / 按住才显现 |
| `quality` | `auto` / `high` / `standard` / `light` | 见下表 |
| `theme` | `auto` / `dark` / `light` | 也可在 options 里写 `dark:{}` / `light:{}` 例外 |
| `thickness` `refraction` `frost` `opacity` `elasticity` `follow` `stretch` `release` | 0–2（`follow`/`release` 0.35–2） | 默认 1，各管一维 |
| `reduceMotion` / `highlight` / `darkInk` / `backgroundColor` | bool / 颜色 | `darkInk` 在前景色自动判定不对时手动指定 |
| `backdrop` | 元素 / 函数 | 见下节 |

## backdrop：决定「有没有完整折射」

```js
// 1) 元素：按 getBoundingClientRect 整块拉伸绘制；图片未加载完当帧放弃
glass.button('#play', { backdrop: document.querySelector('#photo') });

// 2) 函数：自己往 2D 上下文里画，坐标是视口 CSS 像素（上下文已平移到局部区域）
glass.button('#play', {
  backdrop: (ctx, bounds) => { ctx.drawImage(photo, 0, 0, bounds.width, bounds.height); }
});
```

- 只能**读**不能写：采样区域要排除玻璃自身，否则递归拖影。
- 跨域图片会污染 canvas，代码会重置补丁画布并走 CSS 分层；不要用代理绕过跨域限制。
- 内部固定 32px 外扩、单边 ≤4096px。
- 内容/主题/尺寸变化后 `refresh()`；滚动与 resize 会自动处理。

## 画质档位

| `quality` | 输出像素比上限 | 采样倍率 | 结果 |
| --- | --- | --- | --- |
| `auto`（默认） | 2 | min(dpr, 1.4) | 有 WebGL 且给了 backdrop 就走折射 |
| `high` | 3 | min(dpr, 1.4) | 最清晰，最贵 |
| `standard` | 1.25 | 1 | 降采样背景 |
| `light` | — | — | 不碰 optics，纯 CSS 分层 |

全部实例共用一个 WebGL 上下文；只有运行中的实例排帧，空闲不耗电。

## 回退

| 情况 | 表现 |
| --- | --- |
| 无 WebGL / 上下文丢失 / 着色器编译失败 | 自动用 `.qg-lens:not(.qg-rendered)` 的分层 CSS，交互与读屏不受影响 |
| 没有 backdrop / 跨域 / 帧不可读 | 分层近似：有方向性反光和弹性，镜片下的内容不真正弯曲 |
| `forced-colors` | 隐藏 canvas，保留描边 |

回退不是失败，但要**告诉用户差了哪一步**。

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
5. `> *` 这类直接子代选择器被 `track.js` 的外壳破坏。
6. `onSelect` 和原 click 各提交一次 → 切换两次。
7. `destroy()` 前没撤业务监听 → 重复挂载、泄漏。
8. 视频只在实际帧变化时 `handle.refresh()`，别每帧刷。