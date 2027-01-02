// 在本目录执行 node build.cjs。读取相邻版本的只读原表。
const fs=require('node:fs'), assert=require('node:assert/strict')
process.chdir(__dirname)
const dirs=['完整发型系统','毛发颜色与年龄变化','眉毛与胡须系统','眼睛与眼神系统','鼻部基础形体系统','嘴唇与口部系统','耳部基础形体系统','面部皮肤与细节系统','下巴下颌与面部骨相'].map(n=>'../02-'+n+'-v01/')
const read=p=>fs.readFileSync(p,'utf8').trim()
const json=p=>JSON.parse(read(p))
const ids=Array.from({length:48},(_,i)=>(i<24?'M':'F')+String(i%24+1).padStart(2,'0'))
function table(p){
 const [header,...rows]=read(p).split(/\r?\n/)
 const keys=header.split(','), map={}
 assert.equal(rows.length,48,p)
 for(const row of rows){
  const a=row.split(',')
  assert(!row.includes('"')&&a.length===keys.length,row)
  map[a[0]]=Object.fromEntries(keys.map((k,i)=>[k,a[i]]))
 }
 assert.deepEqual(Object.keys(map).sort(),ids.slice().sort(),p)
 return map
}
const tables=dirs.map((d,i)=>table(d+(i?'48人复核':'48人试配')+'.csv'))
tables.push(table('../02-发缘三区联合-v01-目标与复核.csv'))
const [,color,brow,eye,nose,lip,ear,skin,jaw]=dirs.map((d,i)=>json(d+(i?'试配':'发型试配')+'.json'))
const data={dirs,forehead:json('../02-额头四项随机试配-v01.json'),ranges:color.stageWhiteRanges,colors:skin.skin,tones:skin.tones,eyes:eye.eyes,brows:brow.brows,beards:brow.beards,noses:nose.types,lips:lip.types,ears:ear.types,jaws:jaw.types,rows:[]}
for(const id of ids){
 const [h,c,b,e,n,l,a,s,j,r]=tables.map(t=>t[id])
 for(const [x,y] of [[h.名称,c.发型],[h.名称,b.发型],[h.名称,e.发型],[h.名称,n.发型],[b.建议眉形,e.上游眉形],[e.目标神态,n.神态],[e.目标神态,l.原神态],[n.目标鼻型,l.原鼻型],[l.目标唇形,a.上游唇形],[a.目标耳饰,s.上游耳饰],[a.目标耳饰,j.上游耳饰],[s.试配目标,j.上游皮肤目标]])assert.equal(x,y,id+' '+x+' / '+y)
 const code=(list,key)=>{const item=list.find(t=>t.id+' '+t.name===key);assert(item,id+' '+key);return item.id}
 data.rows.push({id,hair:h.名称,style:h.结构,fringe:h.刘海目标,flow:[h.长度建议,h.发量建议,h.蓬松建议,h.卷曲建议,h.耳侧建议],edge:[r.发际线,r.太阳穴,r.鬓角,r.目标长度,r.目标宽度,r.目标密度,r.目标边缘细碎],color:c.观感归类,brow:code(data.brows,b.建议眉形),beard:code(data.beards,b.近似须型),gaze:e.目标神态,nose:code(data.noses,n.目标鼻型),lip:code(data.lips,l.目标唇形),ear:code(data.ears,a.目标耳型),gear:a.目标耳饰,skin:s.试配目标,jaw:code(data.jaws,j.目标颏型),check:[h.复核,c.制作关注,b.检查点,e.检查点,n.检查点,l.复核重点,a.复核重点,s.复核重点,j.检查项]})
}
fs.writeFileSync('data.js','const data='+JSON.stringify(data,null,1)+'\n')
console.log('48 × 12 OK')
