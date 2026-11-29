import {readFileSync} from 'node:fs';
import {pathToFileURL} from 'node:url';

const order=['off','on','on','off'];
const phases=[['launch',360],['steer',240],['brake',240],['reverse',120]];
const phaseByTick=phases.flatMap(([name,n])=>Array(n).fill(name));
const summaryHeader='backend,run,mode,ticks,mean_ms,p50_ms,p95_ms,max_ms,p95_budget_met';
const tickHeader='backend,phase,tick,step_ms,speed_m_s,gear';
function require(ok,message){if(!ok)throw new Error(message);}
function rows(text,header,count){
    const lines=text.replace(/^\uFEFF/,'').trimEnd().split(/\r?\n/);
    require(lines.shift()===header&&lines.length===count,'CSV header or row count: '+header);
    const cols=header.split(',').length;
    return lines.map(line=>{const row=line.split(',');require(row.length===cols,'CSV column count');return row;});
}
function number(value,label,nonnegative=false){
    require(/^-?\d+(?:\.\d+)?$/.test(value),'Invalid number: '+label);
    const n=Number(value);require(Number.isFinite(n)&&(!nonnegative||n>=0),'Invalid number: '+label);return n;
}
function near(actual,expected,label){
    // Per-tick CSV rounds to 4 decimals, summary to 6 decimals.
    require(Math.abs(actual-expected)<=0.000051+Number.EPSILON*Math.abs(expected),'Summary mismatch: '+label);
}
export function validateAxialBenchmark(summaryText,tickTexts){
    const summary=rows(summaryText,summaryHeader,4);
    require(tickTexts.length===4,'Expected four ABBA traces');
    let reference=null;
    return summary.map((row,i)=>{
        const [backend,run,mode,ticks,mean,p50,p95,max,budget]=row;
        require(backend==='IL2CPP'&&run===String(i+1)&&mode===order[i]&&ticks==='960','Invalid summary identity');
        const values=[mean,p50,p95,max].map((x,j)=>number(x,'summary '+j,true));
        require(values[1]<=values[2]&&values[2]<=values[3]&&values[0]<=values[3],'Invalid summary ordering');
        require(budget==='true'||budget==='false','Invalid budget flag');
        // At exactly 3.000000 the unrounded p95 may lie on either side.
        if(values[2]!==3)require((values[2]<3)===(budget==='true'),'Invalid budget flag');
        const trace=rows(tickTexts[i],tickHeader,960);
        const samples=trace.map(([b,phase,tick,ms,speed,gear],j)=>{
            require(b===backend&&phase===phaseByTick[j]&&tick===String(j+1),'Invalid tick identity');
            number(speed,'speed');require(Number.isSafeInteger(number(gear,'gear')),'Invalid gear');
            if(reference)require(speed===reference[j][4]&&gear===reference[j][5],'Driving trace mismatch');
            return number(ms,'step_ms',true);
        });
        if(!reference)reference=trace;
        const sorted=[...samples].sort((a,b)=>a-b);
        const rank=p=>sorted[Math.ceil(sorted.length*p)-1];
        [samples.reduce((a,b)=>a+b,0)/samples.length,rank(.5),rank(.95),rank(1)].forEach((v,j)=>near(values[j],v,'run '+run+' metric '+j));
        return {run:i+1,mode,mean:values[0],p95:values[2],budgetMet:budget==='true'};
    });
}
export function validateFiles(prefix,experiment){
    require(['axial','burst-axial'].includes(experiment),'Unknown experiment');
    const base=prefix+'-'+experiment;
    return validateAxialBenchmark(readFileSync(base+'-summary.csv','utf8'),
        order.map((mode,i)=>readFileSync(base+'-'+(i+1)+'-'+mode+'.csv','utf8')));
}
if(process.argv[1]&&import.meta.url===pathToFileURL(process.argv[1]).href){
    try{
        const [, ,prefix,experiment]=process.argv;
        require(prefix&&experiment,'Usage: validate-axial-benchmark.mjs <prefix> <experiment>');
        const result=validateFiles(prefix,experiment);
        console.log('VECTOR LAB AXIAL CSV VALID | '+experiment+' | '+JSON.stringify(result));
        console.log('3 ms candidate budget: '+(result.filter(r=>r.mode==='on').every(r=>r.budgetMet)?'MET':'MISSED'));
    }catch(error){console.error(error.message);process.exitCode=1;}
}
