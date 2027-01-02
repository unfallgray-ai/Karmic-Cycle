// 玄仙中品 · 《你再试一次》。练习和手记随这次修行保存，不借用院落授业篇的记录。
const teaChapters=['你再试一次','错在何处','茶案试法','两道灵光','再讲一次','授剑旧话','茶碗轻落','庭中八选','师徒手记','弟子自悟','独研来处']
const teaPaths=[
 ['继续向弟子请教','先后之间','你把手收了回来，请他从头再演一遍。这一次，你坐到了他刚才坐的地方。','向弟子请教两道力量先后经过同一处的道理。'],
 ['一同研究新的运转方式','两人各试一遍','你让水行慢了一点。他反过来，放慢了空间之力。两次都成了。你们把两种走法并排画在桌上。','共同试验两种次序，仍待在不同环境中复验。'],
 ['试着用于星辰创造','山川之间','你以茶水勾出一道河湾，想了想，在转弯处留了一点空隙。下一回，可以在山地试试。','拟将错开时序的办法用于星辰。尚未改变真实河道。'],
 ['记为师徒共同研究成果','同署一页','你写下自己的名字，又把笔递了过去。弟子愣了愣，挨着你的名字，写上了自己的。','师徒共同研究。弟子发现时序冲突，师父复验，两人共同整理。'],
 ['回忆当年教他学剑','那时他还小','当年练剑，那孩子把两道剑气送向同一片落叶。你让他把其中一道放慢一点。他追着落叶，一直试到了天黑。','回忆庭前授剑。弟子记得那句话。'],
 ['邀他同行，继续修炼','下一程','你问他哪一天得闲，愿不愿意陪你到山里走一趟。他说，先得把门中的事安排好。','已相邀，行期未定。'],
 ['放下功课，陪他喝茶','茶还温着','你拢起袖口，替他斟满了茶。往后很久，你们聊的都是这些年各自遇到的小事。','师徒在庭中喝了半日茶。'],
 ['向弟子道谢，回去修炼','临别一揖','“今日多谢了。”你向他郑重地行了一礼。他站起来，还没来得及应声，你已经笑了。','向弟子道谢，返回修炼处。']
]
const teaAlternative=['听他讲独自试验的经过','从一滴水开始','他说，檐下的两滴雨落在水缸里，相隔不过一瞬。后来他拿两道灵力反复试，才摸清了先后。','弟子独自观察、试验，悟出错开时序的办法。']
const teaOrder=['同时抵达','水行稍晚','空间稍晚']

function newTeaLesson(s){
 const taught=s.disciple.lessons.some(v=>v.pupil===s.disciple.id&&v.teacher==='沈行舟'&&v.skill==='双剑气错时'&&v.words==='让其中一道，晚一点。')
 return {taught,step:0,order:0,runs:[],collision:false,selected:0,record:null,muted:false}
}

function openTeaLesson(s){
 if(document.querySelector('#teaLesson[open]'))return
 if(!s.disciple||s.upper||s.core||!['record','news'].includes(s.page)||s.page==='news'&&s.news!==0)return
 const t=s.tea??=newTeaLesson(s)
 const d=document.createElement('dialog')
 d.id='teaLesson'
 d.tabIndex=-1
 d.setAttribute('aria-label','你再试一次')
 document.querySelector('main').append(d)
 const sound=new Audio('剧情-茶碗轻落-v01.wav')
 sound.volume=.5
 const paths=teaPaths.map((item,i)=>i===4&&!t.taught?teaAlternative:item)
 const reduced=matchMedia('(prefers-reduced-motion: reduce)')
 const find=q=>d.querySelector(q)
 let frame=0,rest=0,playing=false,quiet=false
 const icon='<svg viewBox="0 0 50 50" fill="none" stroke="currentColor" stroke-width="1.4" aria-hidden="true"><circle cx="25" cy="25" r="22"/><path d="M10 24Q25 31 40 24Q37 36 25 36Q13 36 10 24ZM10 24Q25 17 40 24M16 38H34M21 20Q15 16 22 12M28 18Q23 14 30 9"/></svg>'
 const texts=[
  ['庭中问道','你与弟子坐在院中。一壶茶还没凉，你已把那段功法演了好几遍。','把灵光展开'],
  ['沈行舟','看出什么了？','等他开口'],
  ['弟子','师父。<br>您这里……是不是弄错了？','听下去'],
  ['沈行舟','哪里？','看他指的地方'],
  ['弟子','您一直在尝试让这两股力量，同时到达这个位置。<br>可是……为什么一定要同时到呢？','试着慢一点'],
  null,
  ['弟子','师父？','抬起头'],
  ['沈行舟','刚才那一处。<br>你再给我讲讲。','等他回答'],
  ['弟子','好。','过了一会儿'],
  ['沈行舟','你是怎么发现的？','听他讲'],
  t.taught?['弟子','以前我学剑的时候。<br>总是想让两道剑气同时落在一个地方。','后来呢？']:['弟子','前些日子我坐在檐下，看雨滴落进水缸里。','后来呢？'],
  t.taught?['弟子','后来您告诉我。<br>让其中一道，晚一点。','放下茶碗']:['弟子','两圈水纹一前一后地荡开。我回去把两股灵力也这么试了试。','放下茶碗'],
  t.taught?['许多年以后','很久以前，他教过那个孩子的一句话。<br>在许多年以后，又被那个孩子，亲自教还给了他。','抬头看他']:['庭中片刻','原来，一场再平常不过的雨，<br>竟让他找到了你苦寻数万年的解法。','抬头看他']
 ]
 function stop(){
  cancelAnimationFrame(frame);clearTimeout(rest);sound.pause();sound.currentTime=0
  playing=false;quiet=false
 }
 function conceal(){
  d.classList.toggle('unseen')
  if(d.classList.contains('unseen'))d.focus()
 }
 function leave(){
  stop();d.close()
 }
 function record(){
  if(!t.record)t.record={title:paths[t.selected][1],choice:t.selected,age:s.age,orders:[...t.runs]}
  show(14)
 }
 function show(step){
  stop()
  t.step=step
  d.classList.remove('unseen')
  const wide=step>=13,table=step===5||step===12
  d.dataset.scene=table?'table':step>=8?'smile':'meeting'
  d.dataset.step=step
  const actions=[]
  function action(label,fn,cls='',extra=''){
   const id=actions.push(fn)-1
   return '<button class="'+cls+'" data-action="'+id+'" '+extra+'>'+label+'</button>'
  }
  const header='<div class="heading">'+icon+'<div>你再试一次<small>玄仙中品　·　'+(table?'茶案之前':'宗门庭院')+'</small></div></div>'
  const controls='<div class="utilities">'+action(t.muted?'开启声音':'静音',()=>{t.muted=!t.muted;sound.muted=t.muted;find(".sound").textContent=t.muted?'开启声音':'静音'},'sound')+action('隐去界面',conceal,'hideUI','title="按 H 隐藏或恢复界面"')+action('×',leave,'leave','aria-label="返回修炼"')+'</div>'
  let art='',content=''
  if(step===5){
   art=teaDiagram(t)
   const count=t.runs.length,done=count===4
   const desc=done?'第四次。两道灵光先后穿过，再没有一丝滞涩。':t.collision?'同一刻抵达，两股力量依旧相撞。试着让其中一道晚一点。':count?'先后经过，灵力自然而然地完成了转化。':'这个位置，空间与水行相持了数万年。试试改变它们抵达的先后。'
   const order=teaOrder.map((name,i)=>action(name,()=>{t.order=i;t.collision=false;show(5);d.querySelectorAll(".timing button")[i].focus()},'','aria-pressed="'+(i===t.order)+'"')).join('')
   const dots=Array.from({length:4},(_,i)=>'<i class="'+(i<count?'pass':'')+'"></i>').join('')
   content='<div class="experiment"><div><h2>两道灵光 <span aria-label="已成功 '+count+' 次">'+dots+'</span></h2><p role="status">'+desc+'</p></div><div class="timing">'+(done?'':order)+'</div>'+action(done?'看向弟子':count?'再试一次':'试着运转',done?()=>show(6):run,'primary')+'</div>'
  }else if(!wide){
   const [name,words,label]=texts[step]
   const speaker=name==='弟子'||name==='沈行舟'
   const phase=step<5?0:step<10?1:2
   const rail=['问道','复验','来处','回应'].map((str,i)=>'<span class="'+(i===phase?'active':'')+'">'+str+'</span>').join('')
   if(step>0&&step<5)art='<div class="glimpse">'+teaDiagram(t,true)+'</div>'
   content='<div class="speech"><div class="steps">'+rail+'</div><h2>'+name+'</h2><p>'+(speaker?'“'+words+'”':words)+'</p><footer>'+
    (step? action('上句',()=>show(step-1)):'')+action(label+'　›',()=>show(step+1),'primary')+'</footer></div>'
  }else if(step===13){
   const buttons=paths.map(([title],i)=>action('<i>'+'一二三四五六七八'[i]+'</i>'+title,()=>{t.selected=i;show(13);d.querySelectorAll(".repliesTea button")[i].focus()},'','aria-pressed="'+(t.selected===i)+'"')).join('')
   content='<section><small>山中一日　◇　'+(t.record?'回看其他选择':'茶还温着')+'</small><h2>庭中八事</h2><div class="repliesTea">'+buttons+'</div><p>'+paths[t.selected][3]+'</p><footer>'+action('重听来处',()=>show(9))+action(t.record?'预览回应':'就这样做',record,'primary')+'</footer></section>'
  }else if(step===14){
   const [,title,words]=paths[t.selected]
   content='<section class="answer"><small>'+(t.record.choice===t.selected?'师徒相对　◇　亲历':'试阅　◇　不改写手记')+'</small><h2>'+title+'</h2><p>'+words+'</p><footer>'+action('其他选择',()=>show(13))+action('师徒手记',()=>show(15))+action(t.selected===7?'道谢离开':'返回修炼',leave,'primary')+'</footer></section>'
  }else{
   const entry=t.record
   const row=(key,value)=>'<div class="item">'+key+'<strong>'+value+'</strong></div>'
   content='<section><small>修炼经历　◇　'+studyNum(entry.age)+' 岁</small><h2>师徒手记</h2>'+
    row('所遇瓶颈','水行与空间在同一处相冲')+row('发现者','弟子')+row('见解来处',t.taught?'沈行舟早年授剑':'弟子独自观雨、试验')+
    row('亲身验证','沈行舟　·　四次')+row('灵光次序',[1,2].map(i=>teaOrder[i]+' '+entry.orders.filter(k=>k===i).length+' 次').join('　'))+
    '<h3>'+entry.title+'</h3><p>'+paths[entry.choice][3]+'</p><small>这里记录的是运转时序。山地复试'+(s.tested?'已有独立实证。':'仍需另行完成。')+'</small>'+
    '<footer>'+action('回看经过',()=>{t.runs=[];t.order=0;t.collision=false;show(0)})+action('其他选择',()=>show(13))+action('返回修炼',leave,'primary')+'</footer></section>'
  }
  d.innerHTML=art+'<div class="shadeTea"></div>'+header+controls+content
  d.querySelectorAll('[data-action]').forEach(b=>b.onclick=()=>actions[+b.dataset.action]())
  if(d.open)d.focus()
  if(step===12&&d.open){
   quiet=true
   if(!t.muted){sound.muted=false;sound.play().catch(()=>{})}
   find('.speech').classList.add('pause')
   find('footer').inert=true
   rest=setTimeout(()=>{quiet=false;find('.speech').classList.remove('pause');find('footer').inert=false},1250)
  }
 }
 function run(){
  if(playing||t.runs.length>=4)return
  playing=true
  const shift=t.order,svg=find('.streams')
  const lines=[...svg.querySelectorAll('.channel')],lights=[...svg.querySelectorAll('.spark')]
  d.querySelectorAll('.experiment button').forEach(b=>b.disabled=true)
  svg.classList.add('running')
  const lengths=lines.map(line=>line.getTotalLength())
  // 两条曲线关于中线对称，弧长的中点就是茶案上的交会处。
  function animate(elapsed){
   lines.forEach((line,i)=>{
    const time=Math.min(1,Math.max(0,(elapsed-(shift===i+1?550:0))/1400))
    const pos=line.getPointAtLength(lengths[i]*time)
    lights[i].setAttribute('transform','translate('+pos.x+' '+pos.y+')')
    line.style.strokeDashoffset=1-time
   })
   svg.classList.toggle('clash',!shift&&elapsed>=650&&elapsed<1280)
  }
  const start=performance.now()
  function tick(now){
   if(!d.open||!playing)return
   const elapsed=reduced.matches?2050:now-start
   animate(elapsed)
   if(elapsed<(shift?2050:1300)){frame=requestAnimationFrame(tick);return}
   t.collision=!shift
   if(shift)t.runs.push(shift)
   const hidden=d.classList.contains('unseen')
   show(5)
   if(hidden)conceal()
  }
  tick(start)
 }
 function restore(){
  if(d.classList.contains('unseen'))conceal()
 }
 d.onkeydown=e=>{
  e.stopPropagation()
  if(e.altKey||e.ctrlKey||e.metaKey)return
  const hidden=d.classList.contains('unseen')
  if(e.key.toLowerCase()==='h'||hidden&&e.key==='Escape'){
   e.preventDefault()
   if(!e.repeat)conceal()
   return
  }
  if(hidden||quiet||playing)return
  if(e.target===d&&['Enter',' ','ArrowRight'].includes(e.key)){
   e.preventDefault()
   if(!e.repeat)find('.primary')?.click()
  }
 }
 d.addEventListener('click',e=>{if(e.target===d)restore()})
 d.oncancel=e=>{e.preventDefault();leave()}
 function onHide(){if(document.hidden)sound.pause()}
 document.addEventListener('visibilitychange',onHide)
 d.onclose=()=>{
  stop()
  document.removeEventListener('visibilitychange',onHide)
  d.remove()
  if($('storm').open&&ascent.high?.practice?.middle===s)studyView(s,s.page)
 }
 d.showModal()
 show(t.record?15:t.step)
}

function teaDiagram(t,small=false){
 const orbits=[56,64,104,111].map(r=>'<circle cx="400" cy="175" r="'+r+'"/>').join('')
 const strands=['M60 265 C200 370 300 225 400 175 S600 -20 740 85','M60 85 C200 -20 300 125 400 175 S600 370 740 265']
 const paths=strands.map((line,i)=>{
  const color=i?'#ffd788':'#89fff2'
  return '<g stroke="'+color+'" fill="none"><path d="'+line+'" opacity=".42" stroke-width="2"/><path class="channel" pathLength="1" d="'+line+'" stroke-width="3.5"/><circle cx="60" cy="'+(i?85:265)+'" r="5" fill="'+color+'"/><circle cx="740" cy="'+(i?265:85)+'" r="5" fill="'+color+'"/><g class="spark" fill="'+color+'"><circle r="19" opacity=".17"/><circle r="9" fill="white"/></g></g>'
 }).join('')
 const done=!small&&t.runs.length&&!t.collision
 const result=done?'先后相通':t.collision?'同时相冲':'交会处'
 return '<div class="motionTea"><svg aria-hidden="true" class="streams '+(t.collision?'clash':'')+'" viewBox="0 0 800 350"><g stroke="#ffdf9b" fill="none" stroke-width="1" opacity=".52">'+orbits+'<circle cx="400" cy="175" r="100" stroke-dasharray="1 5"/><path d="M400 46V304 M270 175H530" stroke-dasharray="3 7"/></g>'+paths+'<g class="junction"><circle fill="#ffe4a1" opacity=".19" cx="400" cy="175" r="20"/><path fill="'+(done?'#a3fff2':'#ffe2a3')+'" d="M400 157l4 14 14 4-14 4-4 14-4-14-14-4 14-4Z"/></g></svg>'+
  (small?'':'<span class="water">水行</span><span class="space">空间</span><span class="merge">'+result+'</span>')+'</div>'
}

// 直达入口只创建独立试阅记录。正常进入时完全取用当前弟子的经历。
;(()=>{
 const id=teaChapters.indexOf(entry)
 if(id<0)return
 startHigh()
 const s=newStudy(false)
 ascent.high.practice={middle:s,upper:newStudy(true),current:'middle'}
 if(id<9)s.disciple.lessons.push({teacher:'沈行舟',pupil:s.disciple.id,skill:'双剑气错时',words:'让其中一道，晚一点。'})
 const t=s.tea=newTeaLesson(s)
 t.step=[0,4,5,5,7,11,12,13,15,0,11][id]
 if(t.step>5)t.runs=[1,1,1,1]
 if(id===3){t.order=1;t.runs=[1,1]}
 if(id===8){t.selected=3;t.record={title:teaPaths[3][1],choice:3,age:s.age,orders:[...t.runs]}}
 studyView(s,'record')
 openTeaLesson(s)
})()
