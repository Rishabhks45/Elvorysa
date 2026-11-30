// Local-only image decoding; only the final bounded PNG is sent to the API.
window.elvAvatar = (() => {
    const images = new WeakMap();
    const canvas = id => { const el = document.getElementById(id); if (!(el instanceof HTMLCanvasElement)) throw Error("Crop unavailable"); return el; };
    function draw(id, x, y, zoom) {
        const el = canvas(id), image = images.get(el);
        if (!image) throw Error("No image");
        const size = Math.min(image.naturalWidth, image.naturalHeight) / Math.max(1, Math.min(3, zoom / 100));
        const sx = (image.naturalWidth - size) * Math.max(0, Math.min(1, x / 100));
        const sy = (image.naturalHeight - size) * Math.max(0, Math.min(1, y / 100));
        const ctx = el.getContext("2d", {alpha:false}); ctx.fillStyle = "#ffffff"; ctx.fillRect(0,0,el.width,el.height);
        ctx.drawImage(image,sx,sy,size,size,0,0,el.width,el.height);
    }
    async function load(inputId, canvasId) {
        const file = document.getElementById(inputId)?.files?.[0];
        if (!file || file.size > 8 * 1024 * 1024 || !["image/png","image/jpeg","image/webp"].includes(file.type)) throw Error("Unsupported image");
        await decode(file, canvasId);
    }
    async function loadBytes(canvasId, bytes) {
        if (!(bytes instanceof Uint8Array) || bytes.length > 8 * 1024 * 1024) throw Error("Invalid image");
        await decode(new Blob([bytes]), canvasId);
    }
    async function decode(file, canvasId) {
        const url = URL.createObjectURL(file);
        try {
            const image = new Image(); image.src = url; await image.decode();
            if (!image.naturalWidth || !image.naturalHeight || image.naturalWidth * image.naturalHeight > 40000000) throw Error("Image dimensions too large");
            images.set(canvas(canvasId),image); draw(canvasId,50,50,100);
        } finally { URL.revokeObjectURL(url); }
    }
    function png(id) { const el = canvas(id); if (!images.has(el)) throw Error("No crop"); return el.toDataURL("image/png").split(",")[1]; }
    function clear(id,inputId) { const el = document.getElementById(id); if (el) images.delete(el); const input = document.getElementById(inputId); if(input) input.value = ""; }
    return {load,loadBytes,draw,png,clear};
})();
