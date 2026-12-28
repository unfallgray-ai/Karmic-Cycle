// Independent 20 px raster check of the Unity walking corridors.
const {sites,paths}=require('../../My project/Assets/Village/Village.json');
const assert=require('node:assert/strict');
assert.equal(new Set(sites.map(s=>s.id)).size,35);
assert.equal(sites.filter(s=>s.id.startsWith('H')).length,18);
const xy=p=>[p.x*768/1672,p.y*324/941];
const walk=new Set();
function paint([x,y],[u,v],r){
 const dx=u-x,dy=v-y;
 for(let i=Math.ceil(Math.min(x,u)-r);i<=Math.max(x,u)+r;i++){
  for(let j=Math.ceil(Math.min(y,v)-r);j<=Math.max(y,v)+r;j++){
   const t=Math.min(1,Math.max(0,((i-x)*dx+(j-y)*dy)/(dx*dx+dy*dy||1)));
   if((i-x-t*dx)**2+(j-y-t*dy)**2<=r*r)walk.add(i+j*800);
  }
 }
}
for(const path of paths)for(let i=1;i<path.points.length;i++)
 paint(xy(path.points[i-1]),xy(path.points[i]),path.width/5);
for(const s of sites)paint(xy(s),xy(s),115/20);
for(const s of sites.filter(s=>!s.id.startsWith('P'))){
 const [a,b]=xy(s);
 for(let i=Math.ceil(a-7.8);i<a+7.8;i++)for(let j=Math.ceil(b-8.2);j<b-1.2;j++)walk.delete(i+j*800);
}
const key=s=>Math.round(xy(s)[0])+800*Math.round(xy(s)[1]);
const queue=[key(sites[0])],seen=new Map([[queue[0],0]]);
for(const p of queue)for(const d of [1,-1,800,-800]){
 if(!seen.has(p+d)&&walk.has(p+d)){
  queue.push(p+d);
  seen.set(p+d,seen.get(p)+1);
 }
}
assert.deepEqual(sites.filter(s=>!seen.has(key(s))).map(s=>s.name),[]);
console.log('Reached',sites.length,'sites. Four-way route estimates at 360 px/s:');
for(const s of sites)console.log(s.name,Math.round(seen.get(key(s))*20/360),'s');
