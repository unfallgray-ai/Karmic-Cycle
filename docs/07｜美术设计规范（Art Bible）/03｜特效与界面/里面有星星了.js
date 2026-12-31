// 山巅初夜。星点用相对位置绘制，屏障外的远星留在场景原画中。
;(()=>{
 const panel=document.createElement('dialog'),storm=document.getElementById('storm')
 panel.id='peakNight'
 panel.setAttribute('aria-labelledby','nightTitle')
 panel.tabIndex=-1
 document.querySelector('main').append(panel)
 const own={events:[],name:'无名星辰',year:1276}
 const crest='<svg aria-hidden="true" viewBox="0 0 60 60" fill="none" stroke="currentColor" stroke-width="1.2"><circle cx="30" cy="30" r="23" stroke-dasharray="91 9 27 18"/><ellipse cx="30" cy="30" rx="28" ry="10" transform="rotate(-30 30 30)"/><path d="M30 3L33 25L43 30L33 33L30 57L27 33L17 30L27 25Z"/><path fill="currentColor" d="M30 13L31.6 30L30 49L28.4 30Z"/><circle cx="48" cy="15" r="2.6" fill="currentColor"/></svg>'
 const stars=[[19,46],[30,30],[44,39],[51,55],[68,49],[76,32],[81,57]]
 const seed=[[19,46],[30,30],[44,39],[51,55],[66,62],[79,44],[73,72]]
 const order=['一','二','三','四','五','六','七','八']
 const branches=['继续看星光','辨认星列','对照混元仙种','回忆十六岁','寻找封存星辰','记录星光','山中歇一夜','收剑，继续建设']
 const entryPages=['sky','ask','first','many','rest','paths','read','compare','young','seek','draw','journal']
 let world,s,hidden=false
 const reduced=matchMedia('(prefers-reduced-motion: reduce)')
 function open(w,chapter=0){
  world=w||own
  s=world.nightStory??={page:'sky',marked:[],mode:2,draft:'',note:null,back:'paths',seek:0}
  if(chapter>0){
   s.page=entryPages[chapter]
   if(s.page==='read')s.marked=[0,1,2]
   if(s.page==='draw')s.draft='剑脊上的第一点光，停在了山风里。'
   if(s.page==='journal'){s.draft='剑脊上的第一点光，停在了山风里。';save()}
  }
  hidden=false
  if(!panel.open)panel.showModal()
  show(s.page)
 }
 function save(){
  if(s.note)return
  s.note={text:s.draft.trim(),shape:stars.map(([x,y])=>[x,y]),year:world.year}
  world.events.unshift([world.year,0,'山巅观星，摹下龙渊剑光的排列。与封存星辰的联系仍待查。'])
 }
 // 光点从当前画面的剑脊起飞，落点与星图相同。重复观赏只重播演出。
 function illuminate(page){
  const field=panel.querySelector('.lights')
  if(!field)return
  const first=page==='first',rising=page==='many',box=panel.getBoundingClientRect()
  const points=stars.map(([x,y],i)=>[18+.69*x,5+.64*y,i===0?5.3:3.7])
  if(!first){
   // 稳定的疏密分布，避免重播时换位，也不让剑光盖住人的眉眼。
   let sequence=1276
   const random=()=>((sequence=sequence*16807%2147483647)/2147483647)
   for(let i=0;i<212;i++){
    const x=13+random()*67,y=32+Math.sin(x/7)*6+(random()+random()-1)*21
    if(y<10||y>53||x<27&&y>28)continue
    points.push([x,y,.23+1.04*random()**3])
   }
  }
  points.forEach(([x,y,size],i)=>{
   if(first&&i>0)return
   const a=document.createElement('i')
   a.className=i<7?'gem':'point'
   a.style.cssText='left:'+x+'%;top:'+y+'%;--size:'+size+'cqw;--delay:-'+(i%13)/3+'s'
   field.append(a)
   if(reduced.matches)return
   if(rising&&i===0){
    a.animate([{opacity:1},{opacity:.2,offset:.45},{opacity:1}],{duration:980})
   }else if(first||rising){
    const start=first?49:39+(i*7.41)%22
    const dx=(start-x)*box.width/100,dy=(51.7-(start-36.3)*.985-y)*box.height/100
    const tx=(u,v,k)=>'translate('+u+'px,'+v+'px) scale('+k+')'
    a.animate([{transform:tx(dx,dy,.08),opacity:0},{transform:tx(dx,dy,.65),opacity:1,offset:.17},{transform:tx(dx*.55+box.width*.017,dy*.45,1.04),opacity:.93,offset:.6},{transform:tx(0,0,1),opacity:1}],{duration:first?2600:1750+i%5*103,delay:first?640:780+Math.min(i,6)*245+Math.max(0,i-6)*14,easing:'ease-in-out',fill:'backwards'})
   }
  })
 }
 function wheel(page,btn){
  const reading=page==='read',compare=page==='compare'
  const gold=!compare||s.mode!==1,jade=compare&&s.mode!==0
  const positions=page==='journal'&&s.note?s.note.shape:stars
  const trace=(ps,color,style='')=>'<polyline points="'+ps.map(([x,y])=>[x*5,y*5].join(',')).join(' ')+'" stroke="'+color+'" stroke-width="1.4" '+style+'/>'
  const sorted=reading?positions.filter((_,i)=>s.marked.includes(i)):positions
  let svg='<svg viewBox="0 0 500 500" aria-hidden="true"><g stroke="#f5ce85"><circle cx="250" cy="250" r="243" opacity=".58"/><circle cx="250" cy="250" r="236" stroke-width="6" stroke-dasharray="1 7"/><circle cx="250" cy="250" r="211" opacity=".65"/><circle cx="250" cy="250" r="169" stroke-dasharray="2 7" opacity=".56"/></g><g stroke="#88dccb" opacity=".28"><circle cx="250" cy="250" r="98"/><path d="M250 41V459M41 250H459M90 113L410 387M113 410L387 90" stroke-dasharray="3 6"/><ellipse cx="250" cy="250" rx="206" ry="114" transform="rotate(-24 250 250)"/></g>'
  for(let i=0;i<12;i++)svg+='<text transform="rotate('+i*30+' 250 250)" x="250" y="32">'+'子丑寅卯辰巳午未申酉戌亥'[i]+'</text>'
  if(gold)svg+=trace(sorted,'#ffd68e')
  if(jade)svg+=trace(seed,'#87e6dd','stroke-dasharray="5 5"')+seed.map(([x,y])=>'<circle cx="'+x*5+'" cy="'+y*5+'" r="9" stroke="#83e9e0" stroke-width="2" fill="#74eece26"/>').join('')
  svg+='</svg>'
  const pins=gold?positions.map(([x,y],i)=>{
   const pos='left:'+x+'%;top:'+y+'%'
   return reading?btn('<i class="gem"></i>',()=>{s.marked=s.marked.includes(i)?s.marked.filter(v=>v!==i):[...s.marked,i];show(page,i)},'pin','aria-label="第'+order[i]+'点剑光" aria-pressed="'+s.marked.includes(i)+'" style="'+pos+'"'):'<i class="gem" style="'+pos+';--size:4.8cqw"></i>'
  }).join(''):''
  return '<div class="wheel">'+svg+pins+'</div><div class="wheelLabel">'+(compare?'金 · 龙渊剑光　　　青 · 仙种内景':reading?'点选星光　·　再次点选可撤去':'山巅初夜　◇　剑光摹本')+'</div>'
 }
 function hide(value){
  hidden=value
  panel.classList.toggle('invisible',value)
  panel.querySelector('.bare').hidden=!value
  panel.focus({preventScroll:true})
 }
 panel.onkeydown=e=>{
  e.stopPropagation()
  if(e.target.tagName==='TEXTAREA'||e.ctrlKey||e.metaKey||e.altKey)return
  if(e.key.toLowerCase()==='h'&&!e.repeat&&panel.querySelector('.quiet')){e.preventDefault();hide(!hidden)}
  if(hidden&&['Escape','Enter',' '].includes(e.key)){e.preventDefault();hide(false)}
 }
 panel.onclose=()=>{
  if(world!==own&&storm.open&&world===ascent.high.world)worldView(world.page)
 }
 function show(page,focused=-1){
  s.page=page
  const calls=[],actions=[]
  const btn=(label,fn,cls='',attr='')=>'<button class="'+cls+'" data-night="'+(calls.push(fn)-1)+'" '+attr+'>'+label+'</button>'
  const act=(t,fn,prime=false)=>actions.push(btn(t,fn,prime?'primary':''))
  const go=(t,p,prime=true)=>act(t,()=>show(p),prime)
  const p=t=>'<p>'+t+'</p>',tip=t=>'<p class="tip">'+t+'</p>',quote=t=>'<blockquote>'+t+'</blockquote>'
  const row=(t,val)=>'<div class="row">'+t+'<b>'+val+'</b></div>'
  const back=()=>go('回到山巅','paths',false)
  const exit=()=>panel.close()
  const resume=()=>{s.page='paths';if(world!==own)world.page='main';exit()}
  let tag='',title='',body='',shot='sit',layout='',light=false,phase=-1
  if(page==='sky'){
   phase=0;tag='山巅　·　第一夜';title='这颗星辰有了夜晚'
   body=p('日头沉下山去。透过星辰屏障，远处的星光落进眼里。龙渊安静地躺在你身旁。')
   act('想起十六岁',()=>{s.back='sky';show('young')});go('拿起龙渊','ask')
  }else if(page==='ask'){
   shot='raised';phase=1;tag='你　·　望向剑身';title='“以前。”'
   body=p('“你在那颗星辰里面的时候。”\n你停了一会儿。')
   go('回看夜空','sky',false);go('接着问','wait')
  }else if(page==='wait'){
   shot='raised';phase=2;tag='你　·　轻声问';title='“也能看见外面的星星吗？”'
   body=p('龙渊没有回应。')
   go('再听一遍','ask',false);go('等一会儿','first')
  }else if(page==='first'){
   shot='raised';light=true;phase=3;tag='剑脊　·　一点微光';title='你抬起头，笑了起来'
   body=p('那一点光从剑身上浮起，在夜色中停住了。')
   go('重看微光','first',false);go('“这是你以前看见的？”','many')
  }else if(page==='many'){
   shot='raised';light=true;phase=4;tag='山巅　·　夜色渐深';title='光芒轻轻闪了一下'
   body=p('第二点。第三点。第四点。\n你没有再问。')
   go('再看一次','many',false);go('放下龙渊','rest')
  }else if(page==='rest'){
   shot='recline';light=true;phase=5;tag='你　·　躺在山石上';title='“挺好看的。”'
   body=p('你把龙渊放回身旁。山风吹过，漫天的光还在。')
   act('静静看一会儿',()=>hide(true));go('今夜','paths')
  }else if(page==='paths'){
   shot='recline';light=true;layout='sheet';tag='一人一剑　·　山巅初夜';title='今夜，想做些什么？'
   body='<div class="routes">'+branches.map((name,i)=>btn('<i>'+order[i]+'</i>'+name,()=>{
    if(i===3)s.back='paths'
    if(i===7){resume();return}
    show(['watch','read','compare','young','seek',s.note?'journal':'draw','sleep'][i])
   })).join('')+'</div>'+row('亲历记录',s.note?'剑光摹本已留存':'尚未摹写')+tip('星光还浮在剑身上方。你可以试着记下它们的样子。')
   go('重看初夜','sky',false)
   if(s.note)go('查看摹本','journal')
  }else if(page==='watch'){
   shot='recline';light=true;tag='山巅　·　静观';title='风从山下吹来'
   body=p('远处的星河缓缓西移，近处的微光仍悬在头顶。')+tip('按 H 或点击画面，可从静观中返回。')
   back();act('隐去界面',()=>hide(true),true)
  }else if(page==='read'){
   layout='chart';tag='观星　·　龙渊剑光';title='似曾相识的排列'
   const n=s.marked.length
   body=p('你用指尖比画着那些光点，试着找出记忆里熟悉的那一段。')+row('已点选',n+' / 7')+row('可辨认的来处','仍待查证')+quote(n<3?'先在左侧选出三处明亮的剑光。':n<7?'有几处转折很熟悉。你记得山村上空，也有这样一小段弯折。':'七处光连在了一起。只凭形状，你仍然想不起是在哪一年见过。')+tip('连线按画面里的相对位置排列，便于和仙种中的星光对照。')
   back();act('重选',()=>{s.marked=[];show('read')})
   if(n>=3)go('对照仙种','compare')
  }else if(page==='compare'){
   layout='chart';tag='内外相照　·　混元仙种';title='两片星光'
   body='<div class="modes">'+['龙渊','仙种','叠合'].map((t,i)=>btn(t,()=>{s.mode=i;show(page,i)},'','aria-pressed="'+(s.mode===i)+'"')).join('')+'</div>'+p(['金线沿着剑身上方的七处亮点展开。','青色圆环标出仙种内景里的一小片星光。','从左往右看，有四处靠在一起。越过中间那一折，余下的几处渐渐分开。'][s.mode])+row('龙渊','山巅所见')+row('混元仙种','内景观照')+quote('两片星光有些相像。它们从哪里来，眼下还说不准。')+tip('图中位置为试阅示意。')
   back();go('辨认星列','read',false);go(s.note?'查看摹本':'记录星光',s.note?'journal':'draw')
  }else if(page==='young'){
   layout='sheet flashback';shot='young';tag='旧忆　·　十六岁';title='第一次遇见龙渊'
   body=p('那天夜里，你也坐在山村附近。山下的灯火一盏盏熄了，你还在抬头看星星。')+quote('然后，这柄剑从一颗星辰中飞了出来，找到了你。')+p('如今你又抬起头。眼前的夜色，和当年一样深。')
   go('回到山巅',s.back,false);go(s.back==='sky'?'拿起龙渊':'寻找那颗星辰',s.back==='sky'?'ask':'seek')
  }else if(page==='seek'){
   layout='sheet';light=true;tag='循光　·　屏障之外';title='那颗星辰在哪里？'
   body=p('你循着记忆中的方向望去。屏障之外，星河一直延伸到远山背后。')+row('十六岁那夜','山村附近 · 亲历')+row('当年的方位',s.seek?'只有大致方向':'尚未比对')+row('封存星辰','位置未明')+quote(s.seek?'当年记得的那几颗星，和眼前的排列对不上。那一点闪烁，也没有给出方向。':'你还记得它来时的光，却记不清那片天空的边界了。')
   back()
   if(!s.seek)act('比对来时方向',()=>{s.seek=1;show(page)},true)
   else go('查看星列','read')
  }else if(page==='draw'){
   layout='chart';tag='亲历　·　山巅初夜';title='摹下剑光'
   body=p('你把七处明亮的光点依次描下，空出一行，记下今晚的事。')+row('摹写对象','龙渊剑光 · 七处')+row('封存星辰','仍待查证')+'<textarea aria-label="观星随记" maxlength="42" rows="3" placeholder="可留一行随记，最多四十二字"></textarea>'+tip('确认后，星图和随记保留在本次试阅中。')
   back();act('记入星辰纪事',()=>{save();show('journal')},true)
  }else if(page==='journal'){
   layout='chart';tag='星辰纪事　·　亲历';title='初夜的剑光'
   body=row('记录时点','星辰第 '+s.note.year+' 年')+row('所见','剑光升起 · 七处亮点')+row('来历','未能确认')+quote('<span class="words"></span>')+tip('仅此一份。回看摹本不会再写入纪事。')
   back();go('再看星空','watch')
  }else if(page==='sleep'){
   shot='recline';light=true;tag='夜深　·　一人一剑';title='在这里歇一夜'
   body=p('曾经，它从一颗星辰中飞了出来，找到了他。\n后来，他也终于有了能力，为它留下一片可以安静看星星的天地。')+tip('直到天色微明，你才从山石上起身。')
   back();act('收剑离开',resume,true)
  }
  panel.className=layout
  panel.innerHTML='<div class="shot '+shot+'"></div>'+(light?'<div aria-hidden="true" class="lights '+(page==='first'?'':'halo')+'"></div>':'')+'<div class="veil"></div><header>'+crest+'<strong>里面有星星了</strong><small></small>'+(layout==='chart'||shot==='young'?'<span style="margin-left:auto"></span>':btn('隐去界面　H',()=>hide(true),'quiet'))+btn('×',exit,'close','aria-label="暂离山巅"')+'</header>'+(layout==='chart'?wheel(page,btn):'')+(phase<0?'':'<div class="filament" aria-hidden="true">'+Array.from({length:6},(_,i)=>'<span class="'+(i===phase?'here':i<phase?'done':'')+'"></span>').join('')+'</div>')+'<section><div class="eyebrow">'+tag+'</div><h2 id="nightTitle">'+title+'</h2>'+body+'<footer>'+actions.join('')+'</footer></section>'+btn('',()=>hide(false),'bare','aria-label="恢复界面" hidden')
  panel.querySelector('header small').textContent=world.name||'无名星辰'
  panel.querySelectorAll('[data-night]').forEach(b=>b.onclick=calls[b.dataset.night])
  const field=panel.querySelector('textarea'),note=panel.querySelector('.words')
  if(field){field.value=s.draft;field.oninput=()=>s.draft=field.value}
  if(note)note.textContent=s.note.text||'山风吹过，龙渊静静地躺在身边。'
  illuminate(page)
  const target=panel.querySelectorAll('.pin,.modes button')[focused]
  ;(target||panel).focus({preventScroll:true})
 }
 function attach(){
  const nav=storm?.querySelector('.cosmos nav')
  if(!nav||nav.querySelector('.nightLink'))return
  const w=ascent.high.world
  if(w.level<5||w.page==='rain')return
  const link=document.createElement('button')
  link.className='nightLink';link.textContent='山巅初夜'
  link.onclick=()=>open(w)
  nav.append(link)
 }
 if(storm){
  new MutationObserver(attach).observe(storm,{childList:true})
  attach()
 }
 if(nightEntry>=0)open(storm?.querySelector('.cosmos')?ascent.high.world:own,nightEntry)
})()
