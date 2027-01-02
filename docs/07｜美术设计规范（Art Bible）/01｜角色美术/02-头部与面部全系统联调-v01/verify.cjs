const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict')
process.chdir(__dirname)
const code=['data.js','model.js','portrait.js'].map(p=>fs.readFileSync(p,'utf8')).join('\n')
vm.runInNewContext(code+'\n('+verify.toString()+')()', {assert,fs,console})
function verify(){
 const stats=audit(1000)
 assert.equal(stats.unique,1000)
 assert.equal(stats.coverage.join(','),'6,12,20,16,10,12,8,8')
 assert.equal(stats.mixed,24)
 assert.equal(new Set(cohort.map(signature)).size,48)
 for(const r of cohort.concat(Array.from({length:1000},(_,i)=>create(i+1)))){
  if(r.id.startsWith('R'))assert.deepEqual(r,create(r.seed))
  const before=JSON.stringify(r)
  let white=-1
  assert(r.gap>=92&&r.gap<=108&&r.forehead.every(v=>v>=-2&&v<=2))
  for(let a=0;a<5;a++){
   const g=layers(r,a)
   assert(g.hair>=white&&g.hair<=100&&g.brow<=g.hair)
   assert.equal(g.beard===null,r.beard==='H00')
   white=g.hair
   for(const clean of [true,false])assert(!/undefined|NaN|Infinity/.test(portrait(r,a,clean)),r.id)
  }
  assert.equal(before,JSON.stringify(r))
 }
 const csv=[['编号',...Object.keys(fields(cohort[0])),'对看','相同项数','检查重点'],...cohort.map(r=>{
  const {near,best}=closest(r,cohort)
  return [r.id,...Object.values(fields(r)),near.id,best,checks(r)]
 })]
 fs.writeFileSync('48人联调.csv','\ufeff'+csv.map(row=>row.map(s=>'"'+String(s).replaceAll('"','""')+'"').join(',')).join('\n')+'\n')
 console.log(stats)
}
