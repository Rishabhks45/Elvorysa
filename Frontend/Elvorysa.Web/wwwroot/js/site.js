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

window.elvorysaUploadAvatar = async function(input) {
  const file = input?.files?.[0];
  try {
    if (!file || file.size > 5 * 1024 * 1024 || !['image/jpeg','image/png','image/webp'].includes(file.type))
      return {status:400,body:'Choose a JPG, PNG or WebP image up to 5 MB.'};
    const bitmap = await createImageBitmap(file);
    let blob;
    try {
      if (!bitmap.width || !bitmap.height || bitmap.width * bitmap.height > 40000000)
        return {status:400,body:'Image dimensions are too large.'};
      const canvas = document.createElement('canvas');
      canvas.width = canvas.height = 384;
      const ctx = canvas.getContext('2d', {alpha:false});
      ctx.fillStyle = '#ffffff'; ctx.fillRect(0,0,384,384);
      const side = Math.min(bitmap.width,bitmap.height);
      ctx.drawImage(bitmap,(bitmap.width-side)/2,(bitmap.height-side)/2,side,side,0,0,384,384);
      blob = await new Promise(resolve => canvas.toBlob(resolve,'image/png'));
    } finally { bitmap.close(); }
    if (!blob || blob.size > 1024 * 1024) return {status:400,body:'Unable to prepare profile photo.'};
    const encoded=await new Promise((resolve,reject)=>{const reader=new FileReader();reader.onload=()=>resolve(reader.result.split(',')[1]);reader.onerror=reject;reader.readAsDataURL(blob);});
    const result=await elvorysaFetch('PUT','backend/customer/account/avatar',JSON.stringify({png:encoded}));
    if(result.status>=200&&result.status<300)return {status:result.status,body:''};
    let message='Photo upload failed.';
    try {message=JSON.parse(result.body).message||message;} catch {}
    return {status:result.status,body:message};
  } catch {return {status:400,body:'Unable to read this image.'};}
  finally {if(input)input.value='';}
};
