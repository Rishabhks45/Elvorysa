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

// Native modal: editing stays local until the user explicitly saves.
function elvorysaCropAvatar(bitmap) {
  return new Promise((resolve,reject)=>{
    const dialog=document.createElement('dialog');
    dialog.className='elv-avatar-crop-dialog';
    dialog.setAttribute('aria-label','Crop profile photo');
    dialog.innerHTML=`<div class="elv-crop-head"><div><h2>Crop profile photo</h2><p>Move and zoom the image to fit the circle.</p></div><button type="button" class="elv-crop-close" aria-label="Cancel crop">×</button></div>
      <div class="elv-crop-grid"><div class="elv-crop-stage"><canvas width="384" height="384" tabindex="0" aria-label="Drag photo or use arrow keys to reposition"></canvas></div><div class="elv-crop-side"><span>Profile preview</span><canvas class="elv-crop-preview" width="112" height="112" aria-hidden="true"></canvas><small>The circular area will be visible on your profile.</small></div></div>
      <label class="elv-crop-zoom">Zoom <output>100%</output><input aria-label="Zoom photo" type="range" min="1" max="4" step=".01" value="1"></label>
      <div class="elv-crop-foot"><button type="button" class="outline-btn elv-crop-reset">Reset</button><div><button type="button" class="outline-btn elv-crop-cancel">Cancel</button><button type="button" class="black-btn elv-crop-save">Crop &amp; save</button></div></div>`;
    document.body.appendChild(dialog);
    const canvas=dialog.querySelector('.elv-crop-stage canvas');
    const ctx=canvas.getContext('2d',{alpha:false});
    const preview=dialog.querySelector('.elv-crop-preview');
    const pctx=preview.getContext('2d',{alpha:false});
    const slider=dialog.querySelector('input');
    const output=dialog.querySelector('output');
    const save=dialog.querySelector('.elv-crop-save');
    let zoom=1,cx=bitmap.width/2,cy=bitmap.height/2,drag=null,saving=false,settled=false;
    const cropSide=()=>Math.min(bitmap.width,bitmap.height)/zoom;
    const clamp=()=>{const half=cropSide()/2;cx=Math.max(half,Math.min(bitmap.width-half,cx));cy=Math.max(half,Math.min(bitmap.height-half,cy));};
    const draw=()=>{
      clamp();const side=cropSide();
      ctx.fillStyle='#fff';ctx.fillRect(0,0,384,384);
      ctx.drawImage(bitmap,cx-side/2,cy-side/2,side,side,0,0,384,384);
      pctx.drawImage(canvas,0,0,112,112);
      output.textContent=Math.round(zoom*100)+'%';
    };
    const finish=(value,error)=>{if(settled)return;settled=true;dialog.close();dialog.remove();if(error)reject(error);else resolve(value);};
    slider.addEventListener('input',()=>{zoom=Number(slider.value);draw();});
    canvas.addEventListener('pointerdown',e=>{if(saving||drag!==null)return;drag={id:e.pointerId,x:e.clientX,y:e.clientY};canvas.setPointerCapture(e.pointerId);});
    canvas.addEventListener('pointermove',e=>{if(!drag||e.pointerId!==drag.id)return;const scale=cropSide()/canvas.getBoundingClientRect().width;cx-=(e.clientX-drag.x)*scale;cy-=(e.clientY-drag.y)*scale;drag.x=e.clientX;drag.y=e.clientY;draw();});
    const endDrag=e=>{if(drag?.id===e.pointerId)drag=null;};
    canvas.addEventListener('pointerup',endDrag);canvas.addEventListener('pointercancel',endDrag);canvas.addEventListener('lostpointercapture',endDrag);
    canvas.addEventListener('keydown',e=>{const delta=cropSide()/30;const moves={ArrowLeft:[delta,0],ArrowRight:[-delta,0],ArrowUp:[0,delta],ArrowDown:[0,-delta]};if(!moves[e.key])return;e.preventDefault();cx+=moves[e.key][0];cy+=moves[e.key][1];draw();});
    dialog.querySelector('.elv-crop-reset').onclick=()=>{zoom=1;slider.value='1';cx=bitmap.width/2;cy=bitmap.height/2;draw();};
    dialog.querySelector('.elv-crop-close').onclick=dialog.querySelector('.elv-crop-cancel').onclick=()=>{if(!saving)finish(null);};
    dialog.addEventListener('cancel',e=>{e.preventDefault();if(!saving)finish(null);});
    save.onclick=()=>{if(saving)return;saving=true;save.disabled=true;canvas.toBlob(blob=>blob?finish(blob):finish(null,new Error('Unable to crop image.')),'image/png');};
    try{draw();dialog.showModal();slider.focus();}catch(error){finish(null,error);}
  });
}
window.elvorysaUploadAvatar = async function(input) {
  const file=input?.files?.[0];
  try {
    if(!file||file.size>5*1024*1024||!['image/jpeg','image/png','image/webp'].includes(file.type))
      return {status:400,body:'Choose a JPG, PNG or WebP image up to 5 MB.'};
    const bitmap=await createImageBitmap(file);
    let blob;
    try {
      if(!bitmap.width||!bitmap.height||bitmap.width*bitmap.height>40000000)return {status:400,body:'Image dimensions are too large.'};
      blob=await elvorysaCropAvatar(bitmap);
    } finally {bitmap.close();}
    if(!blob)return {status:0,body:''};
    if(blob.size>1024*1024)return {status:400,body:'Unable to prepare profile photo.'};
    const encoded=await new Promise((resolve,reject)=>{const reader=new FileReader();reader.onload=()=>resolve(reader.result.split(',')[1]);reader.onerror=reject;reader.readAsDataURL(blob);});
    const result=await elvorysaFetch('PUT','backend/customer/account/avatar',JSON.stringify({png:encoded}));
    if(result.status>=200&&result.status<300)return {status:result.status,body:''};
    let message='Photo upload failed.';try{message=JSON.parse(result.body).message||message;}catch{}
    return {status:result.status,body:message};
  }catch{return {status:400,body:'Unable to read or crop this image.'};}
  finally{if(input)input.value='';}
};

// Native details gives touch and keyboard support; desktop pointer hover opens the
// same disclosure. Keep it open while moving from the trigger into its popup.
(() => {
  const selector='details.elv-header-disclosure';
  const closeOthers=keep=>document.querySelectorAll(selector+'[open]').forEach(d=>{if(d!==keep)d.open=false;});
  const position=d=>{
    if(!d.classList.contains('elv-category-disclosure'))return;
    const nav=d.closest('.elv-category-nav');
    const summary=d.querySelector('summary');
    if(!nav||!summary)return;
    const navRect=nav.getBoundingClientRect();
    const summaryRect=summary.getBoundingClientRect();
    d.style.setProperty('--elv-popup-top',(summaryRect.bottom-navRect.top)+'px');
    const popup=d.querySelector('.elv-category-popup');
    if(popup&&d.open){
      d.style.setProperty('--elv-popup-left','0px');
      const maxLeft=Math.max(0,navRect.width-popup.getBoundingClientRect().width);
      const left=Math.max(0,Math.min(summaryRect.left-navRect.left,maxLeft));
      d.style.setProperty('--elv-popup-left',left+'px');
    }
  };
  document.addEventListener('toggle',e=>{const d=e.target;if(d.matches?.(selector)&&d.open){closeOthers(d);position(d);}},true);
  window.addEventListener('resize',()=>document.querySelectorAll(selector+'[open]').forEach(position));
  document.addEventListener('pointerover',e=>{
    if(e.pointerType!=='mouse'||!matchMedia('(hover: hover)').matches)return;
    const d=e.target.closest?.(selector);
    if(d&&!d.contains(e.relatedTarget)){closeOthers(d);d.open=true;position(d);}
  });
  document.addEventListener('pointerout',e=>{
    if(e.pointerType!=='mouse'||!matchMedia('(hover: hover)').matches)return;
    const d=e.target.closest?.(selector);
    if(d&&!d.contains(e.relatedTarget)&&!d.querySelector('.elv-header-popup')?.contains(document.activeElement))d.open=false;
  });
  document.addEventListener('click',e=>{
    const d=e.target.closest?.(selector);
    if(!d){closeOthers(null);return;}
    if(e.target.closest('a')){d.open=false;return;}
    if(e.target.closest('summary')){closeOthers(d);position(d);if(e.pointerType==='mouse'&&d.open&&matchMedia('(hover: hover)').matches)e.preventDefault();}
  });
  document.addEventListener('focusin',e=>{const d=e.target.closest?.(selector);closeOthers(d||null);});
  document.addEventListener('keydown',e=>{
    if(e.key==='Escape'){const d=document.activeElement?.closest?.(selector+'[open]');closeOthers(null);if(d){d.querySelector('summary')?.focus();e.preventDefault();}}
  });
})();

window.elvorysaProductPreview=(dialog,open)=>{if(!dialog)return;if(open&&!dialog.open)dialog.showModal();else if(!open&&dialog.open)dialog.close();};


// Download a private PDF received via the authenticated UI API. No public file URL.
window.elvorysaDownloadInvoice = function (name, base64) {
    if (!/^[A-Z0-9-]{1,40}\.pdf$/i.test(name) || typeof base64 !== "string" || base64.length > 14000000)
        throw new Error("Invalid invoice download.");
    const raw = atob(base64);
    if (!raw.startsWith("%PDF-")) throw new Error("Invalid PDF response.");
    const bytes = Uint8Array.from(raw, c => c.charCodeAt(0));
    const url = URL.createObjectURL(new Blob([bytes], { type: "application/pdf" }));
    const a = document.createElement("a");
    a.href = url;
    a.download = name;
    document.body.appendChild(a);
    a.click();
    a.remove();
    setTimeout(() => URL.revokeObjectURL(url), 30000);
};

// Preserve native lazy loading and provide a same-origin fallback for failed catalog images.
(() => {
  const selector = 'img[data-elv-progressive]';
  const fallback = '/images/brand/elvorysa-icon.svg';
  const settle = image => {
    if (!image.matches?.(selector) || !image.complete) return;
    if (image.naturalWidth > 0) { image.dataset.elvImageState = image.getAttribute('src') === fallback ? 'error' : 'ready'; return; }
    if (image.getAttribute('src') !== fallback) { image.dataset.elvImageState = 'error'; image.setAttribute('src', fallback); }
  };
  document.addEventListener('load', e => { if(e.target instanceof HTMLImageElement) settle(e.target); }, true);
  document.addEventListener('error', e => { if(e.target instanceof HTMLImageElement) settle(e.target); }, true);
  document.querySelectorAll(selector).forEach(settle);
})();

// Track actual homepage image loads, including CMS streaming and interactive renders.
(() => {
  const selector = '.elv-home img[data-elv-home-image], .elv-home img[data-elv-progressive]';
  const update = image => {
    if (!image.matches?.(selector)) return;
    image.dataset.elvHomeState = !image.complete ? 'loading' : image.naturalWidth > 0 ? 'ready' : 'error';
  };
  const scan = root => {
    if (!(root instanceof Element)) return;
    update(root);
    root.querySelectorAll(selector).forEach(update);
  };
  document.addEventListener('load', e => { if(e.target instanceof HTMLImageElement) update(e.target); }, true);
  document.addEventListener('error', e => { if(e.target instanceof HTMLImageElement) update(e.target); }, true);
  document.querySelectorAll(selector).forEach(update);
  new MutationObserver(records => {
    for (const record of records) {
      if (record.type === 'attributes') {
        const target = record.target;
        if (target instanceof HTMLImageElement) update(target);
        else if (target instanceof HTMLSourceElement) {
          const image = target.parentElement?.querySelector('img');
          if (image) update(image);
        }
      } else {
        record.addedNodes.forEach(scan);
      }
    }
  }).observe(document.body, {subtree:true, childList:true, attributes:true, attributeFilter:['src','srcset']});
})();

window.elvorysaCustomerSignIn = {
  show(dialog) {
    if (!(dialog instanceof HTMLDialogElement)) return;
    if (!dialog.dataset.closeHandler) {
      dialog.dataset.closeHandler = 'true';
      dialog.addEventListener('cancel', event => {
        event.preventDefault();
        dialog.querySelector('[data-login-dismiss]')?.click();
      });
    }
    if (!dialog.open) dialog.showModal();
  },
  close(dialog) {
    if (dialog instanceof HTMLDialogElement && dialog.open) dialog.close();
  }
};
