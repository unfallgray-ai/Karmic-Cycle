// 《这里以前没有桥》沿用星辰事件的亲历、转述与待查分类。
;(()=>{
 const panel=document.createElement('dialog'),storm=document.getElementById('storm')
 panel.id='riverTale'
 panel.setAttribute('aria-labelledby','riverTitle')
 panel.tabIndex=-1
 document.querySelector('main').append(panel)
 panel.onkeydown=e=>e.stopPropagation()
 const symbol='<svg aria-hidden="true" viewBox="0 0 54 54" fill="none" stroke="currentColor" stroke-width="1.4"><circle cx="27" cy="27" r="24"/><path d="M6 29Q27 7 48 29M8 32Q27 12 46 32M13 27v-6m7 1v-6m7 4v-6m7 8v-6m7 11v-6M10 34q5-2 10 0t10 0t10 0h5M16 40q5-2 10 0t10 0"/><path fill="currentColor" d="M27 6l2 3-2 3-2-3Z"/></svg>'
 const roads=[
  ['打听城镇往事','再添一碗茶，问问这座城是怎样长起来的。','桥先于城','老人说，早先只有赶集那天，桥头才热闹。卖油的先在岸边支了棚，慢慢地，棚子连成了一条街。','老人转述 · 集市沿革','向老人听说了桥头集市的来历。'],
  ['寻找陈家后人','沿着旧木作铺的线索走访，亲缘关系还需查证。','木作铺的旧尺','铺子里挂着一把磨短的墨尺。掌柜也姓陈，却说不清祖上可曾修过桥。你把铺名记了下来。','待查 · 陈氏后人','找到一间陈姓木作铺，血脉关系待查。'],
  ['查看历代桥痕','沿石阶走到水边，看看修桥人留下了什么。','深浅两道凿痕','桥脚有两种颜色的石料，接缝处叠着深浅不同的凿痕。它们能说明石头被换过，数不出桥究竟重修过几回。','亲历 · 桥脚补石','桥脚有补石和旧凿痕，重修次数不详。'],
  ['在镇上暂住','住在茶摊附近，听听清晨第一辆车过桥的声音。','第一声车响','第二天清早，木轮先在桥头响了一下。你推开窗，挑菜的人已经走到了对岸。','亲历 · 留宿一夜','在桥头暂住，听见清晨的第一辆车。'],
  ['说起天地初开','告诉老人，自己还记得河水刚流到这里的样子。','河比桥更早','你用指尖蘸了点茶水，在桌上画出最早的河道。老人把茶壶挪开，让你画完最后一道弯。','亲历 · 讲述旧事','向老人讲起开河、调山的往事。'],
  ['邀老人游历外界','先问他的意愿。是否同行，由老人自己决定。','这壶茶还没卖完','老人笑着摆了摆手。他想等孙女能独自照看茶摊了，再去看看外面的山。你把相约的事记在心里。','亲历 · 老人暂留','邀请老人游历，他决定先留下。'],
  ['付茶钱，走过桥','付清这一碗茶钱，和赶路的人一起走到对岸。','碗底的三文钱','你在碗旁放下三枚铜钱，起身过桥。孩子已经跑到了对岸，身后又传来一阵车轮声。','亲历 · 付茶钱过桥','付清三文茶钱，步行过桥。'],
  ['安静离开','收起神通，不留下名号，让桥头的日子照旧。','一阵风过','你走回岸边的小路。再回头，方才坐过的那张凳子上，已经有个歇脚的行商了。','亲历 · 悄然离开','悄悄离开，没有打扰桥边的生活。']
 ]
 const localWorld={name:'无名星辰',events:[],year:10003}
 const fee=3
 let w,s
 const log=(source,text)=>w.events.unshift([w.year,source,text])
 function heard(){
  s.heard=true
  if(!w.met){
   w.met=true
   log(1,'茶摊老人转述，陈木匠带徒弟架木桥。洪水冲毁后，两岸合力重建。')
  }
 }
 function confirm(){
  if(s.first!==-1||s.pick<0)return
  if(s.pick===6){
   if(s.purse<fee)return
   s.purse-=fee
  }
  s.first=s.pick
  log(0,'河湾 · '+roads[s.first][5])
 }
 function open(world,at=0){
  w=world||localWorld
  s=w.riverStory??={page:'bank',cut:45,wood:false,from:'bank',pick:-1,first:-1,purse:12,heard:false}
  if(at>0){
   s.page=['bank','split','tea','timber','flood','praise','choose','choice','record'][at]
   if(at>=5)heard()
   if(at===7)s.pick=6
   if(at===8){s.pick=2;confirm()}
  }
  render(s.page)
  if(!panel.open)panel.showModal()
  panel.focus({preventScroll:true})
 }
 function compare(){
  const slider=panel.querySelector('.curtain')
  const move=n=>{
   s.cut=Math.max(0,Math.min(100,Math.round(n)))
   panel.style.setProperty('--cut',s.cut+'%')
   slider.setAttribute('aria-valuenow',s.cut)
   slider.setAttribute('aria-valuetext','旧景 '+s.cut+'%，今日 '+(100-s.cut)+'%')
   panel.querySelector('.then').hidden=s.cut<20
   panel.querySelector('.today').hidden=s.cut>80
  }
  const drag=e=>{
   const rect=slider.getBoundingClientRect()
   move(100*(e.clientX-rect.left)/rect.width)
  }
  slider.onpointerdown=e=>{slider.setPointerCapture(e.pointerId);drag(e)}
  slider.onpointermove=e=>{if(slider.hasPointerCapture(e.pointerId))drag(e)}
  slider.onkeydown=e=>{
   const value={ArrowLeft:s.cut-2,ArrowRight:s.cut+2,Home:0,End:100}[e.key]
   if(value!==undefined){e.preventDefault();move(value)}
  }
  move(s.cut)
 }
 function render(page){
  s.page=page
  const calls=[],buttons=[]
  const btn=(text,fn,cls='',attrs='')=>'<button class="'+cls+'" data-river="'+(calls.push(fn)-1)+'" '+attrs+'>'+text+'</button>'
  const act=(text,fn,primary=false)=>buttons.push(btn(text,fn,primary?'primary':''))
  const go=(text,to,primary=true)=>act(text,()=>render(to),primary)
  const split=()=>act('今昔对照',()=>{s.from=page;render('split')})
  const exit=()=>panel.close()
  const row=(a,b)=>'<div class="row">'+a+'<b>'+b+'</b></div>'
  const para=t=>'<p>'+t+'</p>',tip=t=>'<div class="tip">'+t+'</div>',quote=t=>'<blockquote>'+t+'</blockquote>'
  const history=k=>'<div class="lineage">'+['木匠架桥','洪水冲毁','两岸重建','今日石桥'].map((v,i)=>'<span class="'+(i<=k?'lit':'')+'">'+v+'</span>').join('')+'</div>'
  const stages=['重游','问桥','观桥','去留','回访'],r=roads[s.pick],preview=s.first>=0&&s.pick!==s.first
  let phase=0,mode='',title='',tag='',body='',decor='',aside=''
  if(page==='bank'){
   title='山还在，河也还在';tag='亲历　◇　重回河湾'
   body=para('上次离开时，河水刚刚汇成，岸边只有几棵小树。如今，河面上多了一座石桥。')
   decor=btn('桥边茶摊',()=>render('tea'),'seat')
   split();go('坐下喝茶','tea')
  }else if(page==='split'){
   mode='split';title=s.wood?'木桥与石桥':'同一处河湾';tag='拖动分界线　◇　可用左右方向键'
   decor='<div class="curtain" tabindex="0" role="slider" aria-label="旧景所占比例" aria-valuemin="0" aria-valuemax="100"><div class="razor"><b>‹ ›</b></div><span class="era then">'+(s.wood?'木桥 · 转述':'初生 · 亲历')+'</span><span class="era today">今日 · 亲历</span></div>'
   if(s.heard)act(s.wood?'看初生河湾':'看昔日木桥',()=>{s.wood=!s.wood;s.cut=45;render('split')})
   act('重置',()=>{s.cut=45;render('split')});go('返回',s.from)
  }else if(page==='tea'){
   phase=1;tag='桥边茶摊　◇　卖茶老人';title='“客人，要喝口茶吗？”'
   body=para('你坐了下来。“这里以前没有桥。”\n老人抬起头。“以前？这桥比咱们这座城还早呢。”')
   go('回到岸边','bank',false);go('“是吗？”','timber')
  }else if(page==='timber'){
   phase=1;mode='wood';tag='茶摊老人　◇　祖辈转述';title='最早的木桥'
   body=para('“听我爷爷说，最早的时候，这河两边的人来往不方便。\n有个姓陈的木匠，就带着几个徒弟，搭了一座木桥。”')+history(0)
   go('回听问话','tea',false);go('听他接着讲','flood')
  }else if(page==='flood'){
   phase=1;tag='茶摊老人　◇　祖辈转述';title='洪水过后'
   body=para('“后来发了大水，桥被冲走了。两边的人凑了些东西，又重新修了一座。”')+history(2)
   go('回看木桥','timber',false);go('“那现在这座呢？”','today')
  }else if(page==='today'){
   heard();phase=1;tag='茶摊老人　◇　始建年代待查';title='“已经不知道是第几座了。”'
   body=para('老人笑了起来，给你倒了一碗茶。你端起茶碗，望向桥面。')+history(3)
   go('回听旧事','flood',false);split();go('往桥上看','passers')
  }else if(page==='passers'){
   phase=2;tag='亲历　◇　桥上人家';title='孩子跑在前面'
   body=para('牛车慢慢驶过。母亲一面追，一面叫孩子跑慢些。\n河是你亲手开的，山也是你一次次调出来的。可你从没想过要在这里修一座桥。')
   go('再听桥史','today',false);go('放下茶碗','pause')
  }else if(page==='pause'){
   phase=2;tag='桥边茶摊　◇　老人问你';title='“客人，您认识修桥的人？”'
   body=para('你摇了摇头。“不认识。”\n过了一会儿，你又轻声说了句“不过……”')
   go('再看一眼','passers',false);go('接着说','praise')
  }else if(page==='praise'){
   phase=2;tag='你　◇　望向桥面';title='“他们修得真好。”'
   body=para('这片天地，是他创造的。\n这座桥，却是生活在这里的人，一代又一代修起来的。')
   split();go('起身之前','choose')
  }else if(page==='choose'||page==='choice'){
   phase=3;mode='side';tag=s.first<0?'茶还温着　◇　尚未决定':'另选试阅　◇　首次记录保留';title='接下来，去哪里？'
   aside='<small>桥边茶摊　◇　午后</small>一碗茶的工夫'
   body='<div class="roads">'+roads.map(([name],i)=>btn('<i>'+('一二三四五六七八'[i])+'</i>'+name,()=>{s.pick=i;render('choice')},'','aria-pressed="'+(s.pick===i)+'"')).join('')+'</div>'
   body+=row('随身铜钱',s.purse+' 文'+(s.first===6?'　·　茶钱已清':s.pick===6&&s.first<0?'　→　'+(s.purse-fee)+' 文':''))
   body+=tip((r?r[1]:'选中一项可查看详情，确认后记入星辰纪事。')+(s.first<0?'':' 试阅不再记账。'))
   go('再看石桥','praise',false)
   if(s.first>=0)go('查阅纪事','record',false)
   if(r)act(s.first>=0?'试阅此路':s.pick===6?'付三文过桥':'确认选择',()=>{confirm();render('after')},true)
  }else if(page==='after'){
   phase=3;tag=(preview?'另选试阅　◇　':'')+r[4];title=r[2];body=para(r[3])
   if(s.pick===6)body+=tip(preview?'仅预演付款，铜钱未变。':'茶钱已清　·　余 '+s.purse+' 文')
   go('回访河湾','record')
  }else{
   phase=4;mode='side';title='桥边纪事';tag='旧地重游　◇　河湾'
   aside='<small>桥上又有行人经过</small>山还在，河也还在。'
   const trail=(a,b)=>'<div><small>'+a+'</small>'+para(b)+'</div>'
   body='<div class="trail">'+trail('亲历　·　开河之初','河水刚刚汇成，岸边只有几棵小树。')+trail('茶摊老人转述　·　祖辈所传','陈木匠带徒弟架木桥。洪水冲毁后，两岸居民合力重建。')+trail('亲历　·　今日','石桥横过河面，牛车和行人从桥上经过。')+'</div>'+row('始建年代 / 重修次数','尚待查证')+quote(roads[s.first][5])+row('随身铜钱',s.purse+' 文'+(s.first===6?'　·　茶钱已清':''))
   split();act('另选试阅',()=>{s.pick=-1;render('choose')})
   act(w===localWorld?'返回院落':'返回星辰',exit,true)
  }
  panel.className=mode
  panel.innerHTML='<div class="vista"></div>'+(mode==='split'?'<div class="memory '+(s.wood?'timber':'')+'"></div>':'')+'<div class="shade"></div>'+decor+'<header>'+symbol+'<strong>这里以前没有桥</strong><small></small><nav>'+stages.map((n,i)=>'<span class="'+(phase===i?'now':i<phase?'past':'')+'">'+n+'</span>').join('')+'</nav>'+btn('×',exit,'close','aria-label="暂离故事"')+'</header>'+(aside?'<aside>'+aside+'</aside>':'')+'<section><div><div class="eyebrow">'+tag+'</div><h2 id="riverTitle">'+title+'</h2></div>'+body+'<footer>'+buttons.join('')+'</footer></section>'
  panel.querySelector('header small').textContent=w.name||'无名星辰'
  panel.querySelectorAll('[data-river]').forEach(b=>b.onclick=calls[b.dataset.river])
  if(mode==='split')compare()
  if(panel.open)(panel.querySelector('.curtain,.roads [aria-pressed=true]')||panel).focus({preventScroll:true})
 }
 // 保留星辰管理原有的短问答，也可以从同一页进入完整剧情。
 function attach(){
  const bar=storm?.querySelector('.cosmos footer')
  if(!bar||bar.querySelector('.taleLink'))return
  const world=ascent.high.world
  if(world.page!=='bridge')return
  bar.closest('.cosmos').style.setProperty('--land','url("剧情-桥边茶摊-v01.png")')
  const link=document.createElement('button')
  link.className='taleLink'
  link.textContent=world.riverStory?'继续桥边故事':'桥边故事'
  link.onclick=()=>open(world)
  bar.insertBefore(link,bar.lastElementChild)
 }
 panel.onclose=()=>{
  if(w!==localWorld&&storm.open&&ascent.high.world===w)worldView(w.page)
 }
 if(storm){
  new MutationObserver(attach).observe(storm,{childList:true})
  attach()
 }
 if(bridgeEntry>=0)open(storm?.querySelector('.cosmos')?ascent.high.world:localWorld,bridgeEntry)
})()
