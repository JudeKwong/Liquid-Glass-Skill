/* Playground：组件挂载 + 参数联动 */
(() => {
  'use strict';

  const q = window.LiquidGlass;
  const bg = document.getElementById('page-backdrop');
  const handles = [];
  const byName = {};

  const DEFAULTS = {
    reflection: 'soft',
    appearance: 'persistent',
    material: 0.82,
    thickness: 1,
    refraction: 1,
    frost: 1,
    opacity: 1,
    quality: 'auto'
  };
  const state = { ...DEFAULTS };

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

  const backdrop = coverBackdrop(bg);

  function options() {
    return {
      reflection: state.reflection,
      appearance: state.appearance,
      thickness: state.thickness,
      refraction: state.refraction,
      frost: state.frost,
      opacity: state.opacity,
      quality: state.quality,
      theme: 'dark',
      backdrop
    };
  }

  function track(name, handle) {
    if (!handle) return;
    byName[name] = handle;
    handles.push(handle);
  }

  function boot() {
    if (!q) return;

    track('play', q.button('#demo-play', options()));
    track('like', q.button('#demo-like', options()));
    track('share', q.button('#demo-share', options()));

    track('tabs', q.tabs('#demo-tabs', {
      ...options(),
      keyboard: true,
      onSelect: () => {}
    }));

    track('volume', q.slider('#demo-volume input', {
      ...options(),
      accent: '#cfe4ff'
    }));

    track('loop', q.switch('#demo-loop', options()));

    // 3.0 的通用玻璃容器：真实内容留在原布局里，玻璃是一层
    track('surface', q.surface('#demo-surface', {
      ...options(),
      material: state.material,
      radius: 18
    }));

    // 参数控件本身也是玻璃
    const reflectionEl = document.getElementById('opt-reflection');
    const markReflection = (node) => {
      reflectionEl.querySelectorAll('[role="tab"]').forEach((b) => {
        b.setAttribute('aria-selected', b === node ? 'true' : 'false');
      });
    };

    track('reflection', q.tabs(reflectionEl, {
      ...options(),
      keyboard: true,
      onSelect: (index, node) => {
        markReflection(node);
        state.reflection = node.dataset.v || 'soft';
        apply();
      }
    }));

    track('interaction', q.switch('#opt-interaction', {
      ...options(),
      onSelect: null
    }));

    const sliderIds = ['thickness', 'refraction', 'frost', 'opacity'];
    for (const id of sliderIds) {
      track(id, q.slider('#opt-' + id, {
        ...options(),
        accent: '#9cc7ff',
        onPreview: (v) => {
          state[id] = round(v);
          apply();
        }
      }));
    }

    track('material', q.slider('#opt-material', {
      ...options(),
      accent: '#9cc7ff',
      onPreview: (v) => {
        state.material = round(v);
        byName.surface?.update({ material: state.material });
        apply();
      }
    }));

    track('light', q.switch('#opt-light', options()));

    bindControls();
    apply();
    watchRender();
  }

  function bindControls() {
    const interaction = document.getElementById('opt-interaction');
    interaction.addEventListener('change', () => {
      state.appearance = interaction.checked ? 'interaction' : 'persistent';
      apply();
    });

    const light = document.getElementById('opt-light');
    light.addEventListener('change', () => {
      state.quality = light.checked ? 'light' : 'auto';
      apply();
    });

    document.getElementById('reset').addEventListener('click', reset);

    window.addEventListener('resize', () => {
      for (const h of handles) h.refresh?.();
    }, { passive: true });
  }

  function round(v) {
    return Math.round(v * 100) / 100;
  }

  function output(id, value) {
    const el = document.getElementById('out-' + id);
    if (el) el.textContent = Number(value).toFixed(2);
  }

  const codeEl = document.getElementById('code');
  const readout = document.getElementById('mode-readout');

  function apply() {
    const opts = options();
    const view = { ...opts };
    delete view.backdrop;
    delete view.theme;
    view.material = state.material;

    for (const h of handles) h.update?.(opts);

    output('thickness', state.thickness);
    output('refraction', state.refraction);
    output('frost', state.frost);
    output('opacity', state.opacity);
    output('material', state.material);

    if (readout) readout.textContent = state.reflection + ' · ' + state.appearance;

    if (codeEl) {
      codeEl.textContent = 'LiquidGlass.button(el, ' + JSON.stringify(view, null, 2) + ')';
    }
  }

  function reset() {
    Object.assign(state, DEFAULTS);
    document.getElementById('opt-interaction').checked = false;
    document.getElementById('opt-light').checked = false;
    document.querySelectorAll('#opt-reflection [role="tab"]').forEach((b) => {
      b.setAttribute('aria-selected', b.dataset.v === state.reflection ? 'true' : 'false');
    });
    for (const id of ['thickness', 'refraction', 'frost', 'opacity', 'material']) {
      const input = document.getElementById('opt-' + id);
      input.value = String(state[id]);
      byName[id]?.sync?.();
    }
    byName.surface?.update({ material: state.material });
    byName.reflection?.sync?.();
    byName.interaction?.sync?.();
    byName.light?.sync?.();
    apply();
  }

  function watchRender() {
    const note = document.getElementById('render-note');
    if (!note) return;

    const check = () => {
      if (state.quality === 'light') {
        note.hidden = false;
        note.textContent = '轻量模式：已跳过折射，只用分层光影。反光与弹性仍在，镜片下的背景不会弯曲。';
        return;
      }
      const rendered = document.querySelectorAll('.qg-lens.qg-rendered').length;
      if (rendered > 0) {
        note.hidden = true;
      } else {
        note.hidden = false;
        note.textContent = '这个浏览器没给出可用的 WebGL，镜片已自动降级为分层光影：有方向性反光与弹性，但背景不会按路径弯曲。';
      }
    };

    setTimeout(check, 900);
    document.getElementById('opt-light').addEventListener('change', () => setTimeout(check, 120));
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot, { once: true });
  } else {
    boot();
  }
})();
