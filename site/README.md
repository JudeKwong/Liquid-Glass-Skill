# 官网 · site/

纯静态站点，部署在 Cloudflare Pages：<https://liquid-glass-skill.pages.dev>。
正式域名 `liquid-glass-skill.judekwong.com`，两个别名域名 301 到它。

## 本地预览

```powershell
# 任意静态服务器都行；目录要是 site/
python -m http.server 4189 --directory site
# 打开 http://127.0.0.1:4189/
```

想连 `_worker.js` 一起测，用 Pages 的本地运行时：

```powershell
npx wrangler pages dev site --port 4180
```

## 结构

```
index.html                 首页
liquid-glass/index.html    Playground（/liquid-glass/）
assets/                    站点样式、脚本、背景图、OG 图
glass/                     Liquid Glass 组件（MIT，从仓库 assets/web 拷入，勿单独改）
_worker.js                 域名归一：别名 301 到主域名
_headers                   缓存与安全头
_redirects                 同站路径规范化（host 级跳转不在此文件）
robots.txt / sitemap.xml
```

## 部署

```powershell
npx wrangler pages deploy site --project-name liquid-glass-skill --branch master --commit-dirty=true
```

项目已创建，生产分支 `master`。改了 `site/` 里的东西重新跑一次即可。

## 域名

三个自定义域名已挂到 Pages 项目上，但**DNS 记录要单独建**（wrangler 的 OAuth 令牌没有 DNS 写权限，
Pages 因此没能自动补记录）。在 `judekwong.com` 这个 zone 里加三条，全部开启代理（橙色云）：

| 类型 | 名称 | 内容 | 代理 |
| --- | --- | --- | --- |
| CNAME | `liquid-glass-skill` | `liquid-glass-skill.pages.dev` | 已代理 |
| CNAME | `liquidglassskill` | `liquid-glass-skill.pages.dev` | 已代理 |
| CNAME | `liquidglass` | `liquid-glass-skill.pages.dev` | 已代理 |

或者更省事：Cloudflare 面板 → Workers & Pages → `liquid-glass-skill` → **Custom domains**，
把三个域名各点一次；面板有 DNS 权限，会自动补记录。

记录生效后 Pages 会自动签发证书，`custom domain` 状态从 `pending` 变 `active`。

## 为什么重定向写在 `_worker.js`

Cloudflare Pages 的 `_redirects` 明确不支持按 host 跳转（官方文档的 Domain-level redirects 是 ❌），
所以别名域名用 `_worker.js` 里的一次判断做 301，其余请求 `env.ASSETS.fetch(request)` 交回静态资源。
好处是规则跟着代码走，不用去面板配 Redirect Rule；代价是所有请求都过一层 Worker（亚毫秒级）。

## 验收

```powershell
curl -I https://liquid-glass-skill.pages.dev/liquid-glass        # 308 → /liquid-glass/
curl -I https://liquidglass.judekwong.com/                       # 301 → 主域名（DNS 生效后）
```

浏览器里检查：控制台无报错、`/liquid-glass/` 的镜片在动、窄屏不横向溢出。