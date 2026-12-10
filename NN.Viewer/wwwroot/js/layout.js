// Reports the space available to the network view, so the SVG can fill
// the full panel width and exactly the window height.
//   width    – width of the view element (px)
//   height   – the tallest view that keeps the whole panel (border, header, controls, padding)
//              plus the page margin below it inside the window (px)
//   reserved – how far the LUT sliders reach into the top row of the view (px from its left edge), 0 if they don't
export function observe(view, dotnetRef, method, gapRem) {
    let last = "";

    const send = () => {
        const rem = parseFloat(getComputedStyle(document.documentElement).fontSize) || 16;
        const box = view.getBoundingClientRect();
        const lut = view.closest(".network-body")?.querySelector(".lut");

        let reserved = 0;
        if (lut) {
            const r = lut.getBoundingClientRect();
            if (r.bottom > box.top + 1 && r.top < box.bottom)       // the sliders sit beside the view's top row
                reserved = Math.max(0, r.right - box.left);
        }

        const width = Math.round(view.clientWidth);
        // Everything in the panel above and below the view does not depend on the view's height,
        // so measure it and give the view the rest of the window.
        const panel = view.closest(".panel") ?? view;
        const p = panel.getBoundingClientRect();
        const above = box.top - p.top;                  // panel border, padding, heading, controls
        const below = p.bottom - box.bottom;            // panel padding and border
        const pageBelow = panel.parentElement
            ? parseFloat(getComputedStyle(panel.parentElement).paddingBottom) || 0
            : 0;                                        // page margin under the panel
        const gap = gapRem * rem;                       // free space above the panel's top border
        const height = Math.max(240, Math.floor(window.innerHeight - above - below - pageBelow - gap));
        const key = `${width}|${height}|${Math.round(reserved)}`;
        if (key === last || width === 0) return;                   // nothing changed: no re-render
        last = key;
        dotnetRef.invokeMethodAsync(method, width, height, Math.round(reserved));
    };

    const observer = new ResizeObserver(send);
    observer.observe(view);
    window.addEventListener("resize", send);
    send();

    return {
        dispose() {
            observer.disconnect();
            window.removeEventListener("resize", send);
        }
    };
}
