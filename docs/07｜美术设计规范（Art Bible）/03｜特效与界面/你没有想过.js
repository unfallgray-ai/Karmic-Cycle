// 仙种内景。剧情权限由调用处传入，试阅链接不会给当前角色补发记忆。
;(()=>{
 const storm=document.getElementById('storm'),panel=document.createElement('dialog')
 panel.id='lakeScene'
 panel.tabIndex=-1
 panel.setAttribute('aria-label','混元仙种内观')
 document.querySelector('main').append(panel)
 const crest='<svg class="crest" viewBox="0 0 64 64" fill="none" stroke="#f9d98e" stroke-width="1.3" aria-hidden="true"><circle cx="32" cy="32" r="27"/><circle cx="32" cy="32" r="23" stroke-dasharray="1 4"/><path d="M32 10C27 23 14 32 32 46C50 32 37 23 32 10Z" fill="#68d6cf55"/><path d="M32 45Q21 34 32 25Q43 34 32 45Z" fill="#ffde8e"/><path d="M7 34Q22 32 32 47Q42 32 57 34M14 44Q25 51 32 47Q39 51 50 44"/><path d="M32 1L35 6L32 11L29 6Z" fill="#ffdf99"/></svg>'
 const icons={play:'M7 4L20 12L7 20Z',pause:'M8 5V19M16 5V19',replay:'M4 10A8 8 0 1 1 5 17M4 4V10H10',next:'M6 5L16 12L6 19M18 5V19',prev:'M18 5L8 12L18 19M6 5V19',close:'M5 5L19 19M5 19L19 5',sound:'M3 9H7L12 5V19L7 15H3ZM16 8Q20 12 16 16M19 5Q25 12 19 19',mute:'M3 9H7L12 5V19L7 15H3ZM16 9L22 15M16 15L22 9',hide:'M3 9Q12 20 21 9M6 13L4 16M12 15V19M18 13L20 16'}
 const icon=n=>'<svg viewBox="0 0 24 24" aria-hidden="true"><path d="'+icons[n]+'"/></svg>'
 const control=(id,label,n)=>'<button id="lk'+id+'" aria-label="'+label+'" title="'+label+'">'+icon(n)+'</button>'
 // 山体和主河道固定。沿支流中心线推进水头，再从入水口向低地展开湖面。
 const landscape=`<svg class="valley" viewBox="0 0 1672 941" preserveAspectRatio="none" aria-hidden="true">
 <defs>
 <filter id="shoreEdge" x="-12%" y="-20%" width="124%" height="140%"><feGaussianBlur stdDeviation="4"/></filter>
 <mask id="wetMeadow" maskUnits="userSpaceOnUse" x="505" y="380" width="1000" height="269">
 <g filter="url(#shoreEdge)" fill="white"><path id="newRill" d="M536 415Q538 442 605 450T637 478Q627 501 742 502T870 510Q916 514 912 532L939 549" stroke="white" stroke-width="48" stroke-linecap="round" fill="none" pathLength="1" stroke-dasharray="1 1"/>
 <ellipse id="pool" cy="528" cx="911" rx="0" ry="0"/></g></mask></defs>
 <image href="剧情-河谷初貌-v01.png" width="1672" height="941"/>
 <image href="剧情-支流成湖-v01.png" width="1672" height="941" mask="url(#wetMeadow)"/>
 </svg><div class="shore"></div><svg class="mist" viewBox="0 0 1672 941" preserveAspectRatio="none" aria-hidden="true">
 <g id="lakeRings" fill="none" stroke="#fff7cd"><ellipse cx="568" cy="589"/><ellipse cx="568" cy="589"/></g></svg>`
 panel.innerHTML=landscape+'<div class="shade"></div><header>'+crest+'<strong>混元仙种</strong><small></small><button id="lkHide" title="隐去界面 H">'+icon('hide')+'隐去界面　H</button>'+control('Sound','静音','sound')+control('Close','退出内观','close')+'</header><div class="line" aria-live="polite"><div class="speaker"></div><h2></h2></div><div class="track"><input type="range" min="0" step="0.1" value="0" aria-label="回看进度"></div><footer><div class="rail"></div><span class="time"></span>'+control('Prev','上一段','prev')+control('Play','播放','play')+control('Next','下一段','next')+'</footer><button class="returnView" aria-label="恢复界面"></button>'
 const q=selector=>panel.querySelector(selector),btn=id=>q('#lk'+id),progress=q('input')
 const full=[
  [0,'title','仙种内景','你没有想过'],
  [3.4,'voice','东皇太一','这里的水势，与你最初安排的不一样了。'],
  [7.8,'reply','你','嗯。'],
  [9.7,'voice','东皇太一','不改回来？'],
  [12.4,'still'],
  [14,'hint','山谷','一脉水流绕过山石，向低处去了。'],
  [17.3,'still'],
  [21,'reply','你','这样也挺好的。'],
  [24.2,'still'],
  [26.1,'voice','东皇太一','这座湖，你以前想过吗？'],
  [29.8,'reply','你','没有。'],
  [32,'voice','东皇太一','那你为什么觉得好？'],
  [35.4,'still'],
  [39,'last','你','就是因为我没有想过。'],
  [42.4,'still'],
  [44.1,'reply','你','如果这里发生的所有事情，都是我提前安排好的。'],
  [48.9,'still'],
  [50.6,'reply','你','那我以后再来看它的时候，还有什么意思呢？'],
  [55.6,'still'],
  [61,'hint','湖畔','你似乎听见了一声很轻的笑。'],
  [65,'still']
 ]
 const ordinary=[
  [0,'title','仙种内景','山谷水势'],
  [3,'hint','上游','一线水流漫过了原来的河岸。'],
  [6,'still'],
  [8,'hint','河湾','水流绕过山石，汇入低地。'],
  [12,'still'],
  [15,'hint','湖畔','一座小湖映着山间的云。'],
  [19,'still']
 ]
 const reduced=matchMedia('(prefers-reduced-motion: reduce)')
 const clip=new Audio()
 clip.preload='auto'
 clip.volume=.85
 let special=false,playing=false,muted=false,current=0,duration=0,cues=[],chapters=[],lastCue=-1,lastPart=-1,frame=0,stamp=0
 const clamp=x=>Math.min(1,Math.max(0,x))
 const clock=t=>String(Math.floor(t/60)).padStart(2,'0')+':'+String(Math.floor(t%60)).padStart(2,'0')
 function soundButton(){
  const label=muted?'开启声音':'静音'
  btn('Sound').innerHTML=icon(muted?'mute':'sound')
  btn('Sound').setAttribute('aria-label',label)
  btn('Sound').title=label
  btn('Sound').setAttribute('aria-pressed',String(muted))
 }
 function syncSound(){
  const offset=current-60.85
  if(!special||!playing||muted||offset<0||offset>=3.4){
   if(!clip.paused)clip.pause()
   return
  }
  if(clip.paused){
   clip.currentTime=offset
   clip.play().catch(e=>{if(e.name!=='AbortError'){muted=true;soundButton()}})
  }else if(Math.abs(clip.currentTime-offset)>.18)clip.currentTime=offset
 }
 function paint(){
  const i=cues.findLastIndex(([t])=>t<=current),part=chapters.findLastIndex(([t])=>t<=current)
  if(i!==lastCue){
   const [,kind,speaker='',text='']=cues[i]
   q('.line').dataset.kind=kind
   q('.speaker').textContent=speaker
   q('h2').textContent=text
   lastCue=i
  }
  if(part!==lastPart){
   q('.rail').innerHTML=chapters.map(([,name],j)=>'<span class="'+(j===part?'now':j<part?'done':'')+'">'+name+'</span>').join('')
   lastPart=part
  }
  const t=special?current:current+6
  const flow=reduced.matches?Number(t>=13.6):.18*clamp((t-1.7)/5.6)+.82*clamp((t-11.8)/4.6)
  const fill=reduced.matches?Number(t>=18.6):clamp((t-16.1)/4.6)
  q('#newRill').style.strokeDashoffset=1-flow
  q('#newRill').style.opacity=clamp(flow*12)
  const pool=q('#pool')
  pool.setAttribute('cx',911+265*fill)
  pool.setAttribute('rx',319*fill)
  pool.setAttribute('ry',124*Math.sqrt(fill))
  const shore=reduced.matches?Number(t>=25):clamp((t-24)/1.85)
  q('.shore').style.opacity=shore
  q('#lakeRings').style.opacity=reduced.matches?0:shore
  if(shore&&!reduced.matches)q('#lakeRings').querySelectorAll('ellipse').forEach((ring,j)=>{
   const v=(current/5.8+j/2)%1
   ring.setAttribute('rx',20+v*188);ring.setAttribute('ry',3+v*22);ring.style.opacity=.42*Math.sin(Math.PI*v)
  })
  progress.value=current
  progress.style.setProperty('--at',current/duration*100+'%')
  q('.time').textContent=clock(current)+' / '+clock(duration)
  syncSound()
 }
 function tick(now){
  if(!panel.open||!playing)return
  current=Math.min(duration,current+Math.max(0,now-stamp)/1000)
  stamp=now
  if(current>=duration){run(false);return}
  paint()
  frame=requestAnimationFrame(tick)
 }
 function run(on){
  cancelAnimationFrame(frame)
  if(on&&current>=duration)current=0
  playing=on
  const label=playing?'暂停':current>=duration?'重看':current>0?'继续':'播放'
  btn('Play').innerHTML=icon(playing?'pause':current>=duration?'replay':'play')+label
  btn('Play').title=label
  btn('Play').setAttribute('aria-label',label)
  stamp=performance.now()
  paint()
  if(playing)frame=requestAnimationFrame(tick)
 }
 function move(to){
  current=Math.min(duration,Math.max(0,to))
  run(playing&&current<duration)
 }
 function jump(delta){
  const stops=cues.filter(([,kind])=>kind!=='still').map(([t])=>t)
  move(delta>0?(stops.find(t=>t>current+.1)??duration):(stops.findLast(t=>t<current-.4)??0))
 }
 function conceal(){
  panel.classList.toggle('clearView')
  panel.focus({preventScroll:true})
 }
 function open(context,at=0){
  special=context.taiyiMemory===true||context.taiyiContact===true
  cues=special?full:ordinary
  duration=special?67:21
  current=Math.min(duration,at)
  lastCue=lastPart=-1
  chapters=special?[[0,'观河'],[12.4,'分流'],[20.7,'成湖'],[25.8,'问答'],[55.6,'余音']]:[[0,'观河'],[6,'分流'],[14.7,'成湖']]
  panel.classList.remove('clearView')
  q('header small').textContent=special?'你没有想过':'山河内景'
  progress.max=duration
  btn('Sound').hidden=!special
  if(special&&!clip.src)clip.src='剧情-湖畔轻笑-v01.wav'
  soundButton()
  run(false)
  if(!panel.open)panel.showModal()
  panel.focus({preventScroll:true})
 }
 btn('Play').onclick=()=>run(!playing)
 btn('Prev').onclick=()=>jump(-1)
 btn('Next').onclick=()=>jump(1)
 btn('Hide').onclick=conceal
 q('.returnView').onclick=conceal
 btn('Sound').onclick=()=>{muted=!muted;soundButton();syncSound()}
 btn('Close').onclick=()=>panel.close()
 progress.oninput=()=>move(+progress.value)
 panel.onkeydown=e=>{
  e.stopPropagation()
  if(e.altKey||e.ctrlKey||e.metaKey)return
  if(e.key.toLowerCase()==='h'&&!e.repeat){e.preventDefault();conceal()}
  if(panel.classList.contains('clearView')&&e.key==='Escape'){e.preventDefault();conceal();return}
  if(e.code==='Space'){e.preventDefault();if(!e.repeat)run(!playing)}
  if(e.target!==progress&&['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();jump(e.key==='ArrowLeft'?-1:1)}
 }
 panel.onclose=()=>{playing=false;cancelAnimationFrame(frame);clip.pause()}
 document.addEventListener('visibilitychange',()=>{if(document.hidden&&panel.open&&playing)run(false)})
 // 仙种内观与内外相照共用同一判定。其他前世片段、修为、龙渊记录都不等于本段权限。
 function attach(){
  const section=storm?.querySelector('.sky section,.cosmos section')
  if(!section||section.querySelector('.lakeLink'))return
  const title=section.querySelector('h2')?.textContent
  if(!['仙种内观','内外相照'].includes(title))return
  const link=document.createElement('button'),bar=section.querySelector('footer')
  link.className='lakeLink';link.textContent='观河'
  link.onclick=()=>open(ascent)
  bar.insertBefore(link,bar.lastElementChild)
 }
 if(storm){
  new MutationObserver(attach).observe(storm,{childList:true})
  attach()
 }
 // 直达镜头仅为独立评审样例，数据不会写回角色。
 if(lakeEntry>=0){
  const sample={taiyiMemory:lakeEntry<=6,taiyiContact:lakeEntry===8}
  open(sample,[0,4,15.1,22,27,40,61,0,0][lakeEntry])
 }
})()
