import {readdir,readFile} from 'node:fs/promises';
import {spawnSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';
const root=new URL('../',import.meta.url);
for(const dir of ['src/','scripts/','test/']){
  for(const name of await readdir(new URL(dir,root),{recursive:true})){
    if(!/\.(m?js)$/.test(name))continue;
    const path=fileURLToPath(new URL(dir+name.replaceAll('\\','/'),root));
    const result=spawnSync(process.execPath,['--check',path],{stdio:'inherit'});
    if(result.status!==0)process.exit(1);
  }
}
const html=await readFile(new URL('index.html',root),'utf8');
for(const m of html.matchAll(/(?:src|href)="\.\/([^"]+)"/g))await readFile(new URL(m[1],root));
console.log('Syntax and entry files OK');
