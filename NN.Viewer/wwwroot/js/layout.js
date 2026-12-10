// Reports the space available to the network view, so the SVG can fill
// the full panel width and exactly the window height.
//   width    – width of the view element (px)
//   height   – window height minus the room taken by the panel header and first controls row (px)
//   reserved – how far the LUT sliders reach into the top row of the view (px from its left edge), 0 if they don't
export function observe(view, dotnetRef, method, headerRem) {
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
        const height = Math.max(240, Math.round(window.innerHeight - headerRem * rem));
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
