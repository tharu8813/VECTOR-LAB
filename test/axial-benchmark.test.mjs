import test from 'node:test';
import assert from 'node:assert/strict';
import {validateAxialBenchmark} from '../scripts/validate-axial-benchmark.mjs';
const header='backend,run,mode,ticks,mean_ms,p50_ms,p95_ms,max_ms,p95_budget_met';
const tickHeader='backend,phase,tick,step_ms,speed_m_s,gear';
const order=['off','on','on','off'];
function fixture(){
    const summary=[header,...order.map((mode,i)=>'IL2CPP,'+(i+1)+','+mode+',960,3.2,3.2,3.2,3.2,false')].join('\n');
    const trace=[tickHeader,...Array.from({length:960},(_,i)=>'IL2CPP,'+(i<360?'launch':i<600?'steer':i<840?'brake':'reverse')+','+(i+1)+',3.2000,1.0000,1')].join('\n');
    return {summary,traces:Array(4).fill(trace)};
}
test('valid complete ABBA accepts missed budget as diagnostic',()=>{
    const f=fixture();const rows=validateAxialBenchmark(f.summary,f.traces);
    assert.equal(rows.length,4);assert.equal(rows[1].budgetMet,false);
});
test('rejects missing run, wrong backend, incorrect summary, incorrect budget, trace divergence and missing tick',()=>{
    const f=fixture();
    for(const bad of [f.summary.replace('IL2CPP','Mono'),f.summary.replace('3.2,3.2,3.2,3.2','3.2,3.2,3.2,4.2'),f.summary.replace('false','true'),f.summary.split('\n').slice(0,-1).join('\n')])
        assert.throws(()=>validateAxialBenchmark(bad,f.traces));
    for(const bad of [f.traces[0].replace('1.0000','2.0000'),f.traces[0].replace('launch','brake'),f.traces[0].replace('3.2000','NaN'),f.traces[0].split('\n').slice(0,-1).join('\n')])
        assert.throws(()=>validateAxialBenchmark(f.summary,[f.traces[0],bad,...f.traces.slice(2)]));
});
