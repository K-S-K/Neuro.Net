// Drawing canvas: pointer input (mouse, trackpad, touch, pen), visible ink,
// and a "latest wins" hand-off of the strokes to .NET.
//
// Points are sent in canvas units: (0,0) top-left, (1,1) bottom-right.
// At most one .NET call is in flight; while it runs, newer changes only set a
// flag, and one more call is made with the latest strokes when it finishes.

export function init(canvas, dotnetRef, method) {
    const ctx = canvas.getContext('2d');
    let strokes = [];
    let current = null;
    let frameRequested = false;
    let busy = false;
    let dirty = false;

    function resize() {
        const ratio = window.devicePixelRatio || 1;
        canvas.width = Math.round(canvas.clientWidth * ratio);
        canvas.height = Math.round(canvas.clientHeight * ratio);
        redraw();
    }

    function point(e) {
        const r = canvas.getBoundingClientRect();
        const x = Math.min(1, Math.max(0, (e.clientX - r.left) / r.width));
        const y = Math.min(1, Math.max(0, (e.clientY - r.top) / r.height));
        return [x, y];
    }

    function redraw() {
        const w = canvas.width, h = canvas.height;
        ctx.clearRect(0, 0, w, h);
        ctx.lineCap = 'round';
        ctx.lineJoin = 'round';
        ctx.lineWidth = w * 0.06;
        ctx.strokeStyle = '#111';
        ctx.fillStyle = '#111';

        for (const s of strokes) {
            if (s.length === 1) {
                ctx.beginPath();
                ctx.arc(s[0][0] * w, s[0][1] * h, ctx.lineWidth / 2, 0, Math.PI * 2);
                ctx.fill();
                continue;
            }
            ctx.beginPath();
            ctx.moveTo(s[0][0] * w, s[0][1] * h);
            for (let i = 1; i < s.length; i++) ctx.lineTo(s[i][0] * w, s[i][1] * h);
            ctx.stroke();
        }
    }

    // One update per animation frame at most.
    function changed() {
        redraw();
        if (frameRequested) return;
        frameRequested = true;
        requestAnimationFrame(() => {
            frameRequested = false;
            send();
        });
    }

    async function send() {
        if (busy) { dirty = true; return; }
        busy = true;
        try {
            do {
                dirty = false;
                await dotnetRef.invokeMethodAsync(method, strokes);
            } while (dirty);
        } finally {
            busy = false;
        }
    }

    canvas.addEventListener('pointerdown', e => {
        canvas.setPointerCapture(e.pointerId);
        current = [point(e)];
        strokes.push(current);
        changed();
    });

    canvas.addEventListener('pointermove', e => {
        if (!current) return;
        const p = point(e);
        const last = current[current.length - 1];
        // skip sub-pixel moves: fewer points, same drawing
        if (Math.hypot(p[0] - last[0], p[1] - last[1]) < 0.004) return;
        current.push(p);
        changed();
    });

    const end = () => { current = null; };
    canvas.addEventListener('pointerup', end);
    canvas.addEventListener('pointercancel', end);

    const observer = new ResizeObserver(resize);
    observer.observe(canvas);
    resize();

    return {
        clear() {
            strokes = [];
            current = null;
            changed();
        },
        dispose() {
            observer.disconnect();
        }
    };
}
