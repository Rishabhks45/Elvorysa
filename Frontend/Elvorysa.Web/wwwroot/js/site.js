window.glowScroll = id => requestAnimationFrame(() => requestAnimationFrame(() => document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' })));

window.glowSelect = (() => {
  const entries = new WeakMap();
  return {
    attach(root, dotnet) {
      if (!root || entries.has(root)) return;
      const pointer = event => { if (!root.contains(event.target) && root.querySelector('.glow-select-menu')) dotnet.invokeMethodAsync('CloseOutside').catch(() => {}); };
      const key = event => { if (['ArrowDown','ArrowUp','Escape'].includes(event.key) || (event.key === 'Enter' && root.querySelector('.glow-select-menu'))) event.preventDefault(); };
      document.addEventListener('pointerdown', pointer);
      root.addEventListener('keydown', key);
      entries.set(root,{pointer,key});
    },
    detach(root) { const entry=entries.get(root); if(!entry)return; document.removeEventListener('pointerdown',entry.pointer);root.removeEventListener('keydown',entry.key);entries.delete(root); }
  };
})();
