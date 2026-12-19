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

三个自定义域名已挂在 Pages 项目上，DNS 记录也已建好（CNAME → `liquid-glass-skill.pages.dev`，全部开启代理），
状态 `active`，证书由 Cloudflare 自动签发。

| 主机 | 行为 |
| --- | --- |
| `liquid-glass-skill.judekwong.com` | 主域名，直接服务站点 |
| `liquidglassskill.judekwong.com` | 301 → 主域名（保留路径与查询串） |
| `liquidglass.judekwong.com` | 301 → 主域名（保留路径与查询串） |

> 注意：DNS 记录**不能用 wrangler 的 OAuth 令牌建**。实测 `POST /zones/{zone}/dns_records` 返回
> `403 code=10000`，`POST /accounts/{id}/workers/domains` 返回 `405 Method not allowed for this authentication scheme`，
> 因为 wrangler 的 scope 列表里没有 `dns:*`。要么在面板里加（本仓库就是这么做的），要么用带 `Zone.DNS:Edit` 的 API Token。
> 新项目重新接入时，先在面板把三条 CNAME 建好，Pages 侧不用改。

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