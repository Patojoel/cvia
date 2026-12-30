{
const $=(s,r=document)=>r.querySelector(s),$$=(s,r=document)=>[...r.querySelectorAll(s)];
const esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const I=(p,c='')=>`<svg class="i ${c}" viewBox="0 0 24 24" aria-hidden="true">${p}</svg>`;
const ic={back:I('<path d="M15 5l-7 7 7 7"/>'),x:I('<path d="M6 6l12 12M18 6L6 18"/>'),plus:I('<path d="M12 5v14M5 12h14"/>'),check:I('<path d="M5 12.5l4.5 4.5L19 7.5"/>'),
 style:I('<path d="M12 3a9 9 0 1 0 0 18c1.7 0 2-1.2 1.4-2.3-.7-1.3 0-2.7 1.6-2.7H18a3 3 0 0 0 3-3c0-5.5-4-10-9-10z"/><path d="M7.5 12h.01M9.5 8h.01M14.5 8h.01"/>'),
 img:I('<rect x="3" y="4" width="18" height="16" rx="3"/><path d="M3 16l5-5 5 5 3-3 5 5"/><path d="M15.5 9h.01"/>'),txt:I('<path d="M5 6h14M5 12h14M5 18h8"/>'),link:I('<path d="M10 14a4 4 0 0 0 6 0l3-3a4.2 4.2 0 0 0-6-6l-1 1M14 10a4 4 0 0 0-6 0l-3 3a4.2 4.2 0 0 0 6 6l1-1"/>'),
 eye:I('<path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>'),share:I('<path d="M12 15V4M8 7.5L12 4l4 3.5M5 13v5a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2v-5"/>'),copy:I('<rect x="9" y="9" width="11" height="11" rx="2"/><path d="M5 15V6a2 2 0 0 1 2-2h9"/>'),
 phone:I('<rect x="7" y="2.5" width="10" height="19" rx="2.5"/><path d="M11 18.5h2"/>'),desk:I('<rect x="3" y="4" width="18" height="12" rx="2"/><path d="M8 20h8M12 16v4"/>'),home:I('<path d="M4 11l8-7 8 7v8a1 1 0 0 1-1 1h-4v-6H9v6H5a1 1 0 0 1-1-1z"/>'),
 cv:I('<path d="M6 3h8l4 4v14H6z"/><path d="M9 12h6M9 16h6"/>'),bag:I('<rect x="3" y="7" width="18" height="13" rx="2"/><path d="M9 7V4h6v3M3 13h18"/>'),coin:I('<circle cx="12" cy="12" r="9"/><path d="M12 7v10M9 9.5h4.5a1.8 1.8 0 0 1 0 3.5H10"/>'),globe:I('<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c3 3 3 15 0 18M12 3c-3 3-3 15 0 18"/>'),
 pen:I('<path d="M4 20l1-4L16 5l3 3L8 19z"/>'),next:I('<path d="M9 5l7 7-7 7"/>'),again:I('<path d="M4 12a8 8 0 1 0 2.5-5.8M4 4v4h4"/>')};
const ME=PEOPLE.mireille,ADR='exemple.cm/portfolio/';
const fresh=v=>({v,scr:v==='a'?'style':'edit',tpl:v==='a'?'kiosque':'mosaique',pal:null,items:[],head:ME.headline,intro:ME.intro,slug:ME.slug,live:false,sheet:null,view:false,vdev:null,tab:'style',added:null,pick:[],form:null,tip:true,done:null});
let S=fresh('a'),dev=innerWidth>=1080?'desk':'phone',page='a',gal={who:'mireille',tpl:'kiosque',pal:null,dev};
const D=()=>({...ME,headline:S.head||ME.job,intro:S.intro,projects:S.items.map(p=>({...p}))});
const pal=()=>S.pal||TPL.find(t=>t.id===S.tpl).pal,tn=id=>TPL.find(t=>t.id===id).n;
const phone=()=>dev==='phone';
/* ---- morceaux ---- */
const btn=(a,t,i='',c='')=>`<button type="button" class="b ${c}" data-a="${a}">${i}<span>${t}</span></button>`;
const siteBox=(o={})=>`<div class="fit ${o.c||''}" data-site data-ex="${o.auto?1:''}" data-w="${o.w||(phone()?375:1180)}" data-auto="${o.auto?1:''}" data-edit="${o.edit?1:''}" data-key="${esc([S.tpl,pal(),S.items.map(i=>i.id+i.t),S.head,S.intro,o.w||''].join('|'))}"><div class="sc" tabindex="0" aria-label="Aperçu du portfolio"></div></div>`;
const tplChips=()=>`<div class="tpls">${TPL.map(t=>`<button type="button" class="tp ${t.id===S.tpl?'on':''}" data-a="tpl:${t.id}" aria-pressed="${t.id===S.tpl}"><span class="mini ${t.id}" style="${vars(t.id===S.tpl?pal():t.pal)}">${mini(t.id)}</span><b>${t.n}</b><small>${t.job}</small></button>`).join('')}</div>`;
const mini=id=>({kiosque:'<i class="f"></i><i class="n"></i><i class="n s"></i>',mosaique:'<i></i><i class="a"></i><i class="f"></i><i class="w"></i>',defile:'<i class="n"></i><u><i></i><i></i><i></i></u>',sommaire:'<i class="n"></i><hr><hr><hr>',studio:'<i class="n"></i><i class="im"></i>',fil:'<i class="l"></i><u><i></i><i></i><i></i></u>'})[id];
const palRow=()=>`<div class="pals" role="group" aria-label="Couleurs">${Object.entries(PAL).map(([k,p])=>`<button type="button" class="pb ${k===pal()?'on':''}" data-a="pal:${k}" aria-pressed="${k===pal()}"><span style="background:linear-gradient(90deg,${p.bg} 33.3%,${p.field} 0 66.6%,${p.acc===p.field?p.ink:p.acc} 0)"></span>${p.n}</button>`).join('')}</div>`;
const projCards=(o={})=>`<div class="cards">${S.items.map(p=>`<button type="button" class="pc ${S.added===p.id?'new':''}" data-a="openp:${p.id}">${pic(p.imgs[0])}<span><b>${esc(p.t)}</b><small>${p.imgs.length} photo${p.imgs.length>1?'s':''}</small></span>${ic.pen}</button>`).join('')}<button type="button" class="pc add" data-a="add">${ic.plus}<b>Ajouter une réalisation</b></button></div>`;
const drop=()=>`<button type="button" class="drop" data-a="add"><span class="stack"><img src="img/foulard1.jpg" alt=""><img src="img/indigo2.jpg" alt=""><img src="img/boutique1.jpg" alt=""></span><b>Montrez un travail dont vous êtes fier</b><span>Choisissez ses photos, donnez-lui un nom. C’est tout.</span><span class="b">${ic.img}<span>Choisir des photos</span></span></button>`;
const field=(id,l,v,h='',area)=>`<label class="fd" for="${id}"><b>${l}</b>${area?`<textarea id="${id}" rows="4">${esc(v)}</textarea>`:`<input id="${id}" value="${esc(v)}" autocomplete="off">`}${h?`<small>${h}</small>`:''}</label>`;
const row=(a,i,t,s,x='')=>`<button type="button" class="rw" data-a="${a}">${i}<span><b>${t}</b><small>${s}</small></span>${x||ic.next}</button>`;
/* ---- cadres ---- */
const side=()=>`<aside class="side"><b>CV IA</b>${[['home','Accueil'],['cv','Mes CV'],['globe','Mon portfolio',1],['bag','Mes offres'],['coin','Crédits']].map(([i,t,on])=>`<span class="${on?'on':''}">${ic[i]}${t}</span>`).join('')}</aside>`;
const shell=(t,body,{acts='',foot='',back='Retour',bare}={})=>`<div class="shell">${side()}<div class="main"><header class="hd"><button type="button" class="bk" data-a="back">${ic.back}<span>${back}</span></button><h2>${t}</h2><div>${acts}</div></header><div class="bd ${bare?'bare':''}">${body}</div>${foot?`<footer class="ft">${foot}</footer>`:''}</div></div>`;
const STEPS=[['style','Style'],['proj','Réalisations'],['site','Mon site']];
const focus=(body,foot)=>{const c=STEPS.findIndex(s=>s[0]===S.scr);return `<div class="focus"><header><button type="button" class="bk" data-a="back">${ic.back}<span>Retour</span></button><ol>${STEPS.map(([,t],i)=>`<li class="${i<c?'ok':i===c?'on':''}">${i<c?ic.check:''}<span>${t}</span></li>`).join('')}</ol><button type="button" class="bk q" data-a="quit" aria-label="Quitter">${ic.x}</button></header><div class="bd">${body}</div><footer class="ft">${foot}</footer></div>`};
/* ---- écrans ---- */
const homeRows=()=>`<div class="rows">${row('sheet:projects',ic.img,'Réalisations',`${S.items.length} en ligne`)}${row('sheet:style',ic.style,'Style',`${tn(S.tpl)}, ${PAL[pal()].n}`)}${row('sheet:text',ic.txt,'Textes','Phrase d’accueil et présentation')}${row('sheet:address',ic.link,'Adresse',S.live?ADR+S.slug:'Pas encore en ligne')}</div>`;
const SCR={
 a(){
  if(S.scr==='style')return focus(phone()
    ?`<h3 class="q">Quel style vous ressemble ?</h3><p class="mu">Les photos sont des exemples.</p><div class="show1">${siteBox({auto:1})}</div>${tplChips()}`
    :`<div class="two-c"><div><h3 class="q">Quel style vous ressemble ?</h3><p class="mu">Votre nom, votre métier et votre parcours viennent de votre CV. Les photos sont des exemples.</p>${tplChips()}</div><div class="show1">${siteBox({auto:1})}</div></div>`,btn('go:proj',`Prendre ${tn(S.tpl)}`,ic.check));
  if(S.scr==='proj')return focus(S.items.length?`<h3 class="q">${S.items.length} réalisations dans votre portfolio</h3>${projCards()}`:`<h3 class="q">Vos réalisations</h3>${drop()}`,S.items.length?btn('go:site','Voir mon portfolio',ic.eye):btn('go:site','Continuer sans photo','','gh'));
  if(S.scr==='site')return `<div class="full">${siteBox({})}<footer class="pub">${S.live
    ?`<p><b>${ic.check}Votre portfolio est en ligne</b><small>${ADR+S.slug}</small></p>${btn('copy',phone()?'Copier':'Copier l’adresse',ic.copy,'gh')}${btn('home','Terminer')}`
    :`${btn('go:proj','Retour',ic.back,'gh')}<p><b>Voilà votre portfolio</b><small>${ADR+S.slug} <a role="button" tabindex="0" data-a="sheet:address">Changer</a></small></p>${btn('publish',S.done==='publish'?'En ligne':'Mettre en ligne',S.done==='publish'?ok():ic.globe,S.done==='publish'?'win':'')}`}</footer></div>`;
  return shell('Mon portfolio',`<div class="hm"><div class="prev">${siteBox({auto:0})}<button type="button" class="veil" data-a="view"><span class="b">${ic.eye}<span>Voir mon portfolio</span></span></button></div>${homeRows()}</div>`,{acts:phone()?`<button type="button" class="bk" data-a="share" aria-label="Partager">${ic.share}</button>`:btn('share','Partager',ic.share,'gh')});
 },
 b(){
  const tools=`${btn('sheet:style','Style',ic.style,'tl')}${btn('add','Réalisation',ic.plus,'tl')}${btn('view','Voir',ic.eye,'tl')}${btn(S.live?'share':'publish',S.done==='publish'?'En ligne':S.live?'Partager':'En ligne',S.done==='publish'?ok():S.live?ic.share:ic.globe,'tl pr')}`;
  return shell('Mon portfolio',`<div class="edit">${siteBox({edit:1})}${S.tip?`<p class="tip">Touchez ce que vous voulez changer.<button type="button" data-a="tip" aria-label="Fermer">${ic.x}</button></p>`:''}</div>`,phone()?{foot:`<div class="tools">${tools}</div>`,bare:1}:{acts:`<div class="tools">${tools}</div>`,bare:1});
 },
 c(){
  const tabs=`<div class="tabs" role="tablist">${[['style','Style'],['projects','Réalisations'],['text','Textes'],['address','Adresse']].map(([k,t])=>`<button type="button" role="tab" aria-selected="${S.tab===k}" data-a="tab:${k}">${t}</button>`).join('')}</div>`;
  const pan=`<div class="pan">${PANEL[S.tab](1)}</div>`;
  const pubb=btn(S.live?'share':'publish',S.done==='publish'?'En ligne':S.live?'Partager':'Mettre en ligne',S.done==='publish'?ok():S.live?ic.share:ic.globe,S.done==='publish'?'win':'');
  return shell('Mon portfolio',phone()?`<div class="cc"><button type="button" class="top" data-a="view">${siteBox({w:760})}<span class="b sm">${ic.eye}<span>Voir en grand</span></span></button>${tabs}${pan}</div>`:`<div class="cc d"><div class="lf">${tabs}${pan}</div><div class="rt">${siteBox({})}</div></div>`,phone()?{foot:pubb,bare:1}:{acts:btn('view','Voir en grand',ic.eye,'gh')+pubb,bare:1});
 }};
const ok=()=>`<svg class="i draw" viewBox="0 0 24 24" aria-hidden="true"><path d="M5 12.5l4.5 4.5L19 7.5" pathLength="1"/></svg>`;
const save=(a,t)=>btn(a,S.done===a?'Enregistré':t,S.done===a?ok():ic.check,S.done===a?'win':'');
const PANEL={
 style:()=>`${tplChips()}<h4>Couleurs</h4>${palRow()}${save('keep:Style enregistré','Garder ce style')}`,
 projects:()=>S.items.length?projCards():drop(),
 text:()=>`${field('t-head','Phrase d’accueil',S.head,'En grand, en haut de votre portfolio.')}${field('t-intro','Présentation',S.intro,'Reprise du résumé de votre CV.',1)}${save('savetext','Enregistrer')}`,
 address:()=>`${field('t-slug','Adresse de votre portfolio',S.slug,`${ADR}<b id="slugv">${esc(S.slug)}</b>`)}<div class="rows">${row('copy',ic.copy,'Copier l’adresse','Pour la coller dans un message',' ')}${row('share',ic.share,'Partager sur WhatsApp','Avec une phrase déjà écrite',' ')}${row('cvadd',ic.cv,'Ajouter à mon CV','L’adresse s’affiche sous votre contact',' ')}</div>${save('saveslug','Garder cette adresse')}`,
 pick:()=>{const all=ME.projects.flatMap(p=>p.imgs);return `<p class="mu">Choisissez les photos d’un même travail, 5 au plus.</p><div class="alb">${all.map(k=>{const n=S.pick.indexOf(k);return `<button type="button" class="${n>=0?'on':''}" data-a="pickp:${k}" aria-pressed="${n>=0}"><img src="img/${k}.jpg" alt="">${n>=0?`<i>${n+1}</i>`:''}</button>`}).join('')}</div>${S.pick.length?btn('picked',`Continuer avec ${S.pick.length} photo${S.pick.length>1?'s':''}`,ic.check):`<button type="button" class="b" disabled>Choisissez une photo</button>`}`},
 form:()=>{const f=S.form;return `<div class="strip">${f.imgs.map(k=>pic(k)).join('')}</div>${field('f-t','Nom de la réalisation',f.t)}${field('f-d','En deux phrases (facultatif)',f.desc,'',1)}<button type="button" class="ai" data-a="ai">${ic.pen}<span>Faire écrire le texte par l’IA</span><small>1 crédit</small></button>${save('savep',f.old?'Enregistrer':'Ajouter à mon portfolio')}${f.old?btn('delp','Retirer cette réalisation','','rd'):''}`}};
const TITLES={style:'Style',projects:'Réalisations',text:'Textes',address:'Adresse',pick:'Vos photos',form:'Une réalisation'};
const sheet=()=>S.sheet?`<div class="ov ${S.v==='b'&&S.sheet!=='pick'?'aside':''} ${S.v==='b'&&S.sheet==='style'?'see':''}"><button type="button" class="bg" data-a="close" aria-label="Fermer" tabindex="-1"></button><section class="sh2" role="dialog" aria-label="${TITLES[S.sheet]}"><header><h3>${TITLES[S.sheet]}</h3><button type="button" data-a="close" aria-label="Fermer">${ic.x}</button></header><div class="sb">${PANEL[S.sheet]()}</div></section></div>`:'';
const viewer=()=>{if(!S.view)return'';const d=S.vdev||(phone()?'phone':'desk');return `<div class="ov vw"><button type="button" class="bg" data-a="unview" aria-label="Fermer" tabindex="-1"></button><section role="dialog" aria-label="Mon portfolio"><header><button type="button" class="b gh cl" data-a="unview">${ic.x}<span>Fermer</span></button><small>${S.live?(phone()?'En ligne':ADR+S.slug):phone()?'Aperçu':'Aperçu, pas encore en ligne'}</small>${phone()?'':`<div class="seg"><button type="button" aria-pressed="${d==='desk'}" data-a="vdev:desk">${ic.desk}Ordinateur</button><button type="button" aria-pressed="${d==='phone'}" data-a="vdev:phone">${ic.phone}Téléphone</button></div>`}${btn('share','Partager',ic.share)}</header><div class="vb ${d}">${siteBox({w:d==='phone'?375:1180})}</div></section></div>`};
/* ---- rendu ---- */
let last={},stops=new Map(),scrolls={};
const mount=(root,still)=>$$('.fit',root).forEach(f=>{const sc=f.firstElementChild;const w=+f.dataset.w,k=f.clientWidth/w;sc.style.cssText=`width:${w}px;height:${f.clientHeight/k}px;transform:scale(${k})`;
 const d=f.dataset.gal?PEOPLE[gal.who]:D();if(f.dataset.ex&&!d.projects.length)d.projects=ME.projects;sc.innerHTML=f.dataset.gal?siteHtml(d,gal.tpl,gal.pal):siteHtml(d,S.tpl,pal());sc.firstElementChild.style.setProperty('--vh',f.clientHeight/k+'px');
 if(f.dataset.edit){sc.dataset.edit=1;$$('[data-ed]',sc).forEach(e=>e.insertAdjacentHTML('beforeend',`<button type="button" class="edb" data-a="ed:${e.dataset.ed}">${ic.pen}Modifier</button>`));const r=$('.real,.grid',sc);if(r&&S.items.length)r.insertAdjacentHTML('beforeend',`<button type="button" class="none" data-a="add">Ajouter une réalisation</button>`)}
 stops.get(f)?.();stops.set(f,play(sc,d,{still,auto:!!f.dataset.auto}));if(still)sc.scrollTop=scrolls[f.dataset.w]||0});
const layer=(n,h)=>{const el=$('#'+n);if(last[n]===h)return;const keep=$('.bd',el)?.scrollTop,kt=last[n+'t']===S.tpl+S.scr+S.v+dev;$$('.fit[data-edit="1"],.rt .fit',el).forEach(f=>scrolls[f.dataset.w]=f.firstElementChild.scrollTop);last[n]=h;last[n+'t']=S.tpl+S.scr+S.v+dev;el.innerHTML=h;if(kt&&$('.bd',el))$('.bd',el).scrollTop=keep;mount(el,kt&&n==='base'&&S.v!=='a')};
const render=()=>{$('#dev').className='dev '+dev;layer('base',SCR[S.v]());layer('over',sheet());layer('look',viewer())};
const say=t=>{const e=document.createElement('p');e.className='to';e.setAttribute('role','status');e.innerHTML=ok()+`<span>${esc(t)}</span>`;$('#toasts').append(e);setTimeout(()=>e.classList.add('go'),2900);setTimeout(()=>e.remove(),3300)};
const win=(a,then,ms=900)=>{S.done=a;render();setTimeout(()=>{S.done=null;then();render()},calm.matches?200:ms)};
const back=()=>{if(S.view)S.view=false;else if(S.sheet)S.sheet=null;else if(S.v==='a'&&S.scr==='proj')S.scr='style';else if(S.v==='a'&&S.scr==='site')S.scr='proj';else say('Retour à la page précédente')};
const A={back(){back()},quit(){say('Votre brouillon est gardé')},close(){S.sheet=S.sheet==='form'&&S.from?S.from:null;S.from=null},unview(){S.view=false},view(){S.view=true},vdev(d){S.vdev=d},tip(){S.tip=false},
 tpl(t){S.tpl=t;S.pal=null},pal(p){S.pal=p},tab(t){S.tab=t},go(s){if(s==='proj'&&S.scr==='style')say(`Style ${tn(S.tpl)} choisi`);S.scr=s;S.added=null},home(){S.scr='home'},
 sheet(s){S.sheet=s;S.from=null},add(){S.tip=false;S.from=S.sheet==='projects'?'projects':null;S.pick=[];S.sheet='pick'},
 pickp(k){const i=S.pick.indexOf(k);i>=0?S.pick.splice(i,1):S.pick.length<5&&S.pick.push(k)},
 picked(){const p=ME.projects.find(p=>p.imgs.includes(S.pick[0]));S.form={...p,imgs:[...S.pick],desc:''};S.sheet='form'},
 openp(id){const p=S.items.find(x=>x.id===id);S.from=S.sheet==='projects'?'projects':null;S.form={...p,old:1};S.sheet='form'},
 ai(){S.form.t=$('#f-t').value;S.form.desc=ME.projects.find(p=>p.id===S.form.id).desc;say('Texte proposé, à relire')},
 savep(){const f=S.form;f.t=$('#f-t').value.trim()||f.t;f.desc=$('#f-d').value;const it={...ME.projects.find(p=>p.id===f.id),t:f.t,imgs:f.imgs};if(f.desc)it.desc=f.desc;win('savep',()=>{if(f.old)S.items=S.items.map(x=>x.id===f.id?it:x);else S.items=[it,...ME.projects.filter(p=>p.id!==f.id)];S.added=f.id;S.sheet=S.from;S.from=null;say(f.old?'Réalisation enregistrée':'Réalisation ajoutée');scrolls={}})},
 delp(){S.items=S.items.filter(x=>x.id!==S.form.id);S.sheet=S.from;say('Réalisation retirée')},
 keep(t){win('keep:'+t,()=>{S.sheet=null;say(t)})},
 savetext(){S.head=$('#t-head').value.trim();S.intro=$('#t-intro').value.trim();win('savetext',()=>{S.sheet=null;say('Textes enregistrés')})},
 saveslug(){S.slug=slug($('#t-slug').value)||ME.slug;win('saveslug',()=>{S.sheet=null;say('Adresse enregistrée')})},
 publish(){win('publish',()=>{S.live=true;if(S.v!=='a')S.view=true;say('Votre portfolio est en ligne')},1100)},
 copy(){navigator.clipboard?.writeText('https://'+ADR+S.slug).catch(()=>{});say('Adresse copiée')},share(){say(S.live?'WhatsApp s’ouvre avec votre adresse':'Mettez d’abord votre portfolio en ligne')},cvadd(){say('Adresse ajoutée à votre CV')},
 ed(w){S.tip=false;if(w==='accueil'||w==='textes')S.sheet='text';else S.sheet='address'}};
const slug=s=>s.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/[^a-z0-9]+/g,'-').replace(/^-|-$/g,'').slice(0,40);
$('#dev').addEventListener('click',e=>{const b=e.target.closest('[data-a]');if(b&&!b.disabled){const[a,...x]=b.dataset.a.split(':');if(S.done)return;A[a]?.(x.join(':'));render();return}
 const p=e.target.closest('.sc[data-edit] [data-open]');if(p){S.tip=false;A.openp(p.dataset.open);render()}});
$('#dev').addEventListener('input',e=>{if(e.target.id==='t-slug')$('#slugv').textContent=slug(e.target.value)});
addEventListener('keydown',e=>{if(e.key==='Escape'&&(S.sheet||S.view)&&page!=='m'){S.view?A.unview():A.close();render()}});
/* ---- page ---- */
const NOTES={
 a:{t:'Trois étapes, puis votre site',s:'La première fois, on vous guide : le style, une réalisation, et votre portfolio s’affiche en entier. Ensuite, une seule page garde tout, et chaque changement s’ouvre par-dessus.',g:['Toujours une seule question à l’écran','On finit sur son portfolio, pas sur un réglage','Le même parcours que votre premier CV'],l:'Trois écrans avant de voir ses propres photos dans le site.'},
 b:{t:'Le site sous les doigts',s:'On arrive tout de suite sur le site déjà rempli avec le CV. On touche un texte ou une photo pour les changer.',g:['On voit le résultat à chaque seconde','Aucune page de réglages'],l:'Plus difficile à viser sur un petit téléphone, et plus long à construire.'},
 c:{t:'Un seul écran, deux moitiés',s:'Les réglages d’un côté, le site de l’autre. Quatre onglets : style, réalisations, textes, adresse.',g:['Rien n’est caché','Très confortable sur ordinateur'],l:'Sur téléphone, l’aperçu devient petit et l’écran est chargé.'}};
const galKey=()=>`<div class="fit ${gal.dev}" data-gal="1" data-site data-w="${gal.dev==='phone'?375:1180}"><div class="sc" tabindex="0" aria-label="Exemple de portfolio"></div></div>`;
const drawGal=()=>{$('#gwho').innerHTML=[['mireille','Couturière'],['serge','Développeur']].map(([k,t])=>`<button type="button" aria-pressed="${gal.who===k}" data-who="${k}">${t}</button>`).join('');
 $('#gtpl').innerHTML=TPL.map(t=>`<button type="button" aria-pressed="${t.id===gal.tpl}" data-tpl="${t.id}">${t.n}</button>`).join('');const t=TPL.find(x=>x.id===gal.tpl);$('#gtxt').innerHTML=`${t.txt} <b>${t.job}.</b>`;
 $('#gpal').innerHTML=Object.entries(PAL).map(([k,p])=>`<button type="button" class="pb ${k===(gal.pal||t.pal)?'on':''}" aria-pressed="${k===(gal.pal||t.pal)}" data-pal="${k}"><span style="background:linear-gradient(90deg,${p.bg} 33.3%,${p.field} 0 66.6%,${p.acc===p.field?p.ink:p.acc} 0)"></span>${p.n}</button>`).join('');
 $('#gbox').className='gbox '+gal.dev;$('#gbox').innerHTML=galKey();mount($('#gbox'))};
$('#models').addEventListener('click',e=>{const b=e.target.closest('button');if(!b)return;const d=b.dataset;if(d.who)gal.who=d.who;else if(d.tpl){gal.tpl=d.tpl;gal.pal=null}else if(d.pal)gal.pal=d.pal;else return;drawGal()});
const size=()=>{const s=$('#stage'),w=dev==='desk'?1180:375,h=dev==='desk'?740:760,k=Math.min(1,s.clientWidth/(w+(dev==='desk'?0:16)));$('#dev').style.transform=`scale(${k})`;s.style.height=h*k+'px';s.style.setProperty('--k',k)};
const show=(p,keep)=>{page=p;$$('#nav a').forEach(a=>a.setAttribute('aria-current',a.dataset.p===p?'page':'false'));$('#models').hidden=p!=='m';$('#flow').hidden=p==='m';$$('#pick button').forEach(b=>b.setAttribute('aria-pressed',b.dataset.d===dev));
 if(p==='m'){gal.dev=dev;drawGal();return}
 if(!keep)S=fresh(p);last={};scrolls={};const n=NOTES[p];$('#note').innerHTML=`<h2>${n.t}</h2>${p==='a'?'<p class="rec">C’est celui que je conseille</p>':''}<p>${n.s}</p><ul>${n.g.map(x=>`<li>${ic.check}<span>${x}</span></li>`).join('')}</ul><p class="lim"><b>Sa limite.</b> ${n.l}</p>`;$('#toasts').innerHTML='';size();render()};
$('#pick').addEventListener('click',e=>{const b=e.target.closest('button');if(b){dev=b.dataset.d;show(page,1)}});
$('#again').addEventListener('click',()=>show(page));
const route=()=>show({'#parcours-b':'b','#parcours-c':'c','#modeles':'m'}[location.hash]||'a');
addEventListener('hashchange',route);
let W=innerWidth;addEventListener('resize',()=>{if(innerWidth===W)return;W=innerWidth;if(page==='m')drawGal();else{size();last={};render()}});
document.fonts.ready.then(()=>{});route();
window.__t={get S(){return S},A,render,dev:d=>{dev=d;show(page,1)}};
}
