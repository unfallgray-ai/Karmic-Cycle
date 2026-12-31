// 《门的另一边》可独立试阅，也可从已有城镇的星辰进入。
;(()=>{
 const host=document.querySelector('main'),panel=document.createElement('dialog')
 panel.id='hillGate'
 panel.setAttribute('aria-labelledby','gateTitle')
 panel.tabIndex=-1
 host.append(panel)
 panel.onkeydown=e=>e.stopPropagation()
 panel.onclose=()=>{
  if(w!==own&&w.page==='history'&&storm.open)worldView('history')
 }
 const scenes='../02｜场景美术/',gate='剧情-后山石门-v01',town=scenes+'08-东大陆-雾谷药渡-v01',road=scenes+'村口-商队驻扎-v02'
 const marks=[
  ['一','师祖 · 风化的圆刻','最早的一圈刻痕已经长满了青苔。有人把每年星移的方位，一笔一笔刻在这里。','“再前面，是我师父的师父。”',9,38],
  ['二','师父 · 折返的线','旧星图旁多了一道折线。接近门心的地方，石面被反复磨平，又刻了十几遍。','“前面那些是我师父写的。”',52,48],
  ['三','青年 · 未完的手稿','卷角压着一把断凿。前两代的推演都被誊了下来，末尾还有几笔墨迹未干。','“这些都是你写的？”\n青年摇了摇头。',7,68]
 ]
 // 路径只承诺当下可以确定的事。后来见闻单列来源。
 const replies=[
  ['直接打开石门','打开石门','石门向外开启。你往旁边让了一步，青年却仍站在原地。','居民可自行出走','你打开石门，让居民自行决定去留。','次日 · 亲历','第一个脚印','天刚亮，青年背着一个小包袱走过石门。老人把干粮塞给他，站在门里，直到他走出很远。','青年率先离开',road],
  ['教授开启之法','把最后一笔交给他','你示范了最后一道阵纹，又将门心复原。青年接过石笔，从头推了一遍。','已授法 · 门仍闭合','你把重启石门的方法教给了青年。','翌年 · 亲历','另一只手','这一回，你站在台阶下。青年独自点亮了整座门阵。他回身朝师父的刻痕行了一礼，跨过了门槛。','青年自行开门离开',road],
  ['先说外界实情','先把路说清楚','你把自己走过的那段路画给他看。山下驿道已经通了，北面的渡口仍毁在水里。','已知路况 · 暂未开门','你说明了外界的路况与尚存的危险。','三月后 · 转述','一张新图','茶摊老人说，青年带着地图挨家问过，想找一位还记得旧渡口的船工。一行人还在准备。','筹备出行 · 门仍闭合',town],
  ['陪他走第一程','同行一程','青年回家告别。你在门前等到日出，同他一道穿过石门。门在身后合拢。','两人已出 · 单次通行','你陪青年第一次走入大世界。','七日后 · 亲历','各走一程','到了驿道岔口，青年说自己认得路了。他取出一封家书，请你回去时捎给爹娘。','青年独自上路',road],
  ['请全镇共议','让每个人都能开口','你把会议地点定在桥头。想走的人和想留下的人都能来，议定前石门照旧。','待居民商议','你把是否开放石门交给居民共同商议。','半月后 · 亲历','桥头灯火','有人愿意领路，有人担心灾祸跟着回来。散会前，他们议定先推两人去探路，等人回来再议。','议定探路 · 尚未启程',town],
  ['设立申请通道','留下出行的办法','你在门侧留下出行阵契。居民可以自己提出离开的请求，每人单独查验。','可自主申请 · 逐人放行','你为居民设立了自主申请出走的通道。','十日后 · 亲历','第一份申请','阵契上最先亮起的是药铺掌柜的名字。她想带着药方去找一味失传的药，青年还在替她描图。','首份申请待查验',town],
  ['先处理外患','待山路重通','你答应先去处理外界的危险。门暂时封着，石门旁仍留有联系外界的阵纹。','暂缓开放 · 待复查','你暂缓开放石门，先去处理外患。','入冬前 · 亲历','山路重通','你清理了山道上的乱石，捎信给镇里。青年在石门边添了一个记号，等你回来一起查验。','外患已缓 · 尚未放行',gate],
  ['拒绝开放','石门依然紧闭','你收回了手。青年低头拾起石笔，拉过手稿，在空白处另起了一行。','拒绝开放 · 研究继续','你拒绝开放。青年重新拾起了石笔。','十年后 · 亲历','绕过封锁','石壁上多了一整片逆向推演。青年已不再等你传授方法，他想自己破开当年留下的封锁。','转研破阵 · 尚未离开',gate]
 ]
 const alternatives=[
  replies[7].slice(5,10),
  ['三十年后 · 转述','门外来信','据守门人说，那位青年推演出了另一种开门之法。寄来的第一封信上，画着一座从未见过的山。','青年自行破阵出走',road],
  ['多年后 · 转述','最后一册手稿','他的弟子说，师父终其一生也没能打开石门。归档的最后一册手稿上，末页仍留了一半空白。','终生未果 · 手稿留存',gate]
 ]
 const light='<div class="shine" aria-hidden="true"><svg viewBox="0 0 200 200" fill="none" stroke="#88ffd9"><circle cx="100" cy="100" r="69" stroke-width="2"/><circle cx="100" cy="100" r="57"/><circle cx="100" cy="100" r="82" stroke-width="5" stroke-dasharray="1 7"/><path d="M100 15L124 76L185 100L124 124L100 185L76 124L15 100L76 76Z M100 31L169 100L100 169L31 100Z"/><circle cx="100" cy="100" r="12" stroke="#ffe7a1" stroke-width="2"/></svg></div>'
 const own={name:'无名星辰',events:[],year:10003}
 let w,s
 function open(world,chapter=0){
  w=world||own
  s=w.hillStory??={page:0,read:0,current:-1,pick:-1,first:-1,alt:0}
  if(chapter>0){
   s.read=chapter===1?3:7;s.current=chapter===1?1:2
   if(chapter>=5){s.pick=chapter===7?7:1;commit()}
   s.page=Math.min(6,chapter)
  }
  render(s.page)
  if(!panel.open){panel.showModal();panel.focus({preventScroll:true})}
 }
 function commit(){
  if(s.first<0&&s.pick>=0){
   s.first=s.pick
   w.events.unshift([w.year,0,'后山石门 · '+replies[s.pick][4]])
  }
 }
 function render(page){
  s.page=page
  const calls=[],actions=[]
  const button=(text,click,cls='',attrs='')=>{
   const key=calls.push(click)-1
   return '<button class="'+cls+'" data-gate="'+key+'" '+attrs+'>'+text+'</button>'
  }
  const act=(text,fn,gold=false)=>actions.push(button(text,fn,gold?'gold':''))
  const go=(text,next,gold=true)=>act(text,()=>render(next),gold)
  const p=text=>'<p>'+text+'</p>',quote=text=>'<blockquote>'+text.replaceAll('\n','<br>')+'</blockquote>'
  const pair=(k,v)=>'<div class="pair">'+k+'<b>'+v+'</b></div>',note=t=>'<p class="note">'+t+'</p>'
  const r=replies[s.pick],steps=['重访','刻痕','叩门','旧忆','回应','纪事']
  const phase=Math.min(page,4)+(page===6?1:0)
  const back=()=>panel.close()
  let art=gate,over='',title='',body='',place='后山 · 石门',caption='',label=''
  if(page===0){
   art=town;place='山下 · 镇中';caption='所以才想出去看看';title='久别重逢';label='当年封门　◇　今日重访'
   body=p('当年外界遭灾，你接来愿意迁居的人，留下维持阵法、物资和一处联络点，暂时封闭了主入口。')+p('再回来时，几十户人家已有了长街。桥边传来一阵争论。')+quote('青年　“一定有办法出去。”\n老人　“你又去后山了？”')+p('“这里有什么不好？有吃的，有住的。外面到底有什么，值得你这样折腾？”')+note('青年望着天。“我不知道。所以才想出去看看。”')
   act('暂离',back);go('跟他去后山',1)
  }else if(page===1){
   const all=s.read===7,m=marks[s.current]
   title='三代人的刻痕';label='石门旁　◇　已查阅 '+[...marks].filter((_,i)=>s.read&(1<<i)).length+' / 3';caption='石上有三种笔迹'
   over=marks.map(([n,t,,,x,y],i)=>button(n,()=>{s.current=i;s.read|=1<<i;render(1)},'trace'+(s.current===i?' active':''),'style="left:'+x+'%;top:'+y+'%" aria-label="查阅'+t+'" aria-pressed="'+!!(s.read&(1<<i))+'"')).join('')
   body=p('门是你亲手立的。断凿和旧稿堆在墙角，密密的推演一直刻到了门边。')+(m?quote(m[1])+p(m[2])+p(m[3]):quote('“这些都是你写的？”\n青年摇了摇头。'))+pair('石门','封闭 · 未放行')+note(all?'三代人的手稿都指向门心。轻触铜印，唤醒沉寂的道纹。':'点选画面中三处标记，查看不同年代的推演。')
   go('回到镇中',0,false)
   if(all){over+=button('<span>触碰铜印</span>',()=>render(2),'touch','aria-label="触碰铜印"');go('触亮道纹',2)}
  }else if(page===2){
   title='你能教我吗？';label='铜印已亮　◇　石门未开';caption='沉寂多年的道纹';over=light
   body=p('铜印微微发热。青年猛然抬起头。')+quote('“你知道怎么打开它？”\n“知道。”\n“那你能教我吗？”')+p('“你就不怕外面有危险？”　“怕。”\n“那为什么还要出去？”')+quote('“我爹娘希望我平平安安地活在这里。可他们也从来没有说过，我这一辈子，只能活在这里。”')
   go('再看刻痕',1,false);go('想起村口',3)
  }else if(page===3){
   art=road;place='十六岁 · 故乡';caption='第一次离开山村';label='旧忆　◇　商队启程';title='村口的爷爷'
   body=p('你忽然想起，第一次跟随商队离开山村的那天，爷爷也曾经站在村口，看着你走向远方。')+quote('那时候，自己也不知道外面究竟有什么。')+p('山风拂过，石门旁的纸页翻了个面。青年还在等你的回答。')
   go('回听问话',2,false);go('回应青年',4)
  }else if(page===4){
   title='你会怎样回答？';caption='门内的人';label=s.first<0?'石门仍闭　◇　外人不得入内':'另选试阅　◇　首次回应已保留';over=light
   body=p('“那你能教我吗？”')+'<div class="answers8">'+replies.map(([name],i)=>button('<i>'+('一二三四五六七八'[i])+'</i>'+name,()=>{s.pick=i;s.alt=0;render(4)},'','aria-pressed="'+(s.pick===i)+'"')).join('')+'</div>'+pair('回应后',r?r[3]:'尚未选择')+note(s.first<0?'确认后记入星辰纪事。居民离开与外人进入分别判定。':'此次只推演另一种可能，不改写星辰纪事。')
   go('回想村口',3,false)
   if(r)act(s.first<0?'确认回应':'试阅此路',()=>{commit();render(5)},true)
  }else if(page===5){
   title=r[1];caption=r[0];label='当日　◇　'+(s.first===s.pick?'亲历':'另选试阅')
   if(s.pick===0||s.pick===3){art=road;place='门外 · 山路'}
   else if(s.pick===4){art=town;place='镇中 · 桥头'}
   else if(s.pick!==7)over=light
   body=quote(r[2])+pair('居民出行',r[3])+pair('外人入境','未授权')+pair('传承秘境','沿用各自规则')+note('此次回应已落定。此后他的去留，还要看他自己的选择。')
   act('暂离',back);go('日后回访',6)
  }else{
   const [when,heading,story,state,scene]=s.pick===7?alternatives[s.alt]:r.slice(5)
   title=heading;caption='石门纪事';label='后续推演　◇　'+when;art=scene;place='星辰 · 回访'
   body=pair('当日回应',r[0])+(s.pick===7?'<div class="paths">'+['转研破阵','自行出走','终生未果'].map((n,i)=>button(n,()=>{s.alt=i;render(6)},'','aria-pressed="'+(s.alt===i)+'"')).join('')+'</div>':'')+quote(story)+pair('后来',state)+pair('星辰纪事 · 首次回应',replies[s.first][0])+note('后续仅供试阅。回到石门，可重选回应并对照不同去向。')
   go('重读当日',5,false);act('另选回应',()=>{s.pick=-1;render(4)})
   act(w===own?'返回院落':'返回星辰',back,true)
  }
  panel.style.setProperty('--scene','url("'+art+'.png")')
  panel.innerHTML=button('×',back,'leave','aria-label="暂离剧情"')+'<header>门的另一边<span></span></header>'+over+'<aside><small>◇　'+place+'</small>'+caption+'</aside><section><div class="steps">'+steps.map((t,i)=>'<span class="'+(phase===i?'now':i<phase?'done':'')+'">'+t+'</span>').join('')+'</div><small>'+label+'</small><h2 id="gateTitle">'+title+'</h2>'+body+'<footer>'+actions.join('')+'</footer></section>'
  panel.querySelector('header span').textContent=w.name||'无名星辰'
  panel.querySelectorAll('[data-gate]').forEach(b=>b.onclick=calls[b.dataset.gate])
  if(panel.open){
   const target=panel.querySelector('.trace.active,.answers8 [aria-pressed=true],.paths [aria-pressed=true]')
   ;(target||panel).focus({preventScroll:true})
  }
 }
 // 管理面板在每次翻页时重建。仅在已有城镇时给导航增设剧情入口。
 const storm=document.getElementById('storm')
 function attach(){
  const nav=storm?.querySelector('.cosmos nav')
  if(!nav||nav.querySelector('.hillLink'))return
  const world=ascent.high.world
  if(world.level<8)return
  const link=document.createElement('button')
  link.className='hillLink';link.textContent='后山石门'
  link.onclick=()=>open(world)
  nav.append(link)
 }
 if(storm){
  new MutationObserver(attach).observe(storm,{childList:true})
  attach()
 }
 if(gateEntry>=0){
  if(storm?.querySelector('.cosmos')){worldView('main');attach();open(ascent.high.world,gateEntry)}
  else open(own,gateEntry)
 }
})()
