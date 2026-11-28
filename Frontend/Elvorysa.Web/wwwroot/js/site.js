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

async function elvorysaFetch(method, path, body) {
  const response = await fetch('/ui-api/' + path, {
    method, credentials: 'same-origin', cache: 'no-store', redirect: 'error',
    headers: { 'X-Elvorysa-UI': '1', ...(body == null ? {} : {'Content-Type':'application/json'}) },
    ...(body == null ? {} : {body})
  });
  return {status: response.status, body: await response.text()};
}

const elvorysaMasterReads = new Map();
window.elvorysaApi = async (method, path, body) => {
  if (method === 'GET' && (path === 'backend/categories' || path === 'backend/brands')) {
    const previous = elvorysaMasterReads.get(path);
    if (previous && previous.expires > Date.now()) return previous.promise;
    const entry = {expires: Infinity, promise: null};
    entry.promise = elvorysaFetch(method, path, body).then(result => {
      if (result.status >= 200 && result.status < 300) entry.expires = Date.now() + 30000;
      else if (elvorysaMasterReads.get(path) === entry) elvorysaMasterReads.delete(path);
      return result;
    }).catch(error => {
      if (elvorysaMasterReads.get(path) === entry) elvorysaMasterReads.delete(path);
      throw error;
    });
    elvorysaMasterReads.set(path, entry);
    return entry.promise;
  }
  const result = await elvorysaFetch(method, path, body);
  if (method !== 'GET' && path.startsWith('backend/admin/catalog/') && result.status >= 200 && result.status < 300)
    elvorysaMasterReads.clear();
  return result;
};

let elvorysaRazorpayLoading;
window.elvorysaOpenRazorpay = async function(session) {
  if (!window.Razorpay) {
    elvorysaRazorpayLoading ??= new Promise((resolve,reject)=>{
      const script=document.createElement('script');
      script.src='https://checkout.razorpay.com/v1/checkout.js';
      script.onload=resolve;
      script.onerror=()=>{elvorysaRazorpayLoading=undefined;script.remove();reject(new Error('Checkout unavailable'));};
      document.head.appendChild(script);
    });
    await elvorysaRazorpayLoading;
  }
  return new Promise((resolve,reject)=>{
    let done=false;
    const finish=value=>{if(!done){done=true;resolve(value);}};
    try {
      const checkout=new window.Razorpay({
        key:session.keyId,order_id:session.gatewayOrderId,amount:session.amountMinor,
        currency:session.currency,name:'ELVORYSA',
        handler:r=>finish({completed:true,razorpayOrderId:r.razorpay_order_id,razorpayPaymentId:r.razorpay_payment_id,razorpaySignature:r.razorpay_signature}),
        modal:{ondismiss:()=>finish({completed:false})}
      });
      checkout.open();
    } catch(e){reject(new Error('Unable to open payment checkout'));}
  });
};
