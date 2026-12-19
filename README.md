# LiquidGlass

WPF 用的**液态玻璃（Liquid Glass）材质**：实时抓取窗口背后的桌面，边沿按透镜截面位移，
三条彩色通道各偏一点做出色散，再补边沿高光与内侧柔光。纯 CPU 合成，只依赖 WPF，
不引入任何第三方包、不需要 GPU 着色器、不需要 DirectX 交换链。

本仓库把 [WinIslands](https://github.com/JudeKwong/WinIslands) 灵动岛里使用的那套材质抽出来，
**并附带一份可复现规范**，让任何实现（人或 AI、任何语言）都能做出逐像素一致的效果。

- 规范：[SPEC.md](SPEC.md)
- 给另一个 AI 的施工单：[AGENT_PROMPT.md](AGENT_PROMPT.md)
- 基准输出：`docs/golden/liquid-200x72.png`，SHA-256 `09268A4D…53B7FB`

## 目录

```
src/LiquidGlass/            类库（net10.0-windows，UseWPF）
  GlassMaterial.cs          材质参数、Liquid/Frosted 预设、→ GlassSpec 映射
  GlassMode.cs              Off / Liquid / Frosted / Custom 四态
  CornerProfile.cs          连续圆角（squircle）解析边界
  GlassBackdrop.cs          背景纹理 + 盒式滤波 mip 链
  GlassCompositor.cs        逐像素合成（本项目的核心）
  DesktopBackdropCapture.cs GDI BitBlt 抓屏 + 排除出屏幕捕获
  LiquidGlassLayer.cs       可直接放进 WPF 的 FrameworkElement
  GlassDiagnostics.cs       可注入的日志出口
samples/LiquidGlass.Demo/   演示：整窗一块玻璃 + 实时参数面板
tests/LiquidGlass.Tests/    32 个用例：参数映射、圆角、形状、折射、基准哈希
docs/golden/                基准图与哈希
```

## 构建与运行

需要 **.NET 10 SDK**（`global.json` 已锁定 10.0.404）。

```powershell
dotnet build LiquidGlass.slnx -c Release
dotnet test  tests\LiquidGlass.Tests\LiquidGlass.Tests.csproj
dotnet run   --project samples\LiquidGlass.Demo
```

演示程序是**一整块透明置顶的玻璃**，右侧能实时切模式、调参数；按住左侧拖动条移动窗口，
右键退出。把播放器或网页拖到它后面，能直接看到边沿的位移与色散。

## 在 WPF 里用

```xml
<Window WindowStyle="None" AllowsTransparency="True" Background="Transparent">
  <Grid>
    <lg:LiquidGlassLayer x:Name="Glass" CornerRadius="36"/>
    <!-- 内容放上面；图层本身 IsHitTestVisible=false -->
  </Grid>
</Window>
```

```csharp
Glass.Material = GlassMaterial.Liquid();     // 或 GlassMaterial.Frosted()
Glass.IsActive = true;

// 关键：让窗口从屏幕捕获里消失，否则抓到的是自己
DesktopBackdropCapture.ExcludeFromCapture(
    new WindowInteropHelper(this).Handle, true);
```

- 图层尺寸跟随它所在的元素；圆角跟 `CornerRadius`（跟随卡片圆角裁剪半径即可）。
- `IsActive = false` 时完全不抓屏，回到宿主自己的外观。
- 抓屏/合成失败会置 `HasFailed`，并停止刷新，宿主据此回退。

## 给 AI 助手的 Skill

说一句「把这个窗口做成液态玻璃」，助手就按这套流程接手。同一份 Skill 放了三份，各工具读各自的目录：

| 工具 | 路径 |
| --- | --- |
| DeepSeek Harness | `.dsh/skills/liquid-glass/` |
| Claude Code | `.claude/skills/liquid-glass/` |
| Codex | `.agents/skills/liquid-glass/` |

- 入口 `SKILL.md`：平台分流、三种搭配、手感与验收口径。DSH 读 `whenToUse`，Claude Code 读 `when_to_use`，两个字段都写了，互不干扰；
- `agents/openai.yaml`：Codex 的界面信息（`display_name`、`short_description`、`default_prompt`）；
- `references/`：WPF 接入、Web 接入、材质分层、按压回弹、口语调参词表、验收清单；

后两份是镜像，改完用脚本同步，别手改：

```powershell
pwsh scripts/sync-skills.ps1          # 重新镜像
pwsh scripts/sync-skills.ps1 -Check   # 校验是否漂移；不一致返回 1
```

想全机可用，把目录复制到用户级根：DSH `~/.dsh/skills/`、Claude Code `~/.claude/skills/`、Codex `~/.agents/skills/`。

## 参数

| 字段 | 默认（Liquid） | 含义 |
| --- | --- | --- |
| Transparency | 0.95 | 0 = 全染色，1 = 全透明 |
| Blur | 0.50 | 0 = 清晰背景，1 = 完全磨砂 |
| Refraction | 30 | 边沿最大位移（DIP） |
| Edge | 24 | 折射带宽度（DIP） |
| Dispersion | 0.30 | 三通道位移相对差（色散） |
| Highlight | 0.80 | 边沿高光强度 |
| Shadow | 0.30 | 投影强度（卡片式用法建议 0） |
| Tint | `#FFFFFF` | 染色 |

`Frosted` 预设：`0.72 / 1.00 / 8 / 10 / 0.10 / 0.55 / 0.28 / #F2F4FA`。

## 性能

420×96 @1 DPI 一帧的逐像素合成约 **2 ms**（单核的百分之几）；拖到 2 DPI 时像素数 ×4，
约 8 ms。图层静止时按稀疏哈希跳过重算，20 fps 刷新，尺寸变化后 700 ms 内提到 60 fps。

## 限制

- 只支持 Windows（依赖 `BitBlt` 与 `SetWindowDisplayAffinity`）。
- 单一形状：不支持多块玻璃熔化、Dock 波峰、按压涟漪（见 `SPEC.md §8`）。
- 必须能把窗口排除出屏幕捕获（Win10 2004+），否则会把自己折进玻璃里 —— 这时请回退为不透明外观。
- 目标框架缺省为 `net10.0-windows10.0.19041.0`；下调到 `net8.0-windows` 只需改 csproj，
  代码本身没有用 net10 专有 API。

## 许可证

MIT，见 [LICENSE](LICENSE)。材质数学移植自 [Atrium Desktop](https://github.com/wynter-yaxley/atrium-desktop)（MIT），
逐像素实现与参数映射参考了它的 `native/core/render/shaders/glass.hlsl` 与 `settings/Atrium.Settings/GlassPreview.cs`，
详见 [NOTICE.md](NOTICE.md)。