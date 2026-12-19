/**
 * 域名归一：两个别名子域 301 到主域名，其余交给静态资源。
 * Cloudflare Pages 的 _redirects 不支持按 host 跳转，所以用 _worker.js 做。
 */
const CANONICAL = 'liquid-glass-skill.judekwong.com';
const ALIASES = new Set(['liquidglassskill.judekwong.com', 'liquidglass.judekwong.com']);

export default {
  async fetch(request, env) {
    const url = new URL(request.url);
    const host = url.hostname.toLowerCase();

    if (ALIASES.has(host)) {
      return Response.redirect(`https://${CANONICAL}${url.pathname}${url.search}`, 301);
    }

    // /liquid-glass 补斜杠；Pages 对目录默认也会 308，这里显式一次，避免 404 页
    if (url.pathname === '/liquid-glass') {
      return Response.redirect(`https://${host}/liquid-glass/${url.search}`, 308);
    }

    return env.ASSETS.fetch(request);
  }
};