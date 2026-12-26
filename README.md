# 液态玻璃 · Liquid Glass

给 AI 编程助手的 **Skill**：说一句「把这个窗口做成液态玻璃」，助手会按同一套语言落地 ——
桌面用真实抓屏折射的 WPF 材质，网页用可弯曲背景的 JS 组件。

> 仓库 `Liquid-Glass-Skill`，技能名 `liquid-glass`，安装目录用技能名。

官网：<https://liquid-glass-skill.judekwong.com>　·　[Playground](https://liquid-glass-skill.judekwong.com/liquid-glass/)

- 入口：[SKILL.md](SKILL.md)
- 三种搭配、按压/拖动/回弹手感、口语调参词表、验收清单，都在 `references/`
- 随包两套实现：`assets/wpf/`（C# 材质库 + 示例 + 32 个用例）与 `assets/web/`（MIT：按钮 / 连续栏 / 滑块 / 开关 / **GlassSurface 容器** / 可选 WebGL 折射）
- 官网源码在 `site/`，部署到 Cloudflare Pages（说明见 [site/README.md](site/README.md)）

## 安装

本仓库根目录就是技能目录，按助手放到对应位置即可：

| 助手 | 放这里 |
| --- | --- |
| DeepSeek Harness | `.dsh/skills/liquid-glass/` |
| Claude Code | `.claude/skills/liquid-glass/` |
| Codex | `.agents/skills/liquid-glass/` |
| 其他支持 Agent Skills 的助手 | 任意技能根目录 |

```powershell
# 项目内安装
git clone https://github.com/JudeKwong/Liquid-Glass-Skill .dsh/skills/liquid-glass

# 或全机可用
git clone https://github.com/JudeKwong/Liquid-Glass-Skill $HOME/.dsh/skills/liquid-glass
```

也可以把下面这段直接发给助手：

> 请把 https://github.com/JudeKwong/Liquid-Glass-Skill 克隆到本项目的 `.dsh/skills/liquid-glass`（Claude Code 用 `.claude/skills/liquid-glass`，Codex 用 `.agents/skills/liquid-glass`），读 `SKILL.md` 后告诉我怎么调用。

不想用 git：到 [Releases](https://github.com/JudeKwong/Liquid-Glass-Skill/releases) 下载压缩包，解压后把 `liquid-glass` 文件夹放进上表对应的目录即可。

新开对话说「用液态玻璃把这个窗口的按钮重做一下」即可；助手会先问清平台，再给三种搭配让你选。

## 三种搭配

手感相同，只差反光强度与显现时机。可以组合，例如「选 1，播放键用 3」。

| # | 名称 | 观感 |
| --- | --- | --- |
| 1 | 自然融合（默认） | 主要操作常驻柔和玻璃，亮边克制 |
| 2 | 低调微光 | 静止接近原样，按住才浮起一圈细光 |
| 3 | 晶莹通透 | 常驻玻璃有强方向高光，边沿色散明显 |

## 目录

```
SKILL.md                  技能入口：平台分流、三种搭配、骨架、验收
references/
  wpf.md                  WPF 接入手册：API、参数、性能、坑、自检
  web.md                  Web 接入手册：组件、backdrop、画质档位、回退
  design.md               材质分层、明暗与背景规则
  interaction.md          弹簧数值、状态机、WPF 弹簧配方、无障碍
  parameters.md           口语 → 参数、四层合并、记录与迁移
  validation.md           验收清单与常见失败
agents/openai.yaml        Codex 的界面信息（display_name / default_prompt）
assets/wpf/               WPF 参考实现（MIT）
  src/LiquidGlass/        类库：抓屏、mip、逐像素合成、FrameworkElement
  samples/                演示：整窗一块玻璃 + 实时参数面板
  tests/                  32 个用例：参数映射、形状、折射、基准哈希
  SPEC.md                 可复现规范（逐像素）
  golden/                 基准图与哈希
assets/web/               Web 玻璃组件（MIT）：含 surface.js、recipe.js
assets/presets/           预设：defaults / music / reading / messages / project.example
```

## WPF 参考实现

`assets/wpf/` 是一个独立的 WPF 解决方案：纯 CPU 合成，只依赖 WPF，抓取窗口背后的桌面做折射、色散与边沿高光。

```powershell
cd assets/wpf   # global.json 锁了 .NET 10 SDK 10.0.404，要在这一层跑
dotnet build LiquidGlass.slnx -c Release
dotnet test  tests\LiquidGlass.Tests\LiquidGlass.Tests.csproj
dotnet run   --project samples\LiquidGlass.Demo
dotnet run   --project samples\LiquidGlass.Demo -- --selftest   # 打印哈希，退出码 0/1
```

需要 .NET 10 SDK（`assets/wpf/global.json` 锁 10.0.404）。基准哈希
`09268A4DD95E087A65E4130C68B001BE6A427908A4B26D1144015B6F6B53B7FB`，任何移植都拿它验收。

怎么把它接进宿主窗口、有哪些坑（抓屏排除、`Shadow=0`、面积上限、录屏黑洞），见 `references/wpf.md`。

## Web 组件

`assets/web/` 拷进项目，按顺序引入，然后挂载：

```html
<link rel="stylesheet" href="glass/glass.css">
<script src="glass/core.js"></script>
<script src="glass/optics.js"></script>   <!-- 需要完整折射时 -->
<script src="glass/surface.js"></script>  <!-- 面板 / 卡片 / 搜索栏外壳 -->
<script src="glass/button.js"></script>
<script>
  LiquidGlass.button('#play', { play: true, material: 0, reflection: 'soft' });
  LiquidGlass.surface('#card', { material: 0.82, radius: 20 });
</script>
```

保留真实的 `button` / `input` 与业务监听，玻璃只加一层装饰；要完整折射就传 `backdrop`，否则自动退到 CSS 分层外观。
3.x 新增 `material`（0 水晶 ↔ 1 磨砂）、`clarity`、`smoothing`、`shine`、`damping`、`nesting`，以及 `glass.surface()` 容器、
`sharedBackdrop` / `liveBackdrop` 取样与 `recipe.js` 可移植配置（`schema:3`）。详见 `references/web.md`。

## 许可

- 本仓库文档与 Skill 结构：MIT，见 [LICENSE](LICENSE)。
- Web 组件与参数模板：MIT，第三方版权与许可文本见 [LICENSE-MIT](LICENSE-MIT) 与各源文件文件头。
- WPF 库：MIT；材质数学移植自 Atrium Desktop（MIT）。
- 第三方声明见 [NOTICE.md](NOTICE.md)。
