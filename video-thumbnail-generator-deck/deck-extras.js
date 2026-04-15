/* Per-deck extras for the Video Thumbnail Generator deck.
 * Leaves script.js (the runtime) untouched.
 *
 * Responsibilities:
 *   1. Populate the 10x10 sprite grid on slide 9 with distinct pseudo-frame cells.
 *   2. Drive the interactive player demo on slide 11 — mouse/drag on the seek
 *      bar maps to a VTT cue, showing the xywh and a visual tile swap.
 */

(function () {
  'use strict';

  // ---------------------------------------------------------------------------
  // 1. Build the sprite grid (slide 9)
  // ---------------------------------------------------------------------------
  const spriteGrid = document.getElementById('sprite-grid');
  if (spriteGrid && !spriteGrid.childElementCount) {
    // Palette cycled through so adjacent cells look different but the sheet
    // reads as one unified object.
    const hues = [240, 250, 260, 200, 180, 300, 320, 280, 220, 260];
    for (let r = 0; r < 10; r++) {
      for (let c = 0; c < 10; c++) {
        const cell = document.createElement('div');
        cell.className = 'sprite-cell';
        const h1 = (hues[(r + c) % hues.length] + c * 6) % 360;
        const h2 = (h1 + 40) % 360;
        const l1 = 42 + ((r * 3) % 18);
        const l2 = 28 + ((c * 3) % 16);
        cell.style.background = `linear-gradient(135deg, hsl(${h1}, 65%, ${l1}%), hsl(${h2}, 70%, ${l2}%))`;
        // Light inner highlight mimicking a frame subject
        cell.style.boxShadow = `inset 0 0 6px rgba(255,255,255,0.12)`;
        spriteGrid.appendChild(cell);
      }
    }
  }

  // ---------------------------------------------------------------------------
  // 2. Interactive player demo (slide 11)
  // ---------------------------------------------------------------------------
  const bar      = document.getElementById('demo-bar');
  const handle   = document.getElementById('demo-handle');
  const played   = document.getElementById('demo-played');
  const preview  = document.getElementById('demo-preview');
  const thumb    = document.getElementById('demo-thumb');
  const timeEl   = document.getElementById('demo-time');
  const idxEl    = document.getElementById('readout-idx');
  const xywhEl   = document.getElementById('readout-xywh');

  if (bar && handle && thumb) {
    const DURATION_SEC = 200;       // 03:20
    const INTERVAL_SEC = 2;         // one cue every 2s
    const CUE_COUNT    = Math.min(100, Math.floor(DURATION_SEC / INTERVAL_SEC));
    const COLS = 10;
    const TILE_W = 160;
    const TILE_H = 90;

    // Same hue palette as the sprite grid builder — keeps the demo visually
    // consistent with slide 9.
    const hues = [240, 250, 260, 200, 180, 300, 320, 280, 220, 260];
    function paintTile(idx) {
      const r = Math.floor(idx / COLS);
      const c = idx % COLS;
      const h1 = (hues[(r + c) % hues.length] + c * 6) % 360;
      const h2 = (h1 + 40) % 360;
      const l1 = 48 + ((r * 3) % 18);
      const l2 = 34 + ((c * 3) % 16);
      thumb.style.background = `linear-gradient(135deg, hsl(${h1}, 68%, ${l1}%), hsl(${h2}, 72%, ${l2}%))`;
    }

    function fmt(sec) {
      const m = Math.floor(sec / 60);
      const s = Math.floor(sec % 60);
      return `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
    }

    function update(pct) {
      pct = Math.max(0, Math.min(1, pct));

      // Position handle & played range.
      played.style.width = `${pct * 100}%`;
      handle.style.left  = `${pct * 100}%`;

      // Position preview tooltip above the bar, clamped inside the video area.
      const clamped = Math.max(0.08, Math.min(0.92, pct));
      preview.style.left = `${clamped * 100}%`;

      // Find cue index & xywh.
      const t        = pct * DURATION_SEC;
      const cueIdx   = Math.min(CUE_COUNT - 1, Math.floor(t / INTERVAL_SEC));
      const col      = cueIdx % COLS;
      const row      = Math.floor(cueIdx / COLS);
      const x        = col * TILE_W;
      const y        = row * TILE_H;

      paintTile(cueIdx);
      timeEl.textContent  = fmt(cueIdx * INTERVAL_SEC);
      idxEl.textContent   = String(cueIdx);
      xywhEl.textContent  = `${x}, ${y}, ${TILE_W}, ${TILE_H}`;
    }

    function pctFromEvent(e) {
      const rect = bar.getBoundingClientRect();
      const x = (e.touches ? e.touches[0].clientX : e.clientX) - rect.left;
      return x / rect.width;
    }

    let dragging = false;
    bar.addEventListener('mousemove', (e) => update(pctFromEvent(e)));
    bar.addEventListener('mousedown', (e) => { dragging = true; update(pctFromEvent(e)); });
    window.addEventListener('mousemove', (e) => { if (dragging) update(pctFromEvent(e)); });
    window.addEventListener('mouseup',   ()  => { dragging = false; });

    bar.addEventListener('touchstart', (e) => { dragging = true; update(pctFromEvent(e)); }, { passive: true });
    bar.addEventListener('touchmove',  (e) => { if (dragging) update(pctFromEvent(e)); },    { passive: true });
    window.addEventListener('touchend', () => { dragging = false; });

    // Seed the demo at ~10 %.
    update(0.1);
  }
})();
