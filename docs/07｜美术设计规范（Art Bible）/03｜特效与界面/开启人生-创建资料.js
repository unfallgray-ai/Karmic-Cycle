// 本地预览通过 URL 片段传递本轮选择，不写入正式存档。
const stages=['名姓由来','镜中容貌','过往岁月','人生所向','天生所长','岁月成形','确认此生']
const draft=location.hash.startsWith('#kc=')?JSON.parse(decodeURIComponent(location.hash.slice(4))):{}
const stage=stages.findIndex(n=>decodeURIComponent(location.pathname).endsWith('开启人生-'+n+'.html'))
function visit(index,edit=false){
 const q=new URLSearchParams({name:draft.name||'沈长安',primary:draft.primary||'',secondary:draft.secondary||'',hidden:draft.hidden?'1':'0',from:'draft'})
 if(edit)q.set('edit','1')
 location.href='开启人生-'+stages[index]+'.html?'+q+'#kc='+encodeURIComponent(JSON.stringify(draft))
}
function continueDraft(values){
 Object.assign(draft,values)
 visit(new URLSearchParams(location.search).has('edit')?6:stage+1)
}
if(stage===0){
 if(draft.identity){fields.forEach((f,i)=>f.value=draft.identity[i]);auto=draft.auto;family=draft.family;$('follow').checked=draft.follow;render()}
 $('next').onclick=()=>continueDraft({identity:read(),name:read()[0]+read()[1],auto,family,follow:$('follow').checked})
}
if(stage===1){
 if(draft.look){state=draft.look;render()}
 $('next').onclick=()=>continueDraft({look:state,appearance:groups.map((g,i)=>g[state.selected[i]])})
}
if(stage===2){
 finish=()=>{$('brief').close();continueDraft({})}
 $('finish').onclick=finish
}
if(stage===3){
 if(draft.primary!==undefined){
 picks=[draft.primary,draft.secondary].map(n=>{const k=data.findIndex(t=>t[0]===n);return k<0?null:k})
 immersive=!!draft.hidden;render(picks[0]??2)
 }
 $('next').onclick=()=>continueDraft({primary:data[picks[0]]?.[0]||'',secondary:data[picks[1]]?.[0]||'',hidden:immersive})
}
if(stage===4){
 if(draft.talents){
 selected=[...traits,...flaws].filter(t=>[...draft.talents,...draft.flaws].includes(t.n))
 if(params.has('edit'))changePage(true)
 }
 $('next').onclick=()=>{
 if(!custom)return changePage(true)
 continueDraft({hidden,talents:positive(selected).map(t=>t.n),flaws:negative(selected).map(t=>t.n),talentLeft:left(selected)})
 }
}
if(stage===5){
 if(draft.base){base=draft.base;points=draft.points;render()}
 $('next').onclick=()=>continueDraft({hidden,base,points})
}
if(stage<6&&new URLSearchParams(location.search).has('edit')){
 $('next').textContent='返回确认'
 const cancel=$(stage===0?'prev':'back')
 cancel.textContent='取消修改'
 cancel.onclick=()=>history.back()
}
