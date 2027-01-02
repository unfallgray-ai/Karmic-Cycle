// 正面结构草图。以人物右侧为屏幕左侧。
function portrait(r,age,clean){
 const [e,b,n,l,a,j,h]=['eye','brow','nose','lip','ear','jaw','beard'].map(k=>item(r,k))
 const gr=layers(r,age),skin=data.colors[r.tone],ink='#482f29',shade='#905541'
 const gray=p=>'hsl(24 '+(24-p*.2)+'% '+(14+p*.72)+'%)'
 const hair=gray(gr.hair),beard=gray(gr.beard),brow=gray(gr.brow)
 const p=(d,f='none',s=ink,w=1.3)=>'<path d="'+d+'" fill="'+f+'" stroke="'+s+'" stroke-width="'+w+'"/>'
 const dot=(x,y,w,g,f)=>'<ellipse cx="'+x+'" cy="'+y+'" rx="'+w+'" ry="'+g+'" fill="'+f+'"/>'
 let out='',front='',back=''
 const [fw,fl,fj]=[[0,0,0],[5,-4,3],[-4,7,-3],[5,1,6],[1,7,5],[3,-5,4],[4,2,-5],[4,-1,-6],[-3,1,7],[-2,6,-3],[3,0,-7],[4,1,-1]][r.face]
 const w=54+fw+[0,-1,1,0,4,-4][r.skull]+r.forehead[1],top=31-[0,0,1,7,-4,2][r.skull]
 const nose=126+(n.values[6]-3)*2,lip=nose+17+(l.v[5]-3),y=lip+30+fl+(j.v[0]-3)*1.2
 const jaw=42+fj+3*(j.v[4]-3)+age*.55,chin=12+3*(j.v[1]-3),z=54+fw+j.v[7]-3
 const gaze=clean?'正视':r.gaze,smile=gaze==='含笑'?4:0
 if(!clean&&/髻|高束/.test(r.hair))out+=dot(0,23,22,19,hair)
 for(const sign of [-1,1]){
  const wrap=s=>'<g transform="scale('+sign+' 1)">'+s+'</g>'
  const earY=107-(a.v[1]-3)*2
  back+=wrap(dot(z,earY,8+a.v[2],16+a.v[0]+a.v[6],shade)+dot(z,earY,7+a.v[2],15+a.v[0]+a.v[6],skin)+p('M'+z+' '+earY+'q10 -14 4 5','none',shade))
  if(!clean&&r.gear!=='无耳饰')back+=wrap(dot(z+3,earY+20,3,3,'#b99553')+(r.gear==='青玉长坠'?dot(z+3,earY+31,3,8,'#518e7b'):''))
  const corner=y-29-(j.v[3]-3)*3
  front+=wrap(p(`M-0.5 ${top} Q${w+4} ${top} ${w} 86 L${z} 108 Q${z+j.v[6]-4} 126 ${jaw} ${corner} Q${jaw-j.v[5]} ${corner+9} ${chin} ${y-2} Q9 ${y} -0.5 ${y}`,skin,shade))
  const open=gaze==='合眼'?0:e.open*.26*(gaze==='垂眸'||smile ? .55 : 1)
  const x=22*r.gap/100,ew=e.width*.13,dy=-e.tilt*.32
  const D=100+dy
  let mark=p(`M${x-ew} 100 Q${x} ${100-open*1.3} ${x+ew} ${D} Q${x} ${100+open*.7} ${x-ew} 100`,open?'#f7ebe0':'none')
  if(open)mark+=dot(x+sign*({'侧望':5,'回看':-4}[gaze]||0),99+dy*.25+(gaze==='垂眸'?1:0),3.6,Math.min(4,open*.41),['#271c19','#483029','#724737'][['乌褐','深棕','栗棕'].indexOf(r.iris)])
  mark+=p(`M8 86 Q25 ${78-b.tip*.2} ${9+b.length*.3} ${85-b.tip*.4} Q25 ${81+b.density} 8 ${86+b.density}`,brow,brow)
  mark+=p(`M6 104 Q4 113 ${7+n.values[3]} ${nose-4} q3 5 -5 4`,'none',shade)
  const edge=55-3*r.forehead[0]+(r.edge[0]==='D'?7:0)
  mark+=p(`M-0.5 ${top-6} Q${w+10} ${top-5} ${w+2} 90 L${w-3} ${94+Number(r.edge[3])*3} Q${w-6} 48 -0.5 ${edge}`,hair,hair)
  if(age>=2)mark+=p('M40 104l6 2 M15 127q6 4 8 14','none',shade,.85)
  if(!clean&&h.mask[3]==='1')mark+=p(`M${z-3} 112 L${jaw} ${corner} L14 ${y-3}`,'none',beard,h.id==='H01'?2:8)
  if(!clean&&h.mask[0]==='1')mark+=p(`M1 ${lip-6} Q11 ${lip-8} 22 ${lip+1}`,'none',beard,h.id==='H01'?1:4)
  if(r.skin==='鼻颊雀斑')for(let q=0;q<7;q++)mark+=dot(16+q*3,113+q*q%7,.7,.7,shade)
  if((r.side==='左'?1:-1)===sign){
   if(r.skin==='颊痣')mark+=dot(32,124,1.7,1.7,ink)
   if(r.skin==='颧部旧痕')mark+=p('M42 112l-10 13','none','#bc8069',2)
  }
  out+=wrap(mark)
 }
 const m=16+(l.v[0]-3)*1.6,c=lip-smile-(l.v[4]-3)
 out+=p(`M${-m} ${c} Q0 ${lip-2*l.v[1]} ${m} ${c} Q0 ${lip+2*l.v[2]} ${-m} ${c}`,'#ae6456',shade)+p(`M${-m} ${c} Q0 ${lip+smile} ${m} ${c}`)
 if(!clean&&h.mask[2]==='1')out+=p(`M-16 ${y-9} Q0 ${y-4} 16 ${y-9} Q12 ${y+6+h.length*27} 0 ${y+8+h.length*27} Q-14 ${y+4} -16 ${y-9}`,beard,beard)
 return '<svg viewBox="-88 0 176 240" xmlns="http://www.w3.org/2000/svg">'+back+front+out+'</svg>'
}
