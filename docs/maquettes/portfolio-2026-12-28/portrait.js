/* Images d'exemple dessinées en SVG : elles tiennent la place des photos du candidat. */
const R=(x,y,w,h,f,o='')=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" fill="${f}" ${o}/>`;
const C=(x,y,r,f,o='')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${f}" ${o}/>`;
const E=(x,y,a,b,f,o='')=>`<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${f}" ${o}/>`;
const P=(d,f,o='')=>`<path d="${d}" fill="${f}" ${o}/>`;
const L=(d,s,w=2,o='')=>`<path d="${d}" fill="none" stroke="${s}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round" ${o}/>`;
const rep=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
let uid=0;
const face=({bg,skin,shade,hair,top,top2,cut})=>{
 const back={bun:C(150,52,26,hair)+E(150,112,62,64,hair),afro:C(150,112,86,hair),short:E(150,110,56,60,hair),wrap:'',long:P('M86 120q0-72 64-72t64 72v110q-20 16-34 4H120q-14 12-34-4z',hair),cap:''}[cut];
 const front={bun:P('M96 118q4-54 54-54t54 54q-22-34-54-34t-54 34z',hair),afro:P('M94 122q-2-52 56-52t56 52q-14-30-56-30t-56 30z',hair),short:P('M97 116q-4-60 53-60t53 60q-8-28-20-32-34 8-66 0-14 6-20 32z',hair),
  wrap:P('M92 116q-12-80 58-84 72 4 58 84-26-30-58-30t-58 30z',top2)+P('M150 32q40-34 62 2-24 20-62 14z',top2)+L('M98 96q52-40 106-4M108 66q46-24 86 4',top,5),long:P('M96 128q-4-66 54-66t54 66q-14-40-40-46-30 26-68 46z',hair),cap:P('M94 112q-2-58 56-58t56 58z',hair)+P('M94 112h134q-10-14-30-14H94z',top2)}[cut];
 return `<svg class="art" viewBox="0 0 300 340" preserveAspectRatio="xMidYMid slice" role="img">${R(0,0,300,340,bg)}${back}${P('M124 168h52v46q-26 26-52 0z',shade)}${P('M22 340q4-108 98-128 30 26 60 0 94 20 98 128z',top)}${P('M150 226q16 0 30-14 94 20 98 128H150z','#000','opacity=".12"')}${E(150,130,52,62,skin)}${P('M150 68q52 2 52 62t-52 62q30-60 0-124z',shade,'opacity=".35"')}${front}${E(131,132,4,5,'#1d0f0a')}${E(170,132,4,5,'#1d0f0a')}${L('M122 119q9-6 18 0M161 119q9-6 18 0','#1d0f0a',3)}${L('M150 136q-6 14 2 16',shade,3)}${P('M132 163q18 16 37 0-18 6-37 0z','#fff')}</svg>`};
