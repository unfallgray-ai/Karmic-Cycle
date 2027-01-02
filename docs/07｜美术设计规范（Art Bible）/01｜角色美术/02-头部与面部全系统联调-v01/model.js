const skulls='均衡 短枕 圆枕 高顶 宽低 窄顶'.split(' ')
const faces='均衡椭圆 圆 长窄 方 长方 短圆方 菱 心 梨 长卵 倒三角 六角'.split(' ')
const ages=['青年','壮年','中年','老年','高龄']
const axes=['skull','face','eye','brow','nose','lip','ear','jaw']
function random(seed){
 let n=Math.imul(seed^0x857a,2654435761)>>>0
 return ()=>{n=(Math.imul(n,1664525)+1013904223)>>>0;return n/4294967296}
}
function deck(n){const rnd=random(n*3571),a=[];while(a.length<48){let list=Array.from({length:n},(_,i)=>i);while(list.length)a.push(...list.splice(Math.floor(rnd()*list.length),1))}return a}
const heads=deck(6),outlines=deck(12),lids=deck(20)
function create(seed,index=-1){
 const rnd=random(seed),pick=a=>a[Math.floor(rnd()*a.length)],sample=()=>pick(data.rows)
 const fixed=index>=0, base=fixed?data.rows[index]:sample()
 const r={...base}
 if(!fixed){
  delete r.check
  r.id='R'+seed
  for(const k of ['brow','eye','nose','lip','ear','jaw'])r[k]=pick(data[k+'s']).id
  for(const k of ['gear','skin','gaze','edge'])r[k]=sample()[k]
  r.beard=base.id[0]==='M'?pick(data.beards).id:'H00'
  r.color=pick(['乌黑','墨青','深褐','栗棕','茶褐'])
 }
 const f=data.forehead
 function weighted(k){
  const weights=f.axes[k].weights
  let v=rnd()*weights.reduce((a,b)=>a+b)
  return weights.findIndex(w=>(v-=w)<0)-2
 }
 let s,t
 do{s=weighted('S');t=weighted('F')}while(rnd()>(f.pairFactors['S'+s+'F'+t]??1))
 return {...r,seed,skull:fixed?heads[index]:Math.floor(rnd()*6),face:fixed?outlines[index]:Math.floor(rnd()*12),
 eye:fixed?data.eyes[lids[index]].id:r.eye,forehead:[weighted('H'),weighted('W'),s,t],tone:fixed?Number('232443433333424443234342'.concat('434244535334354345544354')[index])-1:Math.floor(rnd()*8),
 gap:92+Math.floor(rnd()*17),iris:pick(['乌褐','深棕','栗棕']),side:['颧部旧痕','颊痣'].includes(r.skin)?pick(['左','右']):'—',u:rnd()}
}
const cohort=data.rows.map((r,i)=>create(73109+i*7919,i))
function layers(r,age){
 const [lo,hi]=data.ranges[age],hair=Math.round(100*(lo+r.u*(hi-lo)))
 return {hair,brow:Math.max(0,hair-18),beard:r.beard==='H00'?null:Math.min(100,hair+8)}
}
function signature(r){return axes.map(k=>r[k]).join('/')}
function audit(n){
 const rows=Array.from({length:n},(_,i)=>create(i+1)),count=a=>new Set(a).size
 const pairs=rs=>count(rs.map(r=>r.skin+'/'+r.gear))
 return {n,unique:count(rows.map(signature)),coverage:axes.map(k=>count(rows.map(r=>r[k]))),original:pairs(cohort),mixed:pairs(rows)}
}
function item(r,k){return data[k+'s'].find(t=>t.id===r[k])}
function fields(r){
 const label=k=>r[k]+' '+item(r,k).name
 return {'头型 · 脸型':skulls[r.skull]+' / '+faces[r.face],'额高宽倾满':r.forehead.join(' '),'发际 · 颞 · 鬓':r.edge.join(' '),'发式 · 刘海':r.style+' '+r.hair+' / '+r.fringe,'长量蓬卷 · 耳侧':r.flow.join(' '),'发色参考':r.color,'眉形':label('brow'),'眼形 · 眼距':label('eye')+' / '+r.gap+'%','虹膜 · 神态':r.iris+' / '+r.gaze,'鼻型':label('nose'),'唇形':label('lip'),'耳型 · 饰物':label('ear')+' / '+r.gear,'颏型':label('jaw'),'颏颌八轴':item(r,'jaw').v.join(' '),'胡须':label('beard'),'肤色 · 标记':data.tones[r.tone]+' / '+(r.side==='—'?'':r.side)+r.skin}
}
function checks(r){
 const a=[]
 if(r.gear!=='无耳饰')a.push('耳饰与鬓发分层，转头检查耳垂。')
 if(r.beard!=='H00')a.push('切换净面，检查下唇与颏底。')
 if(r.side!=='—')a.push('标记固定在人物自身'+r.side+'侧，转身不换侧。')
 if(['J07','J08'].includes(r.jaw))a.push('前突量需看侧面，勿用正面猜测。')
 if(r.gaze!=='正视')a.push('复核眼形时先回正视。')
 return a.join(' ')||'先比眉眼间距，再看颏底与颧宽。'
}
function closest(r,list){
 let best=-1,near
 for(const other of list){
  if(r.id===other.id)continue
  const n=axes.filter(k=>r[k]===other[k]).length
  if(n>best){best=n;near=other}
 }
 return {near,best}
}
