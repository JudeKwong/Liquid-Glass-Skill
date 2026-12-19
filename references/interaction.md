# 手感 · 按压、拖动、折返、回弹

两端共用一套数值：Web 组件已经实现，WPF 需要自己接一个弹簧。物理形式固定：

```
a = ω²(target − x) − 2ζω·v
```

`ω` 是角频率（不是刚度；用刚度就取 `k = ω²`），`ζ` 是阻尼比。每帧 `dt` 夹到 0–0.04 s，再切成 ≤1/240 s 的子步积分。静止判据 `|target − x| + 0.02|v| < 0.00065`，满足才归零，否则永远在微动。

**位移单位是控件宽度的比例，不是像素。**

## 数值表

| 过程 | ω / ζ |
| --- | --- |
| 按压鼓起 | 28 / 0.78 |
| 拖动跟随 | 37×follow / 0.78 |
| 轻点脉冲（按下瞬间给速度） | 32 / 0.325，`v = clamp(v+46, 23, 48)` |
| 轻点回弹（鼓起过 0.71 之后） | 20/release / 0.59，同时 `v = max(-41, v−19)` |
| 连续栏跟随 | 39×follow / 0.86 |
| 连续栏松手吸附 | 17.8/release / 0.85 |
| 连续栏取消 | 23/release / 0.85 |
| 收拢阶段（间距 <0.105 且速度 <2.8） | 18.5/release / 0.72 |
| 滑动条拖动 | 55 / 0.92 |
| 开关松手 | 27/release / 0.82 |

`release`、`follow` 默认 1，范围 0.35–2；`release > 1` 只是轨迹变慢，**不延后提交**。

## 形变

```
a     = 按压量（0..1，减少动态效果时为 0）
pulse = clamp(wave, -0.95, 0.99) × (1 - clamp(hypot(x, y) × 8, 0, 1))
e     = (.063 或 .078) × pulse × elasticity
sx    = 1 + .105a + stretch(.44|x| - .16|y|) + e
sy    = 1 + .105a + stretch(.44|y| - .16|x|) - e
mark  = 1 + .058a - .013·pulse          // 图标等比缩放的补偿
位移   = 控件宽度 × 0.19 × tanh(2.4 × 拖动距离 / 宽度)
```

`sx/sy` 是整体形变（按压时略扁），`mark` 是图标自己的反向缩放——两者叠加，图标看起来才「被玻璃压住」而不是一起变胖。

## 状态机

**按钮 / 独立控件**

1. 按下（主指针、左键、未禁用）：`press.target = 1`，同时给脉冲弹簧一个正向速度。
2. 移动：双轴 `target = 0.19·tanh(2.4·d/width)`；位移超过约 7px 视为拖动。
3. 松手：在元素内、没拖动、没被长按消费 → 轻点：先等鼓起过 **0.71**，再换 20/0.59 回落（先舒展再回弹）；否则直接 28/release 回正；拖出则取消。
4. 回弹途中再按：从当前值与速度继续，**不重置**。
5. 键盘/读屏触发（`detail === 0`）合成一次按压，不产生真实点击。

**连续切换栏**

- 按下抓取当前偏移；拖动时偏移逐渐被消除；越界用软限 `clamped + 0.18·tanh(超出)`。
- 松手按**最终触点**选最近项（等距偏向起始项）；垂直位移超过约 72px 视为放弃。
- 速度先限幅再吸附；镜片先动，接近目标才收拢按压量。
- 经过不提交、不预载；只在松手提交一次。

**滑块 / 开关**

- 拖动实时派发 `input`，有效松手派发一次 `change`；媒体进度可用 `defer` 先预览后提交。
- 开关拖动过中点先预览，松手确认；无变化不重复提交。
- 被纵向滚动接管、多指、失焦、禁用 → 回真实值。

## WPF 侧的配方

WPF 库只提供**材质**（图层），不带按压。手感要自己加在内容元素上：

```csharp
sealed class Spring
{
    public double Value, Target, Velocity;
    public double K = 28, Z = 0.78;

    public bool Step(double dt)
    {
        int n = Math.Max(1, (int)Math.Ceiling(dt * 240));
        double h = dt / n;
        for (int i = 0; i < n; i++)
        {
            double a = K * K * (Target - Value) - 2 * K * Z * Velocity;
            Velocity += a * h;
            Value += Velocity * h;
        }
        if (Math.Abs(Target - Value) + Math.Abs(Velocity) * 0.02 >= 0.00065) return true;
        Value = Target; Velocity = 0; return false;
    }

    public void Snap() { Value = Target; Velocity = 0; }
}
```

```csharp
// 一帧：dt 来自 Stopwatch，夹到 0–0.04
CompositionTarget.Rendering += (_, _) =>
{
    double dt = _clock.Elapsed.TotalSeconds - _last; _last += dt;
    bool moving = _press.Step(Math.Clamp(dt, 0, 0.04));
    moving |= _offX.Step(...); moving |= _offY.Step(...); moving |= _wave.Step(...);
    Apply();                       // 写 ScaleTransform / TranslateTransform / 图标反向缩放
    if (!moving) _running = false; // 静止就停帧，别常驻 60fps
};
```

要点：

- `MouseDown` → `press.Target = 1` 并给脉冲初速；`MouseMove`（有捕获）→ 计算拖动位移；`MouseUp`/`LostMouseCapture`/`IsEnabledChanged` → 判轻点或取消。
- 减少动态效果读 `SystemParameters.ClientAreaAnimation`（false 时直接 `Snap()`，保留颜色与状态反馈）。
- **不要每帧改 `GlassMaterial`**：图层 50ms 才轮询一次，逐帧改参数只会白烧 CPU。要做「按住更亮」，改用图层外层的 `Opacity` 或离散 2–3 档，并在松手后 `RequestRedraw()` 一次。
- 图层本身不带圆角动画：`CornerRadius` 改了要重算整帧。

## 无障碍

- 减少动态效果：去掉位移、追光与脉冲，`press` 直接到位；选中态、颜色、开关位置照常变化。
- 键盘：按钮 `Enter`/`Space`；连续栏 `←/→/Home/End`；滑块方向键与 `PageUp/Down`；开关 `Space`。
- 焦点框：可见、对比足够（Web 用 `--qg-accent`，WPF 用系统焦点笔刷）；`forced-colors` / 高对比度下不要用 canvas 表示状态。
- 读屏：保留真实控件与名称，玻璃层标 `aria-hidden` / `IsHitTestVisible=false`。
- 取消路径：`Escape`、指针捕获丢失、窗口失焦、页面隐藏都要回到未按下状态。