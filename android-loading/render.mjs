import {chromium} from 'playwright-core'; import http from 'http'; import fs from 'fs'; import path from 'path'; import {spawn} from 'child_process';
const a=Object.fromEntries(process.argv.slice(2).map(s=>s.split('='))); const w=+a.w||540,h=+a.h||960,n=+a.n||4,fps=+a.fps||30;
const mt={'.html':'text/html','.js':'text/javascript','.png':'image/png'};
const srv=http.createServer((q,s)=>{const p=path.join(process.cwd(),decodeURI(q.url.split('?')[0]));fs.readFile(p,(e,d)=>{s.writeHead(e?404:200,{'content-type':mt[path.extname(p)]||'text/plain'});s.end(d)})}).listen(0,'127.0.0.1');await new Promise(r=>srv.on('listening',r));
const b=await chromium.launch({executablePath:fs.existsSync('/opt/pw-browsers/chromium')?undefined:undefined,channel:undefined,...(a.exe?{executablePath:a.exe}:{}),args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});
const p=await b.newPage({viewport:{width:w,height:h}});p.on('console',m=>console.log('[js]',m.text()));p.on('pageerror',e=>console.log('[err]',e.message));
await p.goto(`http://127.0.0.1:${srv.address().port}/scene.html?w=${w}&h=${h}&n=${n}&fps=${fps}`);await p.waitForFunction('window.ready',null,{timeout:120000});
const grab=async f=>Buffer.from((await p.evaluate(f=>{frame(f);return document.querySelector('canvas').toDataURL('image/png')},f)).split(',')[1],'base64');
if(a.t){for(const t of a.t.split(',')){const s=Date.now();fs.writeFileSync(`${a.out||'f'}_${t}.png`,await grab(Math.round(t*fps)));console.log(t,Date.now()-s,'ms')}}
else{fs.mkdirSync(a.dir,{recursive:true});const s=Date.now();for(let f=+a.from||0;f<+a.to;f+=+a.step||1){const o=`${a.dir}/${String(f).padStart(4,'0')}.png`;if(fs.existsSync(o))continue;fs.writeFileSync(o,await grab(f))}console.log('done',(Date.now()-s)/1000)}
await b.close();srv.close();
