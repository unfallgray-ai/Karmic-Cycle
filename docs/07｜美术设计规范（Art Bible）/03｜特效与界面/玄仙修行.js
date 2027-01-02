// 两段示例独立于初至神界、创星和院落。单位为年，经历过的时间不因切页而变化。
function openImmortalStudy(){
 const high=ascent.high
 high.practice??={middle:newStudy(false),upper:newStudy(true),current:'middle'}
 const state=high.practice[high.practice.current]
 studyView(state,state.page)
}

function newStudy(upper){
 return {upper,page:upper?'ready':'diagnosis',age:upper?2058100:860000,limit:upper?23328000:15552000,
  // 中品试阅有已出师的弟子。收徒本身不能证明当年曾指点两道剑气。
  // 旧事仅属中品示例，不能把已获剑谱当作亲自创制。
  valleyVillage:!upper,companion:upper?null:{familiar:true,present:true,promise:false},
  manual:upper?null:{author:'沈行舟',original:100,transmitted:true,addedBy:'后世修士',holder:'沈行舟',identified:true},
  disciple:upper?null:{id:'courtyard-pupil',lessons:[]},
  years:0,insight:0,targets:[false,false,false],tested:false,failed:false,
  duration:300000,method:0,flags:Array(8).fill(true),reserve:100000,connected:true,delegate:true,
  run:null,history:[],guard:false,core:false,done:false,note:false}
}

const studyStops=['重要亲友传讯','弟子遭遇重大危险','宗门发生重大变化','所属星辰出现危险','仙种状态异常','当前修炼方法失效','出现重要天地感悟','余寿达到保留值']
const studyWays=['混元仙种与天地悟道','反复运转旧功法']
const studyNum=n=>n.toLocaleString('en-US')
const studyYears=n=>studyNum(n)+' 年'
const studyReady=s=>s.upper ? s.route!=='sword'||!!s.swordProven : s.tested&&s.insight>=studyThreshold
const studyThreshold=129600

// 新的计划只结算到最早的有效节点。事件按经历的岁月定位，切段不重置时间。
function studyAdvance(s,resume=false){
 if(!resume){
  s.run={start:s.years,spent:0,total:s.duration,reply:'',status:'',messages:s.connected,delegate:s.delegate}
 }
 const r=s.run,remaining=r.total-r.spent
 const stops=[[remaining,'期限已到']]
 const stop=(years,reason)=>{if(years>=0&&years<=remaining)stops.push([years,reason])}
 if(s.flags[7])stop(Math.max(0,s.limit-s.age-s.reserve),'余寿达到保留值')
 if(!s.method&&s.insight<studyThreshold&&s.flags[6]){
  stop(studyThreshold-s.insight,'水行感悟有进展')
 }
 if(s.method&&s.flags[5]&&!r.ignoreMethod)stop(10000-r.spent,'当前方法失效')
 if(s.connected&&s.delegate&&s.flags[3]&&s.years<326406)stop(326406-s.years,'星辰急讯送达')
 const [delta,reason]=stops.reduce((a,b)=>a[0]<b[0]?a:b)
 r.spent+=delta
 s.age+=delta
 s.years+=delta
 if(!s.method)s.insight=Math.min(studyThreshold,s.insight+delta)
 r.status=reason
 r.paused=reason==='星辰急讯送达'
 return r.paused?'alarm':'gather'
}
function studyFinish(s){
 const r=s.run
 if(r.closed)return
 r.closed=true;r.paused=false
 s.history.unshift({...r})
}
function studyBreak(s){
 if(!studyReady(s)||s.core||s.done||s.limit-s.age<=2000)return
 s.core=true
 s.age+=s.upper?500:200
}
function studySettle(s){
 if(!s.core||s.done)return
 s.age+=s.upper?1500:1800
 s.limit=s.upper?31104000:23328000
 s.done=true
}

// 时间盘的外圈示意本次进度，内圈刻度以十二会为一元。
function studyDial(value,caption,part){
 const ticks=Array.from({length:120},(_,i)=>'<path transform="rotate('+i*3+')" d="M0 -145v'+(i%10?4:12)+'"/>').join('')
 const petals=Array.from({length:6},(_,i)=>'<ellipse rx="64" ry="111" transform="rotate('+i*30+')"/>').join('')
 return '<div class="yearDial"><svg viewBox="-170 -170 340 340" aria-hidden="true" stroke="#fcda94" fill="none"><g opacity=".68">'+ticks+'<circle r="149"/><circle r="131"/><circle r="106"/></g><g opacity=".29" stroke="#acf6eb">'+petals+'</g><circle r="155" stroke-width="2.4" stroke="#96e8db" pathLength="100" stroke-dasharray="'+100*part+' 100" transform="rotate(-90)"/><g transform="rotate('+360*part+')"><path fill="#fee6b4" d="M0 -165l6 10-6 10-6-10z"/></g></svg><div><small>'+caption+'</small><strong>'+value+'</strong><span>一元 · 十二会</span></div></div>'
}

// 事件只认当前场景的来源。普通暂缓没有前世来声，受赠剑谱也不能反推作者。
function canVisitYears(s,key){
 if(key==='water'&&Array.isArray(s.events))return s.level===8&&!!s.firstRain
 if(key==='slow')return s.upper&&!s.core&&s.page==='defer'&&!!(s.slowMemory||s.slowContact)
 if(key==='still')return s.upper&&s.core&&!s.done&&s.page==='core'
 if(s.upper||s.core)return false
 if(key==='peach'&&s.steps?.peach?.record)return s.page==='record'||s.page==='check'
 if(key==='water')return s.page==='record'&&s.valleyVillage
 if(key==='blade')return s.page==='record'&&s.manual?.author==='沈行舟'&&s.manual.original===100&&!!s.manual.transmitted&&!!s.manual.addedBy
 return key==='peach'&&s.page==='check'&&s.duration===30000&&s.companion?.familiar&&s.companion.present&&
  !s.planHold&&s.limit-s.age>s.duration&&(!s.flags[7]||s.limit-s.age>s.reserve)&&!studyReady(s)
}

function studyView(s,page){
 const d=$('storm'),state=ascent.high.practice
 const valley='剧情-河谷初貌-v01',room='心境-独坐听竹-v01',summit='心境-万家灯远-v01',bird='剧情-山河如故-v01'
 const steps=['修炼诊断','闭关计划','岁月回顾','境界突破']
 const realm=s.upper?(s.done?'玄仙圆满':'玄仙上品'):(s.done?'玄仙上品':'玄仙中品')
 const target=s.upper?'玄仙圆满':'玄仙上品',ready=studyReady(s)
 const age=studyNum(s.age)+' 岁',remain=studyYears(s.limit-s.age),r=s.run
 const y=studyYears,n=studyNum
 let title='',sub='',body='',art=valley,decor='',legend='',tab=0,full=false,locked=false
 const actions=[]
 const go=to=>studyView(s,to)
 const btn=(name,to,style='',pressed)=> {
  const id=actions.push(typeof to==='function'?to:()=>go(to))-1
  return '<button data-do="'+id+'" class="'+style+'"'+(pressed===undefined?'':' aria-pressed="'+pressed+'"')+'>'+name+'</button>'
 }
 const bottom=[]
 const foot=(name,to)=>bottom.push([name,to])
 const row=(name,val)=>'<div class="tr">'+name+'<b>'+val+'</b></div>'
 const para=t=>'<p>'+t+'</p>',tip=t=>'<p class="hint">'+t+'</p>',note=t=>'<div class="observation">'+t+'</div>'
 const group=t=>'<h3>'+t+'</h3>'
 const info=(a,b)=>'<div class="statsPair"><div>'+a+'</div><div>'+b+'</div></div>'
 const life=()=>info('当前年龄<strong>'+age+'</strong>','剩余自然寿元<strong>'+remain+'</strong>')
 const options=(list,fn,picked,cls='')=>'<div class="studyChoices '+cls+'">'+list.map((text,i)=>btn(text,()=>fn(i),'',picked===undefined?undefined:picked===i)).join('')+'</div>'
 const switchSample=()=>{state.current=s.upper?'middle':'upper';openImmortalStudy()}
 const toHome=()=>highView('study')
 const blade=s.route==='sword',pathName=blade?'剑道专修':'混元衍化'
 const visit=(kind,label)=>foot(label,()=>openYearsStory(s,kind))
 const sample=()=>btn(s.upper?'切换至中品试阅':'切换至上品试阅',switchSample,'sample')
 const longEnough=s.insight>=studyThreshold
 const shortage=s.limit-s.age<=2000
 const timeline=(caption,number,fraction=1)=>{decor=studyDial(number,caption,fraction)}
 const seal=(text)=>'<span class="stamp">'+text+'</span>'
 const closure=()=>{studyFinish(s);go('review')}
 const longPlan=()=>{s.duration=1000000;s.method=0;s.flags[6]=false;go('plan')}
 const showReview=r&&r.closed
 const visitPupil=()=>{
  if(s.disciple&&!s.upper&&!s.core)foot(s.tea?.record?'师徒手记':s.tea?'继续问道':'向弟子请教',()=>openTeaLesson(s))
 }
 s.page=page
 switch(page){
 case 'diagnosis':
  title='山川与水行';sub=realm+'　◇　混元衍化'
  art='剧情-支流成湖-v01'
  body=life()+row('灵力根基 · 生命本源','深厚　/　充盈')+row('元神 · 混元仙种','稳定　/　'+(longEnough?'万象相应':'运转正常'))+
   row('五行协调 · 空间运用','稳定　/　深入')+row('水行 · 土行','第四层 · '+(longEnough?'深入':'稳定')+'　/　稳定')+row('混元领域',longEnough?'进一步凝实':'已经成形')+
   group(ready?'已完成验证':'当前主要瓶颈')+note(ready?'山势留住了水汽。撤去灵力后，山涧仍有水流汇入。':s.failed?'平地引流能成。换到山地，风一过谷口，水汽就散了。':'你能让河流改道。可一旦收回灵力，新河道就会断流。')+
   tip(ready?'可以准备突破，也可以留到以后。':longEnough?'已领会水行变化。去山地收回外力试试。':'观察山势与风向，再到仙种里印证所见。')
  legend='水行有迹，山势无言。'
  foot('查看经历','record');foot('山地复试','field');foot(ready?'突破准备':'继续悟道',ready?'ready':'plan')
  break
 case 'record':
  title='修炼经历';sub='亲历　◇　'+realm;art=summit
  body=row('入关前年龄','860,000 岁')+row('累计闭关',y(s.years))+row('山地试验',s.tested?'撤力后水流不息':s.failed?'尚未通过':'待试')+
   group('已知方向')+para('沿溪看水汽在哪里回落，研究山石上的天地道纹，也可以请教擅长水行的修士。')+
   '<div class="studyLog">'+(s.history.map(item=>row(y(item.spent),item.status)+(item.reply?tip(item.reply):'')).join('')||tip('还没有闭关记录。'))+'</div>'
  if(s.tea?.record)body+=row('庭中问道',s.tea.record.title)
  if(s.journal?.length)body+='<div class="knownTrail">'+s.journal.map(a=>btn(a.title,()=>openYearsStory(s,a.key))).join('')+'</div>'
  foot('修炼诊断','diagnosis');visitPupil()
  if(canVisitYears(s,'water'))visit('water','山村')
  if(canVisitYears(s,'blade'))visit('blade','学院')
  foot('山地复试','field')
  break
 case 'field':{
  title='山地复试';sub='实地验证　◇　撤去外力'
  art=s.tested?'剧情-支流成湖-v01':valley
  const sites=[['山势',34,25],['风口',14,41],['河床',29,64]]
  decor=sites.map(([name,x,z],i)=>'<div class="studyPin" style="left:'+x+'%;top:'+z+'%">'+btn((s.targets[i]?'◆ ':'◇ ')+name,()=>{s.targets[i]=true;go(page)},'',s.targets[i])+'</div>').join('')
  body=para('平地的水已能改道。换到山谷，试着让河水在风向改变后仍能流下去。')+
   ['沿山脊收拢云气','借侧风送水汽回谷','沿低处疏通支流'].map((t,i)=>row(sites[i][0],s.targets[i]?t:'待察看')).join('')+
   row('水行运用',longEnough?'第四层 · 深入运用':'第四层 · 稳定运用')+
   note(s.tested?'水从山间重新汇入河床。雨过之后，溪流仍在。':s.failed&&!longEnough?'灵力撤去，水势又弱了。还得领会水行如何与山势相应。':'点选山势、风口和河床。收回灵力，看看水流会不会再次中断。')+
   tip(s.tested?'已留下本人实证。':'按自己的顺序察看三处，再试着让水流自行维持。')
  foot('修炼诊断','diagnosis')
  if(!longEnough)foot('继续悟道','plan')
  if(s.tested)foot('突破准备','ready')
  else if(s.targets.every(Boolean)&&(!s.failed||longEnough))foot('收回灵力',()=>{s.tested=longEnough;s.failed=!longEnough;go(page)})
  break
 }
 case 'plan':{
  tab=1;art=room;title='闭关计划';sub=realm+'　◇　听竹静室'
  timeline('最长时间 · 年',n(s.duration),Math.min(1,s.duration/1555200))
  legend='一小劫共十二元，刻度每圈一小劫。'
  const terms=[100,1000,10000,10800,30000,100000,129600,300000,500000,1000000,1555200,7776000]
  body=life()+row('主要目标',s.method?'修习现有功法':'具备玄仙上品突破条件')+
   '<label class="tr">最长时间<select id="studyTerm">'+terms.map((val,i)=>'<option value="'+val+'" '+(s.duration===val?'selected':'')+'>'+['百年','千年','万年','一会','三万年','十万年','一元','三十万年','五十万年','百万年','一小劫','五小劫'][i]+'　·　'+y(val)+'</option>').join('')+'</select></label>'+
   options(studyWays,i=>{s.method=i;go(page)},s.method)+
   group('中断条件　·　已选 '+s.flags.filter(Boolean).length+' 项')+
   '<div class="stopList">'+studyStops.map((label,i)=>'<label><input type="checkbox" data-stop="'+i+'" '+(s.flags[i]?'checked':'')+'>'+label+'</label>').join('')+'</div>'+
   (s.flags[7]?'<label class="tr">保留余寿（年）<input type="number" id="reserve" step="1" min="0" max="'+(s.limit-s.age)+'" value="'+s.reserve+'"></label>':'')+
   tip(s.planHold?'入关安排　·　'+s.arrangement:'最先满足的条件生效。'+(s.connected?'传讯通道已接通。':'传讯通道已切断。'))
  foot('委托事务','trust');foot('百万年预设',longPlan)
  if(s.planHold)foot(s.planHold,()=>{
   s.arrangement={1:'已到次日',2:'今岁桃已熟',7:'另立新计划'}[s.steps.peach.record.choice]
   s.planHold=null;go('plan')
  })
  else foot('检查准备','check')
  break
 }
 case 'trust':
  title='委托事务';sub='闭关准备　◇　星辰与亲友';tab=1;art='剧情-桥边茶摊-v01'
  body=para('山门守阵人愿意代为照看入口。你可以让他在出现险情时传讯，并将阵法暂时封闭。')+
    group('星辰管理')+options(['自行维持','委托守阵人'],i=>{s.delegate=!!i;go(page)},+s.delegate)+
    row('授权范围',s.delegate?'维护、封门与求援':'无代管授权')+row('灵脉供养','沿用原有循环')+
    group('洞府传讯')+options(['切断传讯','保持联系'],i=>{s.connected=!!i;go(page)},+s.connected)+
    note(!s.connected?'洞府隔绝了外界消息。世间的岁月仍在流逝。':s.delegate?'守阵人可上报险情。收到消息的那一刻，才可能中断闭关。':'没有守阵人传来消息，无法从洞府得知入口的近况。')
  foot('回到计划','plan');foot('检查准备','check')
  break
 case 'check':{
  tab=1;title='闭关准备';sub='计划复核　◇　尚未计时';art=room
  const left=s.limit-s.age,blocked=!!s.planHold||s.duration>=left||s.flags[7]&&s.reserve>=left||ready
  timeline('最长时间 · 年',n(s.duration),Math.min(1,s.duration/1555200))
  body=life()+row('计划上限',y(s.duration))+row('修炼方式',studyWays[s.method])+row('委托 · 传讯',(s.delegate?'守阵人':'无委托')+'　/　'+(s.connected?'连通':'切断'))+
   row('中断条件',s.flags.filter(Boolean).length+' 项')+row('若满期出关',left>s.duration?'余寿 '+y(left-s.duration):'超过当前余寿')+
   note(s.planHold?'计划已暂缓，回到计划处理后再入关。':ready?'已具备突破资格。可以推迟突破，先做别的事。':blocked?'请调整期限或保留余寿。现有寿元不足以执行这份计划。':'闭关可以增进感悟。到了山地，仍得亲手试过水势，才能判断能否突破。')+tip('已用的年岁会计入寿元，提前中断时不预扣余下期限。')
  foot('返回修改','plan')
  if(!blocked&&!s.steps?.peach?.record&&canVisitYears(s,'peach'))visit('peach','院中来客')
  if(ready)foot('查看突破','ready')
  else if(!blocked)foot('开始闭关',()=>go(studyAdvance(s)))
  break
 }
 case 'alarm':{
  tab=1;locked=true;title='星辰有讯';art=summit;sub='闭关暂停　◇　尚未收功'
  timeline('本次已过 · 年',n(r.spent),r.spent/r.total)
  body=row('异常发现','第 326,400 年')+row('发讯　/　送达','第 326,401 年　/　第 326,406 年')+row('本次余期',y(r.total-r.spent))+
   note('守阵人来讯，入口附近的灵脉出现异动。此刻你仍在行功。')+
   options(['立即尝试收功','先了解详情','传讯指导','请人前往','由守阵人决定','调整计划','承担风险继续','放弃原目标'],i=>{
    s.response=i;go('respond')
   },undefined,'alarmOptions')
  break
 }
 case 'respond':{
  tab=1;locked=true;title='回覆急讯';art=summit;sub='闭关暂停　◇　'+y(r.spent)
  const i=s.response
  const texts=['先收拢散在经脉里的灵力，待气息平稳再出关。','来讯里只说了灵脉异动。入口是否已受损，尚无回音。','告诉守阵人先检查灵脉，再决定是否封门。','请门中长老前去照看入口，尚未得知对方能否动身。','授权守阵人依照现场情况自行决定。','先结束本段闭关，收功后再定新的期限和方法。','外界险情尚未查清。继续行功，可能错过处理时机。','不再追求原定目标。保留已经历的岁月与修炼所得。']
  body=life()+note(texts[i])+row('计划余期',y(r.total-r.spent))+tip('查看详情不推进时间。发出消息不等同于对方已经解决险情。')
  foot('返回急讯','alarm')
  if(i!==1)foot(['准备收功','','发讯并收功','托请并收功','授权并收功','先行收功','继续闭关','放弃并收功'][i],()=>{
   r.reply=texts[i]
   if(i===6)go(studyAdvance(s,true))
   else {r.status=['尝试收功','','已传讯指导','已发出托请','已授权守阵人','调整计划','','放弃原目标'][i];go('gather')}
  })
  break
 }
 case 'gather':
  tab=1;locked=true;art=room;sub='行功将止　◇　尚未出关';title=r.status
  timeline('本次已过 · 年',n(r.spent),r.spent/r.total)
  body=life()+row('本次闭关',y(r.spent))+row('计划余期',y(r.total-r.spent))+
   note(r.status==='当前方法失效'?'这套功法你已经运转过无数次。灵力虽有增长，山谷里的水为何留不住，你仍然想不明白。':longEnough?'你看见水汽沿山脊回旋，又落在溪谷。想知道这份感悟是否可靠，还得走出洞府。':'收拢心神，等待气息归于平静。')+
   tip('本次可平稳收功。出关后再核对所见与所得。')
  if(r.status==='当前方法失效'&&r.spent<r.total&&(!s.flags[7]||s.limit-s.age>s.reserve))foot('仍按原法继续',()=>{r.ignoreMethod=true;go(studyAdvance(s,true))})
  foot('收功出关',closure)
  break
 case 'review':{
  tab=2;title='岁月回顾';art='剧情-湖畔金叶-v01';sub=!showReview?'尚未出关':r.spent===129600?'一元之后　◇　玄仙中品':'玄仙中品　◇　'+r.status
  if(!showReview){
   body=life()+note('出关之后，在这里回顾修炼所得和收到的消息。')
   foot('闭关计划','plan');break
  }
  const messages=r.messages&&s.years>=studyThreshold
  body=life()+row('本次闭关',y(r.spent))+row('混元仙种 · 空间理解',longEnough?'万象相应　/　有所深化':'运转正常　/　仍在参悟')+
   row('水行法则 · 个人领域',longEnough?'深入运用　/　进一步凝实':'稳定运用　/　已经成形')+note(ready?'复试通过，可以准备晋升。':longEnough?'尚缺实际验证。到山地去，试一次收回灵力后的水流。':'旧疑仍在。可调整修炼方法，接续上一次的感悟。')+
   group('已知变化')+(messages?options(['弟子书信 · 三封','宗门更替',r.delegate?'星辰近况':'失联印记','洞府旧物'],i=>{s.news=i;go('news')}):tip(r.messages?'本段暂无新消息。':'传讯中断。未从洞外获得新消息。'))
  foot('修炼经历','record');foot('离开洞府',toHome);foot(ready?'突破准备':longEnough?'山地复试':'调整计划',ready?'ready':longEnough?'field':'plan')
  break
 }
 case 'news':
  tab=2;art='洞府-听泉别院-v01';title=['三封书信','宗门更替',r.delegate?'星辰近况':'失联印记','洞府旧物'][s.news];sub='岁月回顾　◇　来信与见闻'
  body=life()+[
   group('弟子来信')+row('第一封','收下第一位亲传弟子')+row('第二封','报平安，谈修行近况')+row('第三封','附上改良后的旧丹方')+tip('丹方的改良出自后来人。'),
   note('宗门来信提到，闭关期间已经换过两任掌门。'),
   (r.delegate?note('守阵人送来的图上，溪流旁已多了一处聚落。'):'')+para('一处旧有的空间印记失去了联系。原因还不清楚。'),
   note('有人把一件东西放在洞府外。你还不知道是谁来过。')
  ][s.news]
  if(s.news===0)visitPupil()
  foot('岁月回顾','review');break
 case 'ready':
  tab=3;title='境界突破';sub=realm+'　→　'+target;art=s.upper?bird:valley
  body=life()+row('自然寿元上限',y(s.limit))+row('晋升后预计上限',y(s.upper?31104000:23328000))+
   row('灵力 · 元神 · 生命本源','充分　/　稳定　/　充盈')+row('混元仙种 · 五行',s.upper?'运转圆融　/　协调':'运转正常　/　协调')+
   row('主要道路',pathName)+row('本人实证',blade?(s.swordProven?'独创一剑 · 临境复验':'尚缺临境复验'):s.upper?'五行循环 · 星辰自运':s.tested?'山地复试通过':'尚缺山地复试')+
   note(!ready?'仍有未决的瓶颈。灵力充盈，不能代替亲身验证。':shortage?'余寿不足，无法完成本次稳固。':'具备突破条件。核心变化与稳固预计共需 2,000 年。')+
   tip('晋升前按现有寿元计算。'+(s.guard?'护法邀请已拟好，尚未收到答复。':'可先核查风险，或暂缓突破。'))
  foot('暂不突破',s.upper?'defer':'diagnosis');foot('突破依据','proof');foot('检查风险','risk')
  if(ready&&!shortage)foot('开始突破','confirm')
  else if(!ready&&!s.upper)foot(longEnough?'山地复试':'悟道',longEnough?'field':'plan')
  break
 case 'defer':
  tab=3;title='暂缓突破';art=summit;sub='玄仙上品　◇　时日照旧'
  body=life()+note('山河自有它的变化。你决定再看看，也许明日才是好时候。')+tip('已验证的成果仍在。暂缓不会消耗这次突破所需的时间。')
  foot('结束修炼',toHome)
  if(canVisitYears(s,'slow'))visit('slow','静观内景')
  foot('再看准备','ready');break
 case 'proof':
  tab=3;title='突破依据';sub=pathName+'　◇　本人实证';art=blade?'剧情-一剑归风-v01':'剧情-支流成湖-v01'
  body=blade&&!s.swordProven?note('尚未在变化的风势中亲自验证剑法。'):blade?group('代表成果')+row('本道所创','一剑收放自如')+row('变化环境','风雨中反复验证')+row('持续运用','剑意稳定')+note('曾在多变的风势里反复试过同一剑，出剑有力，收势也能护住身边的人。'):s.upper?group('代表成果')+row('五行相生','自行建立循环')+row('第一颗星辰','独立存在')+row('山川与水行','自然降雨，河流自运')+row('空间与水行','改良运转方式')+
    note('水养山林，山林又改变水流。你收回灵力，天地依然能够自行调节。'):
    row('水行法则',longEnough?'第四层 · 深入运用':'稳定运用')+row('复杂环境验证',s.tested?'已通过':'尚未通过')+note('需要在山地改变风向后，验证新河道仍能维持水流。')
  body+=tip('按个人道路核验。其他道路可以用自己的剑法、疗法或阵法证明所学。')
  foot('回到准备','ready');break
 case 'risk':
  tab=3;title='检查风险';sub='稳固之前　◇　沿用当前寿元';art=summit
  body=life()+row('核心变化',s.upper?'500 年':'200 年')+row('后续稳固',s.upper?'1,500 年':'1,800 年')+
   row('按原上限扣除后',shortage?'余寿不足':y(s.limit-s.age-2000))+row('护法',s.guard?'已拟邀请 · 未确认':'尚未邀请')+
   note('当前运转平稳，未见异常。完成稳固之前，境界与自然寿元上限都不会改变。')
  foot(s.guard?'撤回邀请草稿':'拟邀护法',()=>{s.guard=!s.guard;go(page)});foot('回到准备','ready');break
 case 'confirm':
  tab=3;title='整理周天';sub=realm+'　◇　行功前确认';art=room
  timeline('预计共需 · 年','2,000',1)
  body=life()+row('主修道路',pathName)+row('复核元神与仙种','能够承载')+row('整理灵力','已就绪')+
   note('下一步将展开法则，调和元神与生命本源。核心变化需用去 '+y(s.upper?500:200)+'，之后还须稳固。')
  foot('暂缓','ready');foot('展开法则',()=>{studyBreak(s);go(s.core?'core':'ready')})
  break
 case 'core':
  tab=3;locked=true;title='重立循环';sub='核心变化已成　◇　尚未晋升';art='剧情-支流成湖-v01'
  body=life()+row('当前境界',realm)+row('当前寿元上限',y(s.limit))+row('核心变化已用',s.upper?'500 年':'200 年')+
   row('仍需稳固',s.upper?'1,500 年':'1,800 年')+note((blade?'剑势落尽，气息仍与剑意相合。':'你松开了对水行的牵引，让元神、仙种与灵力彼此呼应。')+'新的循环还需要时间稳固。')+
   tip('稳固完成后，统一更新境界和寿元。关闭试阅后可以从此处继续。')
  if(blade)art='剧情-一剑归风-v01'
  if(canVisitYears(s,'still'))visit('still',blade?'再行一剑':'静观山河')
  foot('完成稳固',()=>{studySettle(s);go(s.upper?'quiet':'result')})
  break
 case 'quiet':
  full=true;locked=true;art=bird;title='玄仙圆满'
  body='<div class="stillWords"><span>原来如此。</span><h2>玄仙圆满</h2></div>'
  foot('再坐一会儿','rest');foot('查看所得','result')
  break
 case 'rest':
  full=true;locked=true;art=bird;title='山河如故'
  foot('回到山间','quiet');break
 case 'result':
  tab=3;locked=true;title=realm;art=s.upper?bird:'剧情-支流成湖-v01';sub=s.upper?'一道圆融　◇　稳固完成':'由用入掌　◇　稳固完成'
  body=life()+row('本次突破','2,000 年')+row('自然寿元上限',y(s.limit))+row('元神与仙种','高度协调')+
   row(pathName,s.upper?'当前层次圆融':'深入运用')+row('天地运用',s.upper?'进一步深化':'山川水行相应')+
   note(s.upper?'你已经走到了玄仙境的尽头。此后的路，依然可以由你自己选择。':'谷口的风又吹起来了。山涧依旧有水，顺着你开辟的河道流过。')+
   tip(blade?'这一剑已经收尽，山中的风还没有停。':s.upper?'山还是那座山。枝头的鸟儿，甚至没有飞走。':'进入上品试阅可单独查看日后冲击圆满的情境。')
  foot('自由行动',toHome)
  if(s.upper){foot('回望山河','quiet');foot('返回故乡','homeward');foot('此刻所想','after')}
  else foot('上品试阅',switchSample)
  break
 case 'homeward':
  tab=3;locked=true;art=summit;title='归乡之前';sub='跨界通行　◇　尚未启程'
  body=row('目的地','人间 · 故乡')+row('通道位置','待查证')+row('界壁通行','尚未确认')+note('飞升时走过的古道，如今未必还能通行。先去查明归途。')
  foot('回到山间','result');break
 case 'after':
  tab=3;locked=true;art=bird;title='此刻所想';sub='玄仙圆满　◇　'+(blade?'剑意随风':'山河如故')
  body=options(['继续观察天地变化','检查混元仙种','查看所悟法则','感受生命结构','向故人报信','记下这一天','尝试创立功法','在这里坐一会儿'],i=>{
   if(i===7)return go('rest')
   if(i===5)s.note=true
   s.after=i;go(page)
  },s.after,'alarmOptions')+note([
   blade?'山间的风又转了方向。落叶打着旋飘远了。':'枝头微动，风过水面。河流仍沿自己的路向前。',
   '从前要一遍遍调整的五行灵光，如今已经自行流转。',
   blade?'剑意已能顺势而收。出剑与归剑之间，尚有无数变化。':'水行与山势相应。新的领会只落在亲自验证过的地方。',
   '元神、仙种与灵力自然契合。余寿 '+remain+'。',
   '想告诉故人，你终于想明白了。还要先确认对方的传讯路径。',
   '此生行迹　·　'+age+(blade?'，一剑归势':'，山河如故')+'，玄仙圆满。',
   blade?'你从收剑的余势里，想到了下一式。':'你想从这一段水势起笔，写下新功法的第一式。'
  ][s.after]||(blade?'收剑时的风还在。':'树上的小鸟仍停在原处。'))
  foot('查看所得','result');break
 }
 if(blade&&['ready','quiet','rest','result','after'].includes(page))art='剧情-一剑归风-v01'

 if(s.arrangement&&page==='record')body+=tip('入关安排　·　'+s.arrangement)

 const nav=locked?'':s.upper?'<nav>'+btn('突破准备','ready',page==='ready'?'chosen':'')+btn('本人实证','proof',page==='proof'?'chosen':'')+btn('风险与护法','risk',page==='risk'?'chosen':'')+'</nav>':
  '<nav>'+steps.map((text,i)=>btn(text,['diagnosis','plan','review','ready'][i],tab===i?'chosen':'')).join('')+'</nav>'
 const controls='<footer>'+bottom.map(([name,to],i)=>btn(name,to,i===bottom.length-1?'prime':'')).join('')+'</footer>'
 const panel=full?body+controls:'<section data-study="'+page+'">'+nav+'<small>'+sub+'</small><h2>'+title+'</h2>'+body+controls+'</section>'
 d.style.backgroundSize='cover';d.style.backgroundPosition='center'
 d.style.setProperty('--peak','url("'+art+'.png")')
 d.innerHTML='<div class="years '+(full?'panorama '+page:'')+'">'+decor+
  (!full?'<div class="studyHead">'+seal('修')+'漫长修行<small>'+realm+'　·　独立试阅</small></div>':'')+
  (legend?'<div class="studyLegend">'+legend+'</div>':'')+(!locked||page==='result'&&s.upper?sample():'')+panel+
  '<button class="closeTrial" aria-label="回到玄仙修炼">×</button></div>'
 d.querySelector('.closeTrial').onclick=toHome
 if(page==='quiet'||page==='rest'){
  const sound=new Audio('剧情-'+(blade?'木剑归势':'溪声留鸟')+'-v01.wav')
  sound.loop=!blade;sound.volume=.29
  const mute=document.createElement('button')
  mute.textContent=s.quietMuted?'开启声音':'静音'
  mute.onclick=()=>{
   s.quietMuted=!s.quietMuted
   if(s.quietMuted)sound.pause()
   else sound.play().catch(()=>{})
   mute.textContent=s.quietMuted?'开启声音':'静音'
  }
  d.querySelector('footer').prepend(mute)
  const halt=()=>{sound.pause();watch.disconnect();document.removeEventListener('visibilitychange',hidden)}
  const hidden=()=>{if(document.hidden)sound.pause()}
  const watch=new MutationObserver(()=>{if(!mute.isConnected||!d.open)halt()})
  watch.observe(d,{childList:true,attributes:true,attributeFilter:['open']})
  document.addEventListener('visibilitychange',hidden)
  if(!s.quietMuted)sound.play().catch(()=>{})
 }
 d.querySelectorAll('[data-do]').forEach(b=>b.onclick=()=>actions[+b.dataset.do]())
 const term=d.querySelector('#studyTerm'),reserve=d.querySelector('#reserve')
 if(term)term.onchange=()=>{s.duration=+term.value;go('plan');d.querySelector('#studyTerm').focus()}
 if(reserve)reserve.onchange=()=>{s.reserve=Math.min(s.limit-s.age,Math.max(0,Math.trunc(+reserve.value)));reserve.value=s.reserve}
 d.querySelectorAll('[data-stop]').forEach(b=>b.onchange=()=>{
  const i=+b.dataset.stop;s.flags[i]=b.checked;go('plan');d.querySelectorAll('[data-stop]')[i].focus()
 })
 d.focus()
}

// 直达场景沿用同一套时间与突破结算。重载后回到所选起点。
;(()=>{
 const previews=["玄仙瓶颈","山地复试","玄仙闭关","闭关委托","闭关准备","星辰急讯","功法停滞","一元出关","岁月回顾","水行实证","上品突破","圆满准备","突破依据","稳固风险","重立循环","原来如此","玄仙圆满","圆满八选"]
 const id=previews.indexOf(entry)
 if(id<0)return
 startHigh()
 const upper=id>=11,s=newStudy(upper)
 ascent.high.practice={current:upper?'upper':'middle',middle:upper?newStudy(false):s,upper:upper?s:newStudy(true)}
 if(id===5){s.duration=1000000;s.flags[6]=false}
 if(id===6)s.method=1
 if(id>=5&&id<=10)studyAdvance(s)
 if(id>=8&&id<=10)studyFinish(s)
 if(id===9||id===10){s.targets.fill(true);s.tested=true}
 if(id>=14)studyBreak(s)
 if(id>=15)studySettle(s)
 studyView(s,['diagnosis','field','plan','trust','check','alarm','gather','gather','review','field','ready','ready','proof','risk','core','quiet','result','after'][id])
})()
