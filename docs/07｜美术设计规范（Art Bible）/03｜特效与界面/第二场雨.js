// 第七日与回访共用同一条亲历。回看不会重新推进时间。
function openRainStory(world,listen=false){
 if(!world.firstRain)return
 const panel=document.createElement('dialog')
 panel.id='rainStory'
 panel.setAttribute('aria-label','第二场雨')
 document.querySelector('main').append(panel)
 const choices=['继续观察这场雨','检查星辰内部的水汽循环','进入混元仙种，比较两场雨的区别','尝试进一步完善内部生态','在河边种下一棵树','邀请重要人物前来看看','将这一天记入星辰纪事','不再进行干涉，让天地自行演化']
 const memory='星辰诞生后的第一千二百七十六年。\n这里，下起了第一场属于自己的雨。'
 const actions=[
  ['雨落河床','第一滴水落在手背。山石下，一条细流慢慢漫过了枯叶。','再看一会儿'],
  ['水汽回流','云气停在抬高的山峰前。雨落入溪，溪水又渗入两岸的泥土。','查看五行循环','cycle'],
  ['两场雨','仙种里的那场雨，给了你一个念头。这一次，水汽留在了真实的山谷里。','内外相照','compare'],
  ['沿溪察看','河床还有几段裸露的泥沙。可以先在上游涵养水土，等草木扎根。','记下养护计划'],
  ['河边新绿','你把一株幼树栽在河岸稍高处。雨水沿着嫩叶，滴进刚刚松过的泥土。','回到山谷'],
  ['山谷相邀','你想起一个人。待下次见面，想问问对方，愿不愿意来山谷里看看雨。','留作邀约'],
  ['星辰纪事','这一日的雨，已经记入了星辰纪事。','翻开纪事','history']
 ]
 let audio
 function stopSound(){
  if(audio){audio.close();audio=null}
 }
 // 只在玩家主动听雨时播放轻声的滤波噪声。浏览器禁用声音时仍可看雨。
 function sound(){
  if(!window.AudioContext||document.hidden)return
  try{
   audio=new AudioContext()
   const n=audio.sampleRate*5,buf=audio.createBuffer(2,n,audio.sampleRate)
   for(let channel=0;channel<2;channel++){
    const samples=buf.getChannelData(channel)
    let water=0
    for(let i=0;i<n;i++){
     const noise=Math.random()*2-1
     water=.974*water+.026*noise
     samples[i]=water+.15*noise
    }
   }
   const src=audio.createBufferSource(),gain=audio.createGain()
   src.buffer=buf;src.loop=true
   gain.gain.setValueAtTime(0,audio.currentTime)
   gain.gain.linearRampToValueAtTime(.16,audio.currentTime+3)
   src.connect(gain).connect(audio.destination)
   src.start()
  }catch{stopSound()}
 }
 function quiet(){
  stopSound()
  if(panel.open&&panel.querySelector('.hush'))panel.querySelector('.hush').textContent='听雨声'
 }
 function menu(focus=-1){
  stopSound()
  panel.classList.remove('listen')
  panel.innerHTML='<div class="valley"></div><div class="veil"></div><div class="drops"></div><button class="leave" aria-label="返回星辰">×</button><div class="words"><small>第 一 千 二 百 七 十 六 年　 ·　 暮</small>原来……<br>真的可以。</div><section><small>天 地 造 化　 ◇　 山 谷 初 雨</small><h2>第二场雨</h2><div class="answers"></div></section>'
  panel.querySelector('.leave').onclick=()=>panel.close()
  const answers=panel.querySelector('.answers')
  choices.forEach((t,i)=>{
   const b=document.createElement('button')
   b.innerHTML='<i>'+'一二三四五六七八'[i]+'</i>'+t
   b.onclick=()=>choose(i)
   answers.append(b)
  })
  if(panel.open)(answers.children[focus]||panel).focus({preventScroll:true})
 }
 function choose(i,preview=false){
  if(i>=6&&world.level===5)world.firstRain[2]=memory
  if(i===7){
   panel.classList.add('listen')
   panel.querySelector('section').innerHTML='<button class="hush">听雨声</button><button class="back">回到山谷</button>'
   panel.querySelector('.back').onclick=()=>menu(7)
   const toggle=panel.querySelector('.hush')
   toggle.onclick=()=>{
    if(audio)return quiet()
    sound()
    toggle.textContent=audio?'静音':'听雨声'
   }
   if(!preview)toggle.click()
   panel.focus()
   return
  }
  const [title,desc,action,to]=actions[i]
  const remember=text=>{
   if(world.level===5&&!world.events.some(e=>e[0]===1276&&e[2]===text))world.events.unshift([1276,0,text])
  }
  if(i===4)remember('在山谷的河岸种下一棵树。')
  const section=panel.querySelector('section')
  const label=world.level>5?'回 看　 ◇　 不 改 写 纪 事':'第 七 日　 ◇　 傍 晚'
  section.innerHTML='<small>'+label+'</small><h2>'+title+'</h2><p>'+desc+'</p><footer><button>再想想</button><button>'+action+'</button></footer>'
  section.querySelector('button').onclick=()=>menu(i)
  section.querySelector('button:last-child').onclick=()=>{
   if(i===3)remember('打算先在上游涵养水土。')
   if(i===5)remember('想邀故人来山谷看雨，尚未相约。')
   if(to){
    panel.close()
    if(to==='history')world.filter=0
    worldView(to)
   }else menu(i)
  }
  panel.focus()
 }
 panel.tabIndex=-1
 panel.oncancel=e=>{
  if(panel.classList.contains('listen')){e.preventDefault();menu(7)}
 }
 panel.onclose=()=>{
  stopSound()
  document.removeEventListener('visibilitychange',onHide)
  panel.remove()
  if(world.page==='history'&&document.getElementById('storm').open)worldView('history')
 }
 function onHide(){if(document.hidden)quiet()}
 document.addEventListener('visibilitychange',onHide)
 menu()
 panel.showModal()
 panel.focus()
 if(listen)choose(7,true)
}
