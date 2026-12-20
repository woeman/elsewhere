const fs=require('node:fs');const path=require('node:path');process.chdir(__dirname);
const read=p=>fs.readFileSync(p,'utf8');
let html=read('src/ui.html').replace('/*CSS*/',()=>read('src/style.css')).replace('/*PARK*/',()=> 'window.SkatePark = '+read('park.json').trim()+';').replace('/*CORE*/',()=>read('src/core.js')).replace('/*COMMUTER*/',()=>read('src/commuter-data.js')+'\n'+read('src/commuter.js')).replace('/*APP*/',()=>read('src/app.js'));
fs.writeFileSync('index.html',html);console.log(path.resolve('index.html'));
