const fs=require('node:fs');
const plan=JSON.parse(fs.readFileSync('My project/Assets/Village/Village.json','utf8'));
const html=fs.readFileSync('tools/village/plan.html','utf8').replace('PLAN_DATA',JSON.stringify(plan));
new Function(html.split('<script>')[1].split('</script>')[0]);
fs.writeFileSync('docs/07｜美术设计规范（Art Bible）/02｜场景美术/初始山村-v03.html',html);
