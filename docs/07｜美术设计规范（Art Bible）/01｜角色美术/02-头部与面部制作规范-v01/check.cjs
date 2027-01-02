// Node.js 22+，只读取本项目固定版本的美术试配资料。
const fs=require('node:fs'),assert=require('node:assert/strict'),vm=require('node:vm')
process.chdir(__dirname)
const read=p=>fs.readFileSync(p,'utf8').trim()
const load=p=>JSON.parse(read('../02-'+p+'.json'))
const source=n=>load(n+'-v01/试配')
const gallery='../02-头部与面部全系统联调-v01/'
const {skulls,faces,ages,cohort}=vm.runInNewContext(read(gallery+'data.js')+'\n'+read(gallery+'model.js')+'\n;({skulls,faces,ages,cohort})')
const hair=load('完整发型系统-v01/发型试配'),color=source('毛发颜色与年龄变化')
const brow=source('眉毛与胡须系统'),eye=source('眼睛与眼神系统'),lip=source('嘴唇与口部系统')
const skin=source('面部皮肤与细节系统'),ear=source('耳部基础形体系统')
const letters=s=>Object.fromEntries(s.split(' ').map((v,i)=>['ABCDEFGH'[i],v]))
const codes=(s,k)=>Object.fromEntries(s.map((v,i)=>[k+String(i+1).padStart(2,'0'),v]))
function axes(s){
 const names=s.names||s.labels
 const types=s.types.map(t=>({id:t.id,name:t.name,v:t.v||t.values}))
 for(const t of types)assert(t.v.length===names.length&&t.v.every(x=>Number.isInteger(x)&&x>=1&&x<=5),t.id)
 return {axes:names,levels:s.levels||[1,2,3,4,5],types}
}
const doc={
 version:'art.head.v1',scope:'成人头面美术候选与复核，按模块解析编号。权重只用于试配。',
 limitsPercent:{脸宽:10,脸长:10,眼睛大小:10,眼间距:8,眉毛高度:8,鼻梁长度:8,嘴宽:10,下巴长度:8,耳朵大小:10},
 skull:codes(skulls,'H'),face:codes(faces,'F'),forehead:load('额头四项随机试配-v01'),temple:load('太阳穴四项随机试配-v01'),
 hairline:letters('圆拱 方平 浅弧 美人尖 M形后移 三角开口 偏斜 波浪'),
 sideburn:{shape:letters('尖角 圆弧 平底 斜底 前弯 细尖 宽扇 散束'),axes:['长度','宽度','密度','边缘细碎'],range:[1,5]},
 hair:{...hair,fringe:letters('露额 短碎 齐眉 斜扫 中分帘'),side:letters('收净 贴耳短束 离面弯束 及颌 及肩')},
 color:{natural:color.plates[0].columns,weights:color.naturalWeights,ages,stageWhiteRanges:color.stageWhiteRanges,browDelay:color.browDelay,beardAdvance:color.beardAdvance},
 brow:brow.brows.map(({darkPercent,...v})=>v),beard:{zones:brow.zones,types:brow.beards},
 eye:{types:eye.eyes,folds:eye.folds,iris:eye.colors.map((name,i)=>({name,hex:eye.hex[i],access:i<4?'普通候选':'需显现记录'}))},
 nose:axes(source('鼻部基础形体系统')),lip:{...axes(lip),colors:lip.colors,teeth:lip.teeth,motion:lip.motion},
 ear:{...axes(ear),gear:ear.gear},jaw:axes(source('下巴下颌与面部骨相')),
 skin:{tones:skin.tones.map((name,i)=>({name,hex:skin.skin[i]})),fields:skin.fields,rule:'magic 只读已显现记录，普通池关闭'},
 scales:{reference:120,daily:140,review:[100,120,140,160],unit:'1080p 标准成年人净高 px'}
}
const groups={brow:doc.brow,beard:doc.beard.types,eye:doc.eye.types,nose:doc.nose.types,lip:doc.lip.types,ear:doc.ear.types,jaw:doc.jaw.types}
for(const [k,n] of Object.entries({brow:16,beard:12,eye:20,nose:10,lip:12,ear:8,jaw:8})){
 assert.equal(groups[k].length,n,k)
 assert.equal(new Set(groups[k].map(t=>t.id)).size,n,k)
}
assert.equal(new Set(cohort.map(r=>r.id)).size,48)
const conflicts=[]
for(const r of cohort){
 for(const [k,g] of Object.entries(groups))assert(g.some(t=>t.id===r[k]),r.id+k)
 const style=hair.styles.find(s=>s.key===r.style)
 assert(style&&style.name===r.hair,r.id)
 const [length,quantity,,,side]=r.flow
 if(+length<style.minLength||+quantity<style.minQuantity)conflicts.push(r.id)
 assert(doc.hair.side[side]&&doc.hair.fringe[r.fringe]&&doc.hairline[r.edge[0]]&&doc.sideburn.shape[r.edge[2]],r.id)
 assert(/^T[1-5]{4}$/.test(r.edge[1])&&r.edge.slice(3).join('').match(/^[1-5]{4}$/),r.id)
 assert(skulls[r.skull]&&faces[r.face]&&doc.skin.tones[r.tone]&&doc.ear.gear.includes(r.gear),r.id)
 assert(doc.eye.iris.some(t=>t.name===r.iris&&t.access==='普通候选')&&Math.abs(r.gap-100)<=doc.limitsPercent.眼间距,r.id)
}
assert.equal(conflicts.length,0,'发长或发量不足 '+conflicts.join(','))
const file='参数字典.json',out=JSON.stringify(doc,null,2)+'\n'
if(process.argv.includes('--write'))fs.writeFileSync(file,out)
else assert(read(file).replaceAll('\r\n','\n')===out.trim(),'字典与来源不一致，请核对版本')
console.log('48 人部件与参数字典校验完成')
