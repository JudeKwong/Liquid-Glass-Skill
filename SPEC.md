# SPEC — 液态玻璃材质（可复现规范）

本文件是**规范**，不是说明。目标是：任何实现者（人或 AI、任何语言）只读本文件 + 基准图，
就能逐像素复现同一张玻璃。

参考实现位于 `src/LiquidGlass/`（C#，MIT）。二者如有出入，**以参考实现 + 基准哈希为准**，
并请提 issue 修正本文件。

---

## 1. 坐标系与单位

- 目标位图（窗口）宽 `W`、高 `H`，单位**像素**，原点在左上角，y 向下。
- 形状左上角为 `(0,0)`，右下角为 `(W,H)`；形状四周可有 `inset` 的留白（投影空间），
  灵动岛这类卡片式用法取 `inset = 0`。
- 半宽/半高：`bx = W/2 - inset`，`by = H/2 - inset`。
- 一个像素取**中心**：`px = x + 0.5`，`py = y + 0.5`；相对形状中心的坐标 `cx = px - W/2`，`cy = py - H/2`。
- 一切长度在进入算法前已乘上「像素 / DIP」比例 `scale`（见 §2）。

## 2. 参数（从材质参数到着色参数）

材质字段（DIP 与 0..1 比例）：`Transparency`、`Blur`、`Refraction`、`Edge`、`Dispersion`、
`Highlight`、`Shadow`、`Tint(0xRRGGBB)`。

换算到像素参数：

```
Radius     = cornerRadiusDip * scale
Edge       = Edge            * scale      // 折射带宽度
Refract    = Refraction      * scale      // 边沿最大位移
Dispersion = Dispersion                    // 无单位
BlurLod    = max(0, 1.0 + 4.5*Blur + log2(scale))
BlurMix    = min(1.0, Blur*4)
TintMix    = 1.0 - Transparency
Tint       = (R/255, G/255, B/255)
Highlight  = Highlight
Shadow     = Shadow
Inset      = round(insetDip * scale)
```

两个预设（**唯一权威数值**）：

| 字段 | Liquid（默认） | Frosted |
| --- | --- | --- |
| Transparency | 0.95 | 0.72 |
| Blur | 0.50 | 1.00 |
| Refraction | 30 | 8 |
| Edge | 24 | 10 |
| Dispersion | 0.30 | 0.10 |
| Highlight | 0.80 | 0.55 |
| Shadow | 0.30 | 0.28 |
| Tint | `#FFFFFF` | `#F2F4FA` |

## 3. 连续圆角（squircle）

```
cornerProfile(bx, by, r):
    half   = max(0, min(bx, by))
    r      = clamp(r, 0, half)
    reach  = min(r * 1.6, half)
    if reach <= 0: return (0, 0.02)
    if bx == by and r == half: return (reach, 0)      // 正圆：曲率处处相同
    v  = 1 - 0.2928932188134525 * r / reach
    a  = max(0.02, (2*v^4 - v^2) / (1 - v^2))
    return (reach, a)
```

有符号距离（`p = (x, y)` 相对形状中心）：

```
sd(x, y):
    qx = |x| - bx + reach
    qy = |y| - by + reach
    if min(qx, qy) <= 0: return max(qx, qy) - reach
    if reach <= 0:       return sqrt(qx^2 + qy^2)
    n = sqrt(qx^2 + qy^2)
    repeat 2 times:                       // 牛顿迭代逼近真实距离
        vx = qx/n; vy = qy/n
        dx = a + (1-a)*vx^2;  dy = a + (1-a)*vy^2
        fx = 2*vx*vx^2*(2a + (1-a)*vx^2) / dx^2
        fy = 2*vy*vy^2*(2a + (1-a)*vy^2) / dy^2
        n *= 1 + (vx^4/dx + vy^4/dy - 1) / (vx*fx + vy*fy)
    return (n - reach) * (vx*fx + vy*fy) / sqrt(fx^2 + fy^2)
```

解析边界（用于抗锯齿，`q` 同上）：

```
cornerEdge(qx, qy):
    if reach <= 0 or min(qx, qy) <= 0: return max(qx, qy) - reach
    x = qx/reach; y = qy/reach
    dx = a + (1-a)*x^2; dy = a + (1-a)*y^2
    fx = 2*x*x^2*(2a + (1-a)*x^2) / dx^2
    fy = 2*y*y^2*(2a + (1-a)*y^2) / dy^2
    return (x^4/dx + y^4/dy - 1) * reach / max(sqrt(fx^2+fy^2), 1e-12)
```

## 4. 背景与 mip 链

- 背景是 **BGRA8、sRGB、非预乘**，尺寸与窗口一致（`inset = 0` 时直接就是窗口背后的画面）。
- mip 链：每级尺寸 `max(1, (w+1)/2) × max(1, (h+1)/2)`，2×2 盒式滤波：

```
取源像素 (2x,2y)、(2x+1,2y)、(2x,2y+1)、(2x+1,2y+1)，越界时钳到 w-1 / h-1；
每个通道 = (四个值之和 + 2) / 4 取整；alpha 一律写 255。
```

- 采样：三线性 + 边缘钳制（等价 `SampleLevel(Linear, uv, lod)`）。

## 5. 逐像素流程（顺序不可换）

对每个像素：

1. `d = sd(cx, cy)`；`ds = sd(cx, cy - Inset*0.25)`。
2. `shadowA = d >= 0 ? Shadow * exp(-max(ds,0) * 1/max(Inset*0.35, 1)) : 0`。
3. **早退**：`d > 1.5` → 该像素只写投影：`A = round(saturate(shadowA)*255)`，RGB = 0，结束。
4. 法线（中心差分，`eps = 1`）：
   `gx = sd(cx+eps,cy) - sd(cx-eps,cy)`，`gy = sd(cx,cy+eps) - sd(cx,cy-eps)`；
   `n = normalize(gx, gy)`（`|g| < 1e-5` 时取零向量）。
5. 覆盖率：
   `aa = max(|nx| + |ny|, 1e-3)`，
   `edgeDistance = cornerEdge(|cx| - bx + reach, |cy| - by + reach)`，
   `cov = saturate(0.5 - edgeDistance / aa)`；`cov <= 0` → 同第 3 步的投影输出，结束。
6. 透镜位移：
   `depth = max(-d, 0)`，`t = saturate(1 - depth/Edge)`，
   `profile = 1 - sqrt(saturate(1 - t*t))`，`off = -n * Refract * profile`。
7. 采样背景（`ix = px, iy = py`）：

   **清晰**（`BlurMix < 1`）：
   ```
   sharp.r = sample(ix + off.x*(1+Dispersion), iy + off.y*(1+Dispersion), 0).r
   sharp.g = sample(ix + off.x,              iy + off.y,              0).g
   sharp.b = sample(ix + off.x*(1-Dispersion), iy + off.y*(1-Dispersion), 0).b
   off 为零向量时三通道都取真值（结果相同，可省）。
   ```
   **模糊**（`BlurMix > 0`）：`s = 2^BlurLod * 0.75`
   ```
   soft = 0.40 * sample(ix+off.x,        iy+off.y,        BlurLod)
        + 0.15 * sample(ix+off.x+s,      iy+off.y,        BlurLod)
        + 0.15 * sample(ix+off.x-s,      iy+off.y,        BlurLod)
        + 0.15 * sample(ix+off.x,        iy+off.y+s,      BlurLod)
        + 0.15 * sample(ix+off.x,        iy+off.y-s,      BlurLod)
   ```
   `col = lerp(sharp, soft, BlurMix)`。
8. 提亮（vibrancy）：`luma = dot(col, (0.2126, 0.7152, 0.0722))`；
   `col = (luma + (col - luma) * (1 + 0.22*Highlight)) * (1 + 0.04*Highlight)`。
9. 染色：`col += (Tint - col) * TintMix`。
10. 光照（`Light = (-0.6, -0.8)` 已归一化）：
    ```
    lit      = saturate(dot(n, Light))
    back     = saturate(dot(n, -Light))
    rimLine  = 1 - smoothstep(0, 1.6, depth)
    glow     = saturate(1 - depth / (Edge*1.6))
    sheenT   = saturate(1 - (py - Inset) / max(2*by, 1))
    sheen    = Highlight * 0.045 * sheenT^2
    add      = Highlight*rimLine*(0.22 + 0.78*lit + 0.35*back)
             + Highlight*glow^2*lit*0.16
             + sheen
    col     += add
    ```
11. 暗带：`band = smoothstep(0, Edge*0.5, depth) * (1 - smoothstep(Edge*0.5, Edge*1.3, depth))`；
    `col *= 1 - 0.05*band*(1 - lit)`。
12. 收尾：`col = clamp(col, 0, 1)`；`a = cov + (1-cov)*shadowA`。
    **预乘**写入：`B = round(col.b*cov*255)`，`G = round(col.g*cov*255)`，
    `R = round(col.r*cov*255)`，`A = round(a*255)`（四舍五入，`saturate` 后取整）。

`saturate(x) = clamp(x, 0, 1)`；`smoothstep(a,b,x) = t*t*(3-2t)`，`t = saturate((x-a)/(b-a))`。

## 6. 基准图（用于验收）

固定输入，**必须逐像素一致**：

- 尺寸 `200 × 72`，`inset = 0`，`scale = 1`，圆角 `36`，Liquid 预设。
- 背景（BGRA8，写入顺序 B,G,R,A）：

```
mx = min(x, W-1-x)
v  = 40 + ((mx / 6) mod 2) * 180
if y <  H/3     : v = min(255, v + 40)
if y >  2*H/3   : v = max(0,   v - 30)
B = 255 - v ;  G = v ;  R = v ;  A = 255
```

- 期望输出（整幅 200×72×4 字节 BGRA 的 SHA-256）：

```
09268A4DD95E087A65E4130C68B001BE6A427908A4B26D1144015B6F6B53B7FB
```

- 参考图：`docs/golden/liquid-200x72.png`（同一次渲染的 PNG）。
- 参考实现里的用例：`tests/LiquidGlass.Tests/GoldenTests.cs`。

> 注意：该哈希对浮点实现敏感。x64 + IEEE 754 双/单精度、按本规范顺序计算即可命中；
> 自行合并运算或改用 FMA 可能差最后一位。

## 7. 宿主集成（参考做法，非强制）

1. 抓取窗口矩形背后的屏幕像素，填进背景第 0 级，建 mip，合成，写进 `WriteableBitmap`。
2. 抓屏前必须让窗口**排除出屏幕捕获**（Windows：`SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE)`），
   否则抓到的是自己，玻璃会把自己折进去。
3. 尺寸/圆弧变化、桌面变化时重算；桌面一帧没变可以按稀疏哈希跳过。
4. 拿不到抓屏或排除权限时回退为不透明外观，不要留半透明残影。

## 8. 参考实现的删除项

参考实现只实现单片、单一圆角的形状，因此以下分支**不要求**实现：
多块玻璃熔化（smin）、Dock 上浮波峰、标签尾巴、按压涟漪、投影外围留白（`inset > 0` 的完整投影）。