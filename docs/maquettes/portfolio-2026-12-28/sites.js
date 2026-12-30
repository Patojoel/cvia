/* Les six modèles : une fonction par modèle, puis le moteur d'animation. */
const pic=(k,o='')=>{const[w,h,shot]=DIM[k];return `<span class="pic ${w/h>1.15?'land':'port'} ${shot?'shot':''}" style="--ar:${w}/${h};--n:${(w/h).toFixed(3)}" ${o}><img src="img/${k}.jpg" alt="" width="${w}" height="${h}" loading="lazy" draggable="false"></span>`};
const letters=s=>`<span class="ltr" aria-label="${s}">${[...s].map((c,i)=>`<i aria-hidden="true" style="--i:${i}">${c}</i>`).join('')}</span>`;
const words=s=>s.split(' ').map((w,i)=>`<i style="--i:${i}">${w} </i>`).join('');
const lines=s=>s.split(' ').reduce((a,w)=>{const l=a[a.length-1];(l+w).length>22?a.push(w):a[a.length-1]=(l+' '+w).trim();return a},['']).map((l,i)=>`<span class="ln"><i style="--i:${i}">${l}</i></span>`).join('');
const face_=d=>`<span class="face">${FACE[d.id]()}</span>`;
const meta=p=>[p.role,p.place,p.y].filter(Boolean).join(' · ');
const menu=d=>`<nav class="menu"><b>${d.first} ${d.last}</b><span><a data-go="real">Réalisations</a><a data-go="about">À propos</a><a data-go="ct">Contact</a></span></nav>`;
const contact=(d,t='On en parle ?')=>`<section class="ct" data-s="ct" data-ed="contact"><h2 data-r>${t}</h2><p data-r><a class="btn">${d.tel}</a><a class="lnk">${d.mail}</a></p><small>${d.first} ${d.last}, ${d.city}</small></section>`;
const path=d=>`<ul class="path">${d.exp.map((e,i)=>`<li data-r style="--i:${i}"><b>${e[0]}</b><span>${e[1]}</span><span>${e[2]}</span></li>`).join('')}</ul>`;
const none=`<button class="none" data-a="add">Ajouter ma première réalisation</button>`;
const SITE={
kiosque:d=>`<header class="hero" data-ed="accueil">${menu(d)}<h1>${letters(d.first)}${letters(d.last)}</h1><div class="sub"><p data-r>${d.headline}</p><a class="btn" data-r data-go="ct">Me contacter</a></div></header>
 <div class="band" aria-hidden="true"><div>${[0,1].map(()=>d.skills.map(s=>`<span>${s}</span>`).join('')).join('')}</div></div>
 <section class="real" data-s="real">${d.projects.map((p,i)=>`<article class="card c${i%4}" style="--k:${i}" data-p data-open="${p.id}"><div><h3>${p.t}</h3><p class="m">${meta(p)}</p><p class="ds">${p.desc}</p><a class="btn">Voir le projet</a></div>${pic(p.imgs[0])}</article>`).join('')||none}</section>
 <section class="about" data-s="about" data-ed="textes"><p class="say" data-p>${words(d.intro)}</p>${path(d)}</section>${contact(d)}`,
mosaique:d=>`${menu(d)}<div class="grid" data-s="real">
 <div class="t me" data-r data-ed="accueil"><div><p>Bonjour, je suis</p><h1>${d.first} ${d.last}</h1><p>${d.headline}</p></div>${face_(d)}</div>
 <div class="t job" data-r style="--i:1"><p>Mon métier</p><h2>${d.job}</h2></div>
 <div class="t num" data-r style="--i:2"><b data-n="${d.years}">${d.years}</b><p>ans de métier</p></div>
 <div class="t clock" data-r style="--i:3"><svg viewBox="0 0 60 60" aria-hidden="true"><circle cx="30" cy="30" r="27"/><path class="h" d="M30 30V17"/><path class="mn" d="M30 30V10"/></svg><p>${d.city}</p></div>
 ${d.projects.map((p,i)=>`<article class="t p p${i}" data-r style="--i:${i%3}" data-open="${p.id}">${pic(p.imgs[0])}<div><h3>${p.t}</h3><p>${p.role}, ${p.y}</p></div></article>`).join('')||`<div class="t p p0">${none}</div>`}
 <div class="t ab" data-r data-s="about" data-ed="textes"><h2>À propos</h2><p>${d.intro}</p></div>
 <div class="t sk" data-r style="--i:1"><h2>Ce que je sais faire</h2><p>${d.skills.map((s,i)=>`<span style="--i:${i}">${s}</span>`).join('')}</p></div>
 <div class="t pa" data-r><h2>Parcours</h2>${path(d)}</div>
 <div class="t cta" data-r data-s="ct" data-ed="contact"><h2>Un projet ? Écrivez-moi.</h2><a class="btn">${d.tel}</a><a class="lnk">${d.mail}</a></div></div>`,
defile:d=>`<header class="hero" data-ed="accueil">${menu(d)}<div class="spl"><div><p class="who" data-r>${d.first} ${d.last}, ${d.job.toLowerCase()}</p><h1>${lines(d.headline)}</h1><a class="btn" data-r data-go="real">Voir les réalisations</a></div><div class="port-w" data-r><div>${face_(d)}</div></div></div></header>
 <section class="real" data-s="real"><div class="hd"><h2 data-r>Réalisations</h2><span class="ar"><button aria-label="Précédente" data-sl="-1"><svg viewBox="0 0 24 24"><path d="M15 5l-7 7 7 7"/></svg></button><button aria-label="Suivante" data-sl="1"><svg viewBox="0 0 24 24"><path d="M9 5l7 7-7 7"/></svg></button></span></div>
 ${d.projects.length?`<div class="rail">${d.projects.map(p=>`<article data-open="${p.id}" class="${DIM[p.imgs[0]][0]>DIM[p.imgs[0]][1]?'w':''}">${pic(p.imgs[0])}<h3>${p.t}</h3><p>${meta(p)}</p></article>`).join('')}</div><div class="prog"><i></i></div>`:none}</section>
 <section class="about" data-s="about" data-ed="textes"><h2 data-r>${d.intro}</h2>${path(d)}<p class="sk">${d.skills.map(s=>`<span data-r>${s}</span>`).join('')}</p></section>${contact(d,'Écrivons la suite.')}`,
sommaire:d=>`<header class="hero" data-ed="accueil">${menu(d)}<h1>${lines(d.headline)}</h1><p data-r>${d.job}, ${d.city}</p></header>
 <section class="real" data-s="real">${d.projects.length?`<div class="list">${d.projects.map((p,i)=>`<article class="row ${i?'':'on'}" data-row="${i}" data-r style="--i:${i}"><button><h3>${p.t}</h3><span>${p.role}</span><span>${p.y}</span></button><div class="fold"><div>${pic(p.imgs[0])}<p>${p.desc}</p><a class="lnk" data-open="${p.id}">Voir le projet</a></div></div></article>`).join('')}</div><div class="show">${d.projects.map((p,i)=>`<div class="${i?'':'on'}" data-open="${p.id}">${pic(p.imgs[0])}</div>`).join('')}</div>`:none}</section>
 <section class="about" data-s="about" data-ed="textes"><h2>À propos</h2><div><p data-r class="lead">${d.intro}</p>${path(d)}<p class="sk" data-r>${d.skills.join(', ')}.</p></div></section>${contact(d,'Prenons rendez-vous.')}`,
studio:d=>`<header class="hero" data-ed="accueil">${menu(d)}<h1>${lines(d.headline)}</h1><div class="by" data-r>${face_(d)}<p><b>${d.first} ${d.last}</b>${d.job}, ${d.city}</p></div></header>
 <section class="real" data-s="real">${d.projects.map(p=>`<article data-open="${p.id}"><div class="grow" data-p>${pic(p.imgs[0])}</div><div class="cap"><h3 data-r>${p.t}</h3><p data-r>${p.desc}</p><p class="m" data-r>${meta(p)}</p></div></article>`).join('')||none}</section>
 <section class="about" data-s="about" data-ed="textes"><p class="lead" data-r>${d.intro}</p><div class="big">${d.skills.map(s=>`<h2 data-p>${s}</h2>`).join('')}</div>${path(d)}</section>${contact(d,'Travaillons ensemble.')}`,
fil:d=>`<div class="two"><aside data-ed="accueil"><div>${face_(d)}<h1>${d.first} ${d.last}</h1><h2>${d.job}</h2><p>${d.headline}</p></div><nav>${[['about','À propos'],['path','Parcours'],['real','Réalisations'],['ct','Contact']].map(([a,b],i)=>`<a data-go="${a}" class="${i?'':'on'}"><i></i>${b}</a>`).join('')}</nav></aside>
 <main><section data-s="about" data-ed="textes"><p class="lead" data-r>${d.intro}</p><p class="sk">${d.skills.map((s,i)=>`<span data-r style="--i:${i}">${s}</span>`).join('')}</p></section>
 <section data-s="path"><h2 class="sh">Parcours</h2><div class="line" data-p>${path(d)}</div></section>
 <section data-s="real" class="real"><h2 class="sh">Réalisations</h2>${d.projects.map(p=>`<article data-open="${p.id}" data-r>${pic(p.imgs[0])}<div><h3>${p.t}</h3><p class="m">${meta(p)}</p><p>${p.desc}</p></div></article>`).join('')||none}</section>${contact(d,'Me joindre')}</main></div>`};
const vars=p=>{const c=PAL[p];return `--bg:${c.bg};--ink:${c.ink};--field:${c.field};--on:${c.on};--acc:${c.acc};--onacc:${c.onacc};--tint:${c.tint}`};
const siteHtml=(d,t,p)=>`<div class="site ${t}" style="${vars(p||TPL.find(x=>x.id===t).pal)}"><div class="in">${SITE[t](d)}</div></div>`;
const detail=(d,id)=>{const p=d.projects.find(x=>x.id===id);return `<div class="dt" role="dialog" aria-label="${p.t}"><button class="x" data-x><svg viewBox="0 0 24 24"><path d="M15 5l-7 7 7 7"/></svg>Toutes les réalisations</button><div class="dh"><h2>${p.t}</h2><p>${meta(p)}</p><p class="ds">${p.desc}</p></div><div class="di">${p.imgs.map(k=>pic(k)).join('')}</div></div>`};

const calm=matchMedia('(prefers-reduced-motion: reduce)');
/* Fait vivre un site dans son conteneur de défilement. */
function play(sc,d,{still=false,auto=false}={}){
 const root=sc.querySelector('.site');if(!root)return;
 const off=calm.matches||still;let gone=false;
 if(!off)root.classList.add('live');
 const io=new IntersectionObserver(es=>es.forEach(e=>{if(e.isIntersecting){e.target.classList.add('seen');const n=e.target.querySelector('[data-n]');if(n&&!off)count(n);io.unobserve(e.target)}}),{root:sc,threshold:.12});
 root.querySelectorAll('[data-r],h1').forEach(e=>io.observe(e));
 const ps=[...root.querySelectorAll('[data-p]')],secs=[...root.querySelectorAll('aside nav a')];let q=0;
 const tick=()=>{q=0;const b=sc.getBoundingClientRect();for(const e of ps){const r=e.getBoundingClientRect();if(r.bottom<b.top-400||r.top>b.bottom+400)continue;e.style.setProperty('--p',off?.6:Math.max(0,Math.min(1,(b.bottom-r.top)/(b.height+r.height))).toFixed(3))}
  if(secs.length){let cur=0;secs.forEach((a,i)=>{const s=root.querySelector(`[data-s=${a.dataset.go}]`);if(s&&s.getBoundingClientRect().top<b.top+b.height*.4)cur=i});if(sc.scrollTop+sc.clientHeight>sc.scrollHeight-8)cur=secs.length-1;secs.forEach((a,i)=>a.classList.toggle('on',i===cur))}};
 const ask=()=>q||(q=requestAnimationFrame(tick));sc.addEventListener('scroll',ask,{passive:true});tick();setTimeout(tick,350);
 const rail=root.querySelector('.rail');if(rail){const bar=root.querySelector('.prog i'),f=()=>bar.style.setProperty('--p',(rail.scrollLeft+rail.clientWidth)/rail.scrollWidth);rail.addEventListener('scroll',f,{passive:true});f()}
 root.addEventListener('click',e=>{const g=e.target.closest('[data-go]');if(g){const s=root.querySelector(`[data-s=${g.dataset.go}]`);if(s){const y=s.getBoundingClientRect().top-sc.getBoundingClientRect().top;const k=sc.getBoundingClientRect().height/sc.clientHeight;sc.scrollTo({top:sc.scrollTop+y/k-12,behavior:calm.matches?'auto':'smooth'})}return}
  const sl=e.target.closest('[data-sl]');if(sl){rail.scrollBy({left:+sl.dataset.sl*rail.clientWidth*.7,behavior:calm.matches?'auto':'smooth'});return}
  if(sc.dataset.edit)return;
  const o=e.target.closest('[data-open]');if(o){root.insertAdjacentHTML('beforeend',detail(d,o.dataset.open));const dt=root.lastElementChild;dt.style.top=sc.scrollTop+'px';dt.style.height=sc.clientHeight+'px';sc.style.overflow='hidden';dt.querySelector('.x').onclick=()=>{dt.classList.add('bye');sc.style.overflow='';setTimeout(()=>dt.remove(),calm.matches?0:260)};return}
  const r=e.target.closest('[data-row]');if(r)row(r)});
 root.addEventListener('pointerover',e=>{const r=e.target.closest('[data-row]');if(r&&e.pointerType==='mouse'&&root.clientWidth>=760)row(r)});
 const row=r=>{root.querySelectorAll('.row,.show>div').forEach(x=>x.classList.remove('on'));r.classList.add('on');root.querySelectorAll('.show>div')[r.dataset.row]?.classList.add('on')};
 if(auto&&!calm.matches){let t0=0;const go=t=>{if(gone||!sc.isConnected)return;t0||=t;const m=Math.min(sc.scrollHeight-sc.clientHeight,sc.clientHeight*3.2),c=((t-t0)%16000)/16000,e=c<.12?0:c<.55?(c-.12)/.43:c<.7?1:c<.95?1-(c-.7)/.25:0;sc.scrollTop=m*(e*e*(3-2*e));requestAnimationFrame(go)};requestAnimationFrame(go)}
 return()=>{gone=true;io.disconnect()}}
const count=n=>{const to=+n.dataset.n,t0=performance.now();const f=t=>{const p=Math.min(1,(t-t0)/900);n.textContent=Math.round(to*(1-(1-p)**3));p<1&&requestAnimationFrame(f)};requestAnimationFrame(f)};
