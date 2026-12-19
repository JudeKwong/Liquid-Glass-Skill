/* 首页交互：组件挂载、复制、安装标签页 */
(() => {
  'use strict';

  const q = window.LiquidGlass;
  const backdropImg = document.getElementById('page-backdrop');
  const coverImg = document.getElementById('cover-img');

  /** 按 cover 比例把图片画进当前视口，避免 object-fit 造成拉伸。 */
  function coverBackdrop(img) {
    return (ctx) => {
      if (!img || !img.complete || !img.naturalWidth) return false;
      const vw = window.innerWidth;
      const vh = window.innerHeight;
      const ir = img.naturalWidth / img.naturalHeight;
      const vr = vw / vh;
      let sx = 0, sy = 0, sw = img.naturalWidth, sh = img.naturalHeight;
      if (ir > vr) {
        sw = sh * vr;
        sx = (img.naturalWidth - sw) / 2;
      } else {
        sh = sw / vr;
        sy = (img.naturalHeight - sh) / 2;
      }
      ctx.drawImage(img, sx, sy, sw, sh, 0, 0, vw, vh);
    };
  }

  function boot() {
    if (!q) return;

    const pageBackdrop = coverBackdrop(backdropImg);
    const coverForButton = coverBackdrop(coverImg);

    // 播放键：玻璃压在封面上，镜片下是封面本身
    const playEl = document.getElementById('play');
    if (playEl) {
      q.button(playEl, {
        backdrop: coverForButton,
        reflection: 'soft',
        appearance: 'persistent',
        theme: 'dark'
      });
    }

    // 进度条：镜片采样整页背景
    const progressEl = document.getElementById('progress');
    if (progressEl) {
      q.slider(progressEl, {
        backdrop: pageBackdrop,
        reflection: 'subtle',
        accent: '#cfe4ff',
        theme: 'dark'
      });
    }

    // 安装：助手标签页
    const tabsEl = document.getElementById('install-tabs');
    const line = document.getElementById('install-line');
    const hint = document.getElementById('install-cmd-text');
    const copyBtn = document.getElementById('install-copy');
    const repo = 'git clone https://github.com/JudeKwong/Liquid-Glass-Skill ';
    let current = '.dsh/skills/liquid-glass';

    function paint(path) {
      current = path;
      if (line) {
        line.innerHTML = 'git clone <span class="tok">https://github.com/JudeKwong/Liquid-Glass-Skill</span> ' + path;
      }
      if (hint) hint.textContent = '选择你的助手，然后复制这一行：';
      if (copyBtn) { copyBtn.dataset.done = '0'; copyBtn.textContent = '复制'; }
    }

    if (tabsEl) {
      // tabs 用 aria-selected 判断选中项，宿主必须在 onSelect 里同步它
      const mark = (node) => {
        tabsEl.querySelectorAll('[role="tab"]').forEach((b) => {
          b.setAttribute('aria-selected', b === node ? 'true' : 'false');
        });
      };
      q.tabs(tabsEl, {
        backdrop: pageBackdrop,
        reflection: 'soft',
        theme: 'dark',
        keyboard: true,
        onSelect: (index, node) => {
          mark(node);
          paint(node.dataset.path || current);
        }
      });
    }

    if (copyBtn) {
      copyBtn.addEventListener('click', () => copyText(repo + current, copyBtn));
    }
  }

  const copyState = new WeakMap();

  async function copyText(text, btn) {
    let ok = false;
    try {
      await navigator.clipboard.writeText(text);
      ok = true;
    } catch {
      const ta = document.createElement('textarea');
      ta.value = text;
      ta.setAttribute('readonly', '');
      ta.style.cssText = 'position:fixed;top:-100px;opacity:0';
      document.body.appendChild(ta);
      ta.select();
      try { ok = document.execCommand('copy'); } catch { ok = false; }
      ta.remove();
    }
    const label = btn.dataset.label || btn.textContent.trim();
    btn.dataset.label = label;
    btn.dataset.done = ok ? '1' : '0';
    btn.textContent = ok ? '已复制' : '复制失败';
    clearTimeout(copyState.get(btn));
    copyState.set(btn, setTimeout(() => {
      btn.textContent = label;
      btn.dataset.done = '0';
    }, 1600));
  }

  document.addEventListener('click', (e) => {
    const btn = e.target.closest('[data-copy]');
    if (!btn) return;
    e.preventDefault();
    copyText(btn.dataset.copy, btn);
  });

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot, { once: true });
  } else {
    boot();
  }
})();
