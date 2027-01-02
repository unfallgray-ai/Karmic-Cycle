// 玄仙修行 · 三篇抉择，两段静观。叙事进度归属打开它的星辰或修行示例。
const yearsStories={
 water:{
  title:'不是我教的',place:'第一颗星辰 · 谷口村庄',art:'沟边老人',choice:'一场雨之后',
  lines:[
   ['三代水渠','村外','原想在这里布一座大阵，把汛期的洪水引走。多年后回来，村里却连水冲过的痕迹都找不到。'],
   ['三代水渠','一排石头','石头上没有一丝灵力。顺着它们往坡上走，草丛里露出了一条条沟。','trace'],
   ['沟边老人','沈行舟','这些是谁教你们修的？'],
   ['沟边老人','老人','教？　哪有人教。<br>以前发大水，大家就想办法往别处引。'],
   ['沟边老人','老人','那边那条沟，是我爷爷他们修的。<br>这边这几条，是我爹他们后来改的。'],
   ['沟边老人','沈行舟','那这一条呢？'],
   ['沟边老人','老人','这一条啊。<br>我昨天才想出来的。'],
   ['三代水渠','傍晚','你在山坡上坐了整整一天。雨落下来，水沿着沟慢慢散开，流向田地、湖泊和低洼处。','rain'],
   ['河谷初貌','混元仙种','你闭上眼睛。内景里那条一向不曾改道的河，水面微微动了一下。'],
   ['支流成湖','沈行舟','这一条……<br>不是我教的。']
  ],
  choices:[
   ['请教沟渠的修法','坡有多斜','老人折下两根草茎，比给你看沟底的落差。水走得太急会冲田，太缓又容易淤。'],
   ['帮老人做完今天的活','清沟','你接过锄头，把沟底最后一块硬泥挑了起来。他顺手把两旁的土拍实。'],
   ['带到别处的天地试试','换一处山势','你选了一处不同的坡地，准备试一试分流。到了那里，还得重新量过落差。'],
   ['研究水行与地势','水往低处走','你记下坡度、土质和三处出水口，打算到山地再试。'],
   ['暂且收起布阵的打算','未落下的阵石','你把阵石收回袖中，给新沟让出地方。'],
   ['和村民一起改进水渠','又挪了一块石头','照老人指的地方，你把石头往里挪了半掌。你们约好下场雨再来看。'],
   ['将三代人的贡献记入星辰纪事','三代开渠','祖辈垒石开沟，父辈改走支渠。老人昨天想出了将水引入洼地的新法。'],
   ['让村民继续尝试','留给下一场雨','你站到田埂边上。又有人拿来一把锄头，和老人商量起沟口该往哪边挪。']
  ]
 },
 blade:{
  title:'第一百零一式',place:'东大陆 · 山中学院',art:'学院问剑',choice:'剑招之外',
  lines:[
   ['山坡学剑','山坡上','几十万年前，你创过一套百式剑法，传给了弟子。今天，坡上的孩子们正练到你最熟悉的地方。'],
   ['山坡学剑','第一百式','剑势走尽。你记得，到这里就该结束了。你转身，刚要离开。','hundred'],
   ['山坡学剑','又是一声','孩子们的木剑又动了。顺着余势轻轻一转，剑已收回身侧。你停住了脚步。','sword'],
   ['学院问剑','老师','前辈也喜欢剑法？'],
   ['学院问剑','沈行舟','刚才最后那一剑。<br>叫什么？'],
   ['学院问剑','老师','第一百零一式。'],
   ['学院问剑','沈行舟','这套剑法，不是一共只有一百式吗？'],
   ['学院问剑','老师','最早的时候，好像是这样的。<br>后来有位前辈觉得，最后那一式使完以后，收剑有些不方便。'],
   ['学院问剑','老师','就又补了一式。'],
   ['山坡学剑','沈行舟','能不能劳烦你……<br>再教我一次？'],
   ['学院问剑','老师','前辈，这只是一套给孩子们入门用的剑法。'],
   ['学院问剑','沈行舟','我知道。前面那一百式，我都会。<br>就差最后这一式了。']
  ],
  choices:[
   ['跟着老师学最后一式','从收势学起','老师放慢了手腕上的动作。你站在队尾，跟着他练了一遍。'],
   ['和孩子们从头练起','从第一式开始','你向旁边挪了半步，给小弟子腾出地方。第一式，起剑。'],
   ['打听补剑之人的来历','寻访补式者','老师只记得是位前辈。你抄下旧讲义的出处，姓名还得另查。'],
   ['比较两个版本','百式之后','你按记忆重演原来的结尾，又试了试学院的收势。后人顺着剑尖的去势，替手腕省了一分力。'],
   ['将当年的原稿交给学院','原稿归院','你把旧稿交到老师手里。百式之后，留给后来人续写。'],
   ['亲自说出自己的身份','亲口相告','你告诉老师，最初的一百式出自你手。说罢，你又请他把新添的那一式放慢些。'],
   ['隐去身份，留下求学','一名普通学生','你没有说出自己的名字。老师给你找来一柄木剑，你便在孩子们身后站好。'],
   ['沿着新一式继续推演','未完的一剑','你记下后人改过的收势，试着从那里再起一剑。新招还没有定形。']
  ]
 },
 peach:{
  title:'今天不闭关',place:'洞府外 · 桃熟时节',art:'一篮熟桃',choice:'明天呢',
  lines:[
   ['一篮熟桃','故人','都准备好了？'],
   ['一篮熟桃','沈行舟','嗯。'],
   ['一篮熟桃','故人','这次要多久？'],
   ['一篮熟桃','沈行舟','顺利的话。<br>大概三万年。'],
   ['一篮熟桃','故人','那正好。<br>今年的桃子熟了。走之前，吃一个吧。'],
   ['一篮熟桃','沈行舟','明天呢？'],
   ['一篮熟桃','故人','什么？'],
   ['一篮熟桃','沈行舟','明天有什么事情？'],
   ['一篮熟桃','故人','没什么。大概去河边走走。<br>再把剩下的桃子摘回来。']
  ],
  choices:[
   ['照原计划进入闭关','照常入关','你接过桃子，道了声谢。洞府的阵法仍在运转，原定的三万年计划开始了。'],
   ['推迟一天','明天再说','你把入关的日子往后挪了一天。余下的时光，留给今天。'],
   ['等今年的桃子全部成熟','等桃熟','枝头还有几颗青桃。等最后一颗也熟了，再定入关的日子。'],
   ['一起去河边走走','走到河湾','第二天，你们沿着河水走出了很远。回头时，洞府已经看不见了。'],
   ['一起摘完剩下的桃子','一篮又一篮','隔天清晨，你伸手攀下高处的枝条。她扶着竹篮，等你把最后一颗桃子放进去。'],
   ['改为短期修炼','短修百年','你把这一回的期限改成一百年。入关前，还可以重新检查准备。'],
   ['邀她一起研究功法','把蒲团挪近些','你问她要不要一起看看手里的功法。她把竹篮放到一旁，先翻开第一页。'],
   ['暂时放弃这次计划','今日无事','你收起这次闭关的安排。下次要在这里坐上多久，等想好了再说。']
  ]
 },
 slow:{
  title:'你走得太慢了',place:'混元仙种 · 新河之畔',art:'行至水穷',
  lines:[
   ['内景','一条新的河流正从山间穿过。你没有回头。'],
   ['东皇太一','你走得太慢了。'],['沈行舟','是吗？'],
   ['东皇太一','以你如今的根基。<br>原本可以更早走到这里。'],['沈行舟','我知道。'],
   ['东皇太一','那为什么还要花这么多时间，去做那些事情？'],
   ['那些事情','陪一个人走完最后一段路。修复一座快被遗忘的村庄。<br>教一个孩子练剑。等一场不知道何时会落下的雨。'],
   ['沈行舟','你以前。<br>走得很快吗？'],['东皇太一','很快。'],
   ['沈行舟','那你还记得。<br>一路上，都看见过些什么吗？'],
   ['山间','那个声音很久都没有再次响起。你低头看着山间缓缓流动的河水。'],
   ['沈行舟','我也想走到你曾经到过的地方。'],
   ['沈行舟','只是这一次。'],['沈行舟','我还想记得，自己是怎么走过去的。'],
   ['东皇太一','那就慢些吧。']
  ].map(([who,text],i)=>['行至水穷',who,text,'',i===14?3000:i>=11?1050:0])
 },
 still:{
  title:'原来如此',place:'稳固之前 · 真实星辰',art:'山河如故',
  lines:[
   ['支流成湖','山川之间','你正想再改一次五行循环，却发现那片失衡的山林已经渐渐恢复了。'],
   ['山河如故','草木与水','草木改变了水流。水流滋养土地，土里的灵气又回到山林。<br>这一切，都没有你的参与。'],
   ['河谷初貌','混元仙种','你闭上眼睛。那些曾要反复调和的五行灵光，已经有了各自的去处。','elements'],
   ['山河如故','睁开眼睛','山还在，水还在。松枝上的鸟儿，连翅膀也没动一下。']
  ]
 }
}

const handover=[
 ['学院问剑','原稿末页','他一页页翻到最后。你的手指停在第一百式的末尾。','folio'],
 ['学院问剑','老师','这……<br>您是……','signature'],
 ['学院问剑','沈行舟','你看。<br>这里确实少了一式。','signature']
]
const beforePeaches=[
 ['一篮熟桃','洞府门前','你低头看了看手里的桃子，抬手停下阵法。'],
 ['一篮熟桃','故人','怎么了？'],['一篮熟桃','沈行舟','今天不闭关了。'],
 ['一篮熟桃','故人','为什么？'],['一篮熟桃','沈行舟','你咬了一口桃子。<br>“突然想起来。我好像很久没有和你一起摘过桃子了。”']
]
const swordStill=[
 ['一剑归风','风起','你重新走了一遍自己的剑路。山风忽然转了方向。'],
 ['一剑归风','剑意相随','你借着来风收剑。剑身停稳，乱飞的落叶轻轻落回了地上。','sword']
]


function yearsState(s,key){
 s.steps??={}
 return s.steps[key]??={pos:0,mode:'story',selected:0,trace:0,record:null,extra:0,muted:false}
}
function yearsDecision(s,key,t){
 const choice=t.selected,manual=s.manual
 if(t.record)return
 const title=yearsStories[key].choices[choice][1]
 const result=t.record={choice,title,age:s.age,year:s.year,source:'',follow:''}
 if(key==='water'){
  result.source='祖辈垒石开沟　·　父辈改渠　·　老人新挖支沟'
  if(choice===6){
   const entry=[s.year||s.age,1,'村民三代开渠。祖辈垒石，父辈改渠，老人新开低洼地支沟。']
   if(s.events)s.events.unshift(entry)
   else (s.starHistory??=[]).unshift(entry)
  }
  result.follow=choice===6?'已记入星辰纪事 · 老人转述':'村民的办法仍须因地制宜，未计作本人实证。'
  if(choice===4)s.arrayDeferred=true
 }else if(key==='blade'){
  result.source='前百式 · 沈行舟　／　补式 · '+manual.addedBy
  if(choice===4){
   result.recognized=manual.identified
   manual.holder='东大陆学院'
  }
  result.follow=choice===4?(result.recognized?'原稿归院 · 老师认出落款':'原稿归院 · 老师未认出落款'):
   choice===5?'亲自说明身份 · 原稿未转交':choice===6?'以普通求学者的身份留下':'第一百零一式仍归后人所创。'
 }else{
  const c=s.companion
  result.source='原计划 · 三万年'
  const arrangements=['照常入关','推迟一天','候桃全熟','同游河畔','共摘余桃','改为百年','邀请同研','撤下本次安排']
  result.follow=arrangements[choice]
  s.arrangement=result.follow
  // 只在下一次计划前推进这段日常，短暂停留不计成整年。
  s.planHold=({1:'待到明日',2:'等桃熟透',7:'另立计划'})[choice]
  if(choice===0){
   result.next=studyAdvance(s)
   result.follow+='　·　实际经过 '+studyYears(s.run.spent)
  }else if(choice===5)s.duration=100

  if(c.promise){
   c.promiseResult=choice===4?'已一同摘桃':choice===0?'未赴摘桃之约':'摘桃之约仍待履行'
   result.follow+='　·　'+c.promiseResult
  }
 }
 if(!s.events)(s.journal??=[]).push({key,title,source:result.source,follow:result.follow})
}
function openYearsStory(s,key,initial=false){
 if(!canVisitYears(s,key)||document.querySelector('#yearStory[open]'))return
 const t=yearsState(s,key),book=yearsStories[key],d=document.createElement('dialog')
 const isSword=s.route==='sword'&&key==='still',lines=isSword?swordStill:book.lines
 const sound=new Audio()
 let current='',timer=0,waiting=false
 d.id='yearStory';d.tabIndex=-1
 d.setAttribute('aria-label',book.title)
 document.querySelector('main').append(d)
 const find=q=>d.querySelector(q)
 const glyphs={
  water:'M5 17Q12 7 21 17T37 17 M5 24Q12 14 21 24T37 24 M5 31Q12 21 21 31T37 31',
  blade:'M9 33L16 26 M10 21L21 32 M14 25L30 6L36 5L35 11L18 29 M8 31L11 34',
  peach:'M21 15C32 8 41 26 21 36C1 26 10 8 21 15ZM21 15Q18 4 9 7Q13 14 21 15L25 6',
  slow:'M6 31L16 12L22 23L27 16L36 31ZM23 10h5M25.5 7.5v5',
  still:'M21 5L25 17L37 21L25 25L21 37L17 25L5 21L17 17Z'
 }
 function cue(name='',loop=false){
  if(current===name&&loop&&!sound.paused)return
  sound.pause();current=name
  if(!name||t.muted||document.hidden)return
  sound.src='剧情-'+name+'-v01.wav';sound.loop=loop
  sound.volume=name==='洞府阵声' ? .13 : .35
  sound.play().catch(()=>{})
 }
 function hideSound(){if(document.hidden)sound.pause()}
 document.addEventListener('visibilitychange',hideSound)
 function leave(){
  if(!d.open)return
  clearTimeout(timer);cue();document.removeEventListener('visibilitychange',hideSound)
  d.close();d.remove()
  if(s.events){worldView(s.page);return}
  if(key==='still')s.quietMuted=t.muted
  const destination=t.record?.next
  if(destination){
   delete t.record.next
   studyView(s,destination)
  }else if(key==='peach'&&t.record)studyView(s,'record')
  else studyView(s,s.page)
 }
 function go(mode,pos){
  if(pos!==undefined)t.pos=pos
  t.mode=mode;render()
 }
 function isAvailable(i){
  return key!=='blade'||i!==4||s.manual.holder==='沈行舟'||t.record?.choice===4
 }
 function choose(){
  if(!isAvailable(t.selected))return
  yearsDecision(s,key,t)
  t.extra=0
  go(extraLines().length?'extra':'outcome')
 }
 function extraLines(){
  if(key==='blade'&&t.selected===4)return t.record.recognized?handover:handover.slice(0,1)
  if(key==='peach'&&t.selected===4)return beforePeaches
  return []
 }
 function render(){
  clearTimeout(timer);waiting=false
  const actions=[]
  const button=(text,fn,cls='',attrs='')=>{
   const index=actions.push(fn)-1
   return '<button class="'+cls+'" data-key="'+index+'" '+attrs+'>'+text+'</button>'
  }
  const advance=(text,fn)=>button(text+'　›',fn,'primary')
  const rail=(items,on)=>'<div class="yearRail">'+items.map((v,i)=>'<span class="'+(i===on?'on':'')+'">'+v+'</span>').join('')+'</div>'
  const card=(label,title,inner,footer)=>'<section><small>'+label+'</small><h2>'+title+'</h2>'+inner+'<footer>'+footer+'</footer></section>'
  const row=(k,v)=>'<div class="yearRow">'+k+'<strong>'+v+'</strong></div>'
  let scene=book.art,content='',special='',effect='',loop=false,delay=0
  const preview=t.record&&t.selected!==t.record.choice
  if(t.mode==='story'||t.mode==='extra'){
   const extra=t.mode==='extra',list=extra?extraLines():lines,index=extra?t.extra:t.pos
   const [art,name,words,mark,hold]=list[index]
   scene=art;delay=hold||0
   const last=index===list.length-1
   const speaker=['沈行舟','东皇太一','老师','老人','故人'].includes(name)&&!words.includes('“')
   function navigate(delta){
    if(extra){
     if(index+delta<0)return go('choose')
     t.extra+=delta
     return go(t.extra===list.length?'outcome':'extra')
    }
    if(!last||delta<0)return go('story',index+delta)
    if(book.choices)return go('choose')
    if(key==='slow')t.heard=true

    t.pos=0;leave()
   }
   const progress=extra?rail(['选择','回应','回顾'],1):key==='slow'?rail(['河畔','旧事','今生'],index<6?0:index<11?1:2):
    key==='still'?rail(isSword?['出剑','归势']:['山林','水流','内景','睁眼'],index):
    rail(key==='water'?['循石','问渠','听雨']:key==='blade'?['百式','补式','求学']:['来客','熟桃','明天'],
     key==='water'?(index<2?0:index<7?1:2):key==='blade'?(index<2?0:index<9?1:2):index<4?0:index<6?1:2)
   let label=last?(extra?'看看后来':book.choices?'做出选择':key==='still'?'回到稳固':'回到此刻'):'继续'
   if(mark==='trace'){
    const sites=[['垒石',39,43],['支渠',17,48],['新沟',55,65]]
    special=sites.map(([tag,x,y],i)=>'<div class="yearPin" style="left:'+x+'%;top:'+y+'%">'+button((t.trace>i?'◆ ':'◇ ')+tag,()=>{if(t.trace===i){t.trace++;render()}},'','aria-pressed="'+(t.trace>i)+'" '+(t.trace===i?'':'disabled'))+'</div>').join('')
    label=t.trace<3?'察看'+sites[t.trace][0]:'去见老人'
   }
   if(mark==='rain'){
    special='<svg viewBox="0 0 1000 563" class="channels"><path d="M265 99Q348 125 323 172Q351 210 388 301L259 288Q55 275 60 235L101 211M388 301Q489 322 724 292T859 264M388 301Q517 348 570 386T671 550"/></svg>'
    effect='沟渠分水';loop=true
   }
   if(mark==='hundred')label='转身离开'
   if(mark==='sword')effect='木剑归势'
   if(mark==='folio'||mark==='signature'){
    special='<div class="colophon"><span>旧稿　·　末页</span><b>第一百式</b><i>百式终</i><em>沈行舟</em></div>'
    if(mark==='folio')effect='旧谱翻页'
   }
   if(key==='peach'&&!extra){effect='洞府阵声';loop=true}
   if(key==='still'&&!isSword){
    effect='溪声留鸟';loop=true
    if(mark==='elements'){
     special='<div class="wuxing"><svg viewBox="0 0 200 200"><circle cx="100" cy="100" r="80"/><path d="M100 20L147 165L24 75L176 75L53 165Z"/></svg>'+
      ['木','火','土','金','水'].map((x,i)=>'<span style="left:'+(50+40*Math.sin(i*1.2566))+'%;top:'+(50-40*Math.cos(i*1.2566))+'%">'+x+'</span>').join('')+'</div>'
    }
   }
   const hints=['先看看上游的石头。','旧石间长满了苔藓。看一看田埂旁的支渠。','支渠改过几处弯。低处的土还是湿的。','新挖的沟很浅。有人正在另一头清泥。']
   const body=mark==='trace'?hints[t.trace]:speaker?'“'+words+'”':words
   const forward=mark==='trace'&&t.trace<3?()=>{t.trace++;render()}:()=>navigate(1)
   content='<article>'+progress+'<h2>'+name+'</h2><p>'+body+'</p><footer>'+
    (index||extra?button('上句',()=>navigate(-1)):'')+advance(label,forward)+'</footer></article>'
  }else if(t.mode==='choose'){
   const opts=book.choices.map(([label],i)=>button('<i>'+'一二三四五六七八'[i]+'</i>'+label,()=>{
    t.selected=i;render();find('[aria-pressed=true]').focus({preventScroll:true})
   },'reply','aria-pressed="'+(i===t.selected)+'" '+(isAvailable(i)?'':'disabled title="原稿已不在手中"'))).join('')
   const hint=key==='water'?'村里三代人的办法，换处山势还得亲自试过。':
    key==='blade'?(s.manual.holder==='遗失'?'原稿已失，无法交还。':t.selected===4?'交还原稿后由学院保管，能否辨认落款还要看老师。':'前一百式由你创制。最后的收剑，是后来人补的。'):
    s.companion.promise?'你已答应明早陪她摘桃。照常入关会错过这次约定。':'洞府阵法还在运转，原定闭关三万年。'
   content=card(t.record?'回看　◇　保留初选':book.place,book.choice,'<div class="yearOptions">'+opts+'</div><p>'+hint+'</p>',
    button('回看经过',()=>go('story',0))+advance(t.record?'预览回应':'就这样做',choose))
   if(key==='peach'){effect='洞府阵声';loop=true}
  }else if(t.mode==='outcome'){
   const [,title,words]=book.choices[t.selected]
   if(key==='peach'){
    if(t.selected===4)scene='并肩摘桃'
    if(t.selected===3)scene='初生河湾'
    if(t.selected===0){scene='心境-独坐听竹';effect='洞府阵声';loop=true}
   }
   if(key==='water'&&t.selected===7)scene='三代水渠'
   if(key==='blade'&&[0,1,7].includes(t.selected))scene='山坡学剑'
   content=card(preview?'分支试阅　◇　不写入行迹':'亲历　◇　'+book.title,title,'<p class="long">'+words+'</p><small>'+(preview?'仍保留最初的决定。':t.record.follow)+'</small>',
     button('其他选择',()=>go('choose'))+button('查看行迹',()=>go('record'))+advance('返回',leave))
  }else{
   const r=t.record
   if(key==='peach'&&r.choice===4)scene='并肩摘桃'
   const events=key==='water'?row('祖辈','垒起石沟，引开洪水')+row('父辈','调整支渠，分水入田')+row('老人','昨日新挖一沟，通往洼地'):
    key==='blade'?row('百式创制','沈行舟')+row('传承','弟子传习 · 学院沿用')+row('收剑补式',s.manual.addedBy)+row('原稿去向',s.manual.holder):
    row('本来打算','闭关三万年')+row('重要约定',s.companion.promiseResult||'无先约')
   content=card((r.age?studyNum(r.age)+' 岁':'星辰第 '+studyNum(r.year)+' 年')+'　◇　'+book.place,'此生行迹',events+'<h3>'+r.title+'</h3><p>'+book.choices[r.choice][2]+'</p><small>'+r.follow+'</small>',
    button('回看经过',()=>go('story',0))+button('其他选择',()=>go('choose'))+advance('返回',leave))
  }

  const tools=button(t.muted?'开启声音':'静音',()=>{
   t.muted=!t.muted
   if(t.muted)sound.pause()
   else if(loop)cue(effect,true)
   find('.mute').textContent=t.muted?'开启声音':'静音'
  },'mute')+button('隐去界面',()=>conceal(),'hide')+
   (t.mode==='story'&&book.choices?button('跳至选择',()=>go('choose'),'skip'):'')+button('×',leave,'exit','aria-label="返回修行"')
  d.style.backgroundImage='url("'+(scene.startsWith('心境')?'':'剧情-')+scene+'-v01.png")'
  d.classList.toggle('side',content.startsWith('<section'))
  d.dataset.mode=t.mode
  d.innerHTML='<div class="veil"></div>'+special+'<header><svg viewBox="0 0 42 42"><circle cx="21" cy="21" r="20"/><path d="'+glyphs[key]+'"/></svg><div>'+book.title+'<small>'+(isSword?'独行剑道':book.place)+'</small></div></header><div class="yearTools">'+tools+'</div>'+content
  d.querySelectorAll('[data-key]').forEach(b=>b.onclick=()=>actions[+b.dataset.key]())
  d.focus({preventScroll:true})
  cue(effect,loop)
  if(delay){
   const a=find('article')
   waiting=true;a.classList.add('waiting');a.inert=true
   timer=setTimeout(()=>{a.classList.remove('waiting');a.inert=false;waiting=false},delay)
  }
 }
 function conceal(){d.classList.toggle('hiddenView');d.focus()}
 d.onclick=e=>{if(e.target===d&&d.classList.contains('hiddenView'))conceal()}
 d.onkeydown=e=>{
  e.stopPropagation()
  if(e.altKey||e.metaKey||e.ctrlKey)return
  const hidden=d.classList.contains('hiddenView')
  if(e.key.toLowerCase()==='h'||hidden&&e.key==='Escape'){e.preventDefault();if(!e.repeat)conceal();return}
  if(hidden||waiting)return
  if(e.target===d&&['ArrowRight',' ','Enter'].includes(e.key)){
   e.preventDefault();if(!e.repeat)find('.primary')?.click()
  }
  if(e.key==='ArrowLeft'&&t.mode==='story'&&t.pos>0){e.preventDefault();go('story',t.pos-1)}
 }
 d.oncancel=e=>{e.preventDefault();leave()}
 if(key==='still'&&s.quietMuted!==undefined)t.muted=s.quietMuted
 if(t.record&&!initial)t.mode='record'
 d.showModal();render()
}

// 以下直达入口只创建当页示例。已有的修行、星辰和功法均不从其他试阅窗口读取。
const yearDemos={
 water:['不是我教的','沿石而上','三代开沟','昨日新沟','雨落分渠','内景新支','沟渠八选','三代纪事'],
 blade:['第一百零一式','百式已尽','多出一剑','学院问剑','再教一遍','剑法八选','末页落款','交稿未识','自述身份','匿名求学','原稿遗失','剑法沿革'],
 peach:['今天不闭关','桃子熟了','明天呢','桃下八选','如期入关','暂缓一日','停下阵法','并肩摘桃','摘桃之约','桃园手记'],
 slow:['你走得太慢了','沿途所见','今生所愿','那就慢些吧','前世交流','暂缓无声'],
 still:['山林自运','五行自运','枝头依旧','剑道稳固','剑道圆满','剑道准备']
}
;(()=>{
 const key=Object.keys(yearDemos).find(k=>yearDemos[k].includes(entry))
 if(!key)return
 const i=yearDemos[key].indexOf(entry)
 startHigh()
 const upper=key==='slow'||key==='still',s=newStudy(upper),t=yearsState(s,key)
 ascent.high.practice={middle:upper?newStudy(false):s,upper:upper?s:newStudy(true),current:upper?'upper':'middle'}
 let page='record'
 const preview=(pick,mode='outcome')=>{
  t.selected=pick;yearsDecision(s,key,t);t.mode=mode
 }
 if(key==='water'){
  t.pos=[0,1,4,6,7,9,9,9][i];t.trace=i>1?3:0
  if(i===6)t.mode='choose'
  if(i===7)preview(6,'record')
 }
 if(key==='blade'){
  t.pos=[0,1,2,3,11][i]??11
  if(i===5||i===10)t.mode='choose'
  if(i===6){preview(4,'extra');t.extra=1}
  if(i===7){s.manual.identified=false;preview(4)}
  if(i===8)preview(5)
  if(i===9)preview(6)
  if(i===10)s.manual.holder='遗失'
  if(i===11)preview(4,'record')
 }
 if(key==='peach'){
  s.duration=30000;page='check';t.pos=[0,4,5][i]??8
  if(i===3||i===8)t.mode='choose'
  if(i>=8)s.companion.promise=true
  if(i===4)preview(0)
  if(i===5)preview(1)
  if(i===6)preview(4,'extra')
  if(i===7||i===9)preview(4,i===9?'record':'outcome')
 }
 if(key==='slow'){
  page='defer';s.slowMemory=i<4;s.slowContact=i===4;t.pos=[0,9,13,14,1,0][i]
 }
 if(key==='still'){
  if(i>=3){s.route='sword';s.swordProven=true}
  if(i===5)page='ready'
  else{studyBreak(s);page='core';t.pos=[0,2,3,1,1][i]}
  if(i===4){studySettle(s);page='quiet'}
 }
 studyView(s,page)
 if((key==='slow'&&i===5)||(key==='still'&&i>=4))return
 openYearsStory(s,key,true)
})()
