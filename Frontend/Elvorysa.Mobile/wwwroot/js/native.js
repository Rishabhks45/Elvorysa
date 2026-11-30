window.elvNative = (() => {
    let reference, start, last = 0;
    const begin = e => {
        if (e.touches.length !== 1 || window.scrollY > 2 ||
            e.target.closest("input,select,textarea,button,[role=dialog]") ||
            !e.target.closest("main.content")) { start = null; return; }
        const t = e.touches[0]; start = {x:t.clientX,y:t.clientY};
    };
    const end = e => {
        if (!start || !e.changedTouches.length) return;
        const t = e.changedTouches[0], dy=t.clientY-start.y, dx=Math.abs(t.clientX-start.x);
        start = null;
        if (dy > 100 && dy > dx*1.5 && window.scrollY < 3 && Date.now()-last > 1500) {
            last = Date.now(); reference?.invokeMethodAsync("PullRefresh").catch(()=>{});
        }
    };
    const cancel = () => { start = null; };
    function detach() {
        document.removeEventListener("touchstart",begin);
        document.removeEventListener("touchend",end);
        document.removeEventListener("touchcancel",cancel);
        reference = null; start = null;
    }
    function attach(ref) {
        detach(); reference = ref;
        document.addEventListener("touchstart",begin,{passive:true});
        document.addEventListener("touchend",end,{passive:true});
        document.addEventListener("touchcancel",cancel,{passive:true});
    }
    return {attach,detach};
})();
