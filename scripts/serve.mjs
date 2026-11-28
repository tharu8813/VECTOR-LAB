import {createServer} from 'node:http';
import {readFile, realpath} from 'node:fs/promises';
import {resolve, sep, extname} from 'node:path';
import {fileURLToPath} from 'node:url';
const root = await realpath(fileURLToPath(new URL(process.argv.includes('--dist')?'../dist/':'../',import.meta.url)));
const port = Number(process.env.PORT || (process.argv.includes('--dist')?4173:5173));
const types = {'.html':'text/html; charset=utf-8','.js':'text/javascript; charset=utf-8','.css':'text/css; charset=utf-8','.glb':'model/gltf-binary','.json':'application/json','.png':'image/png'};
createServer(async (req,res)=>{
  try {
    if (!['GET','HEAD'].includes(req.method)) {res.writeHead(405,{Allow:'GET, HEAD'}).end();return;}
    const url = new URL(req.url,'http://localhost');
    const path = decodeURIComponent(url.pathname);
    const relative = path==='/'?'index.html':path.slice(1);
    if (relative!=='index.html'&&!relative.startsWith('src/')) {res.writeHead(404).end();return;}
    const target = resolve(root,relative);
    if (!target.startsWith(root+sep)) {res.writeHead(403).end();return;}
    const actual = await realpath(target);
    if (!actual.startsWith(root+sep)) {res.writeHead(403).end();return;}
    const data = await readFile(actual);
    res.writeHead(200,{'Content-Type':types[extname(actual)]||'application/octet-stream','Cache-Control':'no-store','X-Content-Type-Options':'nosniff'});
    res.end(req.method==='HEAD'?undefined:data);
  } catch {res.writeHead(404).end();}
}).listen(port,'127.0.0.1',()=>console.log('VECTOR LAB: http://127.0.0.1:'+port));
