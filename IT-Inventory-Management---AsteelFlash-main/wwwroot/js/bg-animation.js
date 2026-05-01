window.BgAnimation = {
  _raf: null,
  _pts: [],
  _ctx: null,
  _W: 0,
  _H: 0,
  _disp: null,

  _palette: function (dark) {
    if (dark) {
      return { fr: 13, fg: 24, fb: 40, lr: 42, lg: 64, lb: 128, lineBase: 0.22, dotA: 0.72 };
    }
    return { fr: 232, fg: 237, fb: 248, lr: 26, lg: 45, lb: 90, lineBase: 0.10, dotA: 0.40 };
  },

  _smooth: function (cur, target, factor) {
    if (Math.abs(target - cur) < 0.01) return target;
    return cur + (target - cur) * factor;
  },

  init: function () {
    const canvas = document.getElementById('af-bg-canvas');
    if (!canvas) return;
    this._ctx = canvas.getContext('2d');
    this._resize();
    this._mkPts();
    this._startLoop();
    window.addEventListener('resize', () => { this._resize(); this._mkPts(); });
  },

  _getTheme: function () {
    return document.body.classList.contains('rz-dark') ||
           document.documentElement.hasAttribute('data-theme') &&
           document.documentElement.getAttribute('data-theme') === 'humanistic-dark'
           ? 'dark' : 'light';
  },

  _resize: function () {
    const canvas = document.getElementById('af-bg-canvas');
    if (!canvas) return;
    this._W = canvas.width  = canvas.offsetWidth;
    this._H = canvas.height = canvas.offsetHeight;
  },

  _mkPts: function () {
    this._pts = Array.from({ length: 50 }, () => ({
      x: Math.random() * this._W,
      y: Math.random() * this._H,
      vx: (Math.random() - 0.5) * 0.35,
      vy: (Math.random() - 0.5) * 0.35,
      r: Math.random() * 1.6 + 0.5
    }));
  },

  _startLoop: function () {
    cancelAnimationFrame(this._raf);
    const self = this;
    function frame() {
      const ctx = self._ctx;
      const W = self._W, H = self._H;
      const dark = self._getTheme() === 'dark';
      const target = self._palette(dark);
      if (!self._disp) {
        self._disp = Object.assign({}, target);
      } else {
        const k = 0.14;
        self._disp.fr = self._smooth(self._disp.fr, target.fr, k);
        self._disp.fg = self._smooth(self._disp.fg, target.fg, k);
        self._disp.fb = self._smooth(self._disp.fb, target.fb, k);
        self._disp.lr = self._smooth(self._disp.lr, target.lr, k);
        self._disp.lg = self._smooth(self._disp.lg, target.lg, k);
        self._disp.lb = self._smooth(self._disp.lb, target.lb, k);
        self._disp.lineBase = self._smooth(self._disp.lineBase, target.lineBase, k);
        self._disp.dotA = self._smooth(self._disp.dotA, target.dotA, k);
      }
      const d = self._disp;
      const lineRgb = `${Math.round(d.lr)},${Math.round(d.lg)},${Math.round(d.lb)}`;
      ctx.clearRect(0, 0, W, H);
      ctx.fillStyle = `rgb(${Math.round(d.fr)},${Math.round(d.fg)},${Math.round(d.fb)})`;
      ctx.fillRect(0, 0, W, H);
      for (let i = 0; i < self._pts.length; i++) {
        const p = self._pts[i];
        p.x += p.vx; p.y += p.vy;
        if (p.x < 0 || p.x > W) p.vx *= -1;
        if (p.y < 0 || p.y > H) p.vy *= -1;
        for (let j = i + 1; j < self._pts.length; j++) {
          const q = self._pts[j];
          const dx = p.x - q.x, dy = p.y - q.y;
          const dist = Math.sqrt(dx * dx + dy * dy);
          if (dist < 85) {
            ctx.beginPath();
            ctx.moveTo(p.x, p.y); ctx.lineTo(q.x, q.y);
            ctx.strokeStyle = `rgba(${lineRgb},${(d.lineBase * (1 - dist / 85)).toFixed(3)})`;
            ctx.lineWidth = 0.65;
            ctx.stroke();
          }
        }
        ctx.beginPath();
        ctx.arc(p.x, p.y, p.r, 0, Math.PI * 2);
        ctx.fillStyle = `rgba(74,106,170,${d.dotA.toFixed(3)})`;
        ctx.fill();
      }
      self._raf = requestAnimationFrame(frame);
    }
    frame();
  },

  restart: function () {
    cancelAnimationFrame(this._raf);
    this._startLoop();
  }
};
