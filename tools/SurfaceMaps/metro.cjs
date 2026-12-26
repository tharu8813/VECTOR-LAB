// The boards of the underground station: everything is drawn in metro.html, nothing is taken from anywhere.
//   node metro.cjs <folder of the pictures> <new empty folder for work>
// Needs a browser of the Chromium family: set BROWSER, or Edge is taken.
const path=require('path'),fs=require('fs'),{execFileSync}=require('child_process');const [out,work]=process.argv.slice(2),edge=process.env.BROWSER||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
fs.mkdirSync(work,{recursive:true});const shot=path.resolve(work,'MetroSign.png');
execFileSync(edge,['--headless=new','--disable-gpu','--hide-scrollbars','--force-device-scale-factor=1','--no-first-run','--disable-extensions','--disable-sync','--virtual-time-budget=60000','--user-data-dir='+path.resolve(work,'profile'),'--window-size=2048,2048','--screenshot='+shot,'file:///'+path.join(__dirname,'metro.html').replace(/\\/g,'/')],{stdio:'ignore',timeout:100000});
fs.copyFileSync(shot,path.join(out,'MetroSign.png'));
