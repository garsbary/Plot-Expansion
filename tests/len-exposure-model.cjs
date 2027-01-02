// D-128–131 独立平衡模型，直接运行 node tests/len-exposure-model.cjs
// 每个单位为 0.25。只模拟成功清查、正常开店和明确列出的选择，不替代游戏回归。
'use strict';
const assert = require('node:assert/strict');
const tier = a => Math.ceil(a / 4);
function rate(a, count, v) {
  return a ? Math.min(8, 3 + tier(a) + count)
    : count ? Math.min(6, 3 + count) : v > 0 ? 4 : 0;
}
function trigger(v, r) { return v >= 120 || v + 5 * r >= 120; }
const table = [[0,4,5,6],[4,5,6,7],[5,6,7,8],[6,7,8,8],[6,8,8,8]];
table.forEach((row,c) => [0,1,5,9].forEach((a,i) => assert.equal(rate(a,c,0),row[i])));
for (const r of [0,4,5,6,7,8]) {
  assert(!trigger(119-5*r,r));
  assert(trigger(120-5*r,r));
}
assert.equal(rate(0,0,1),4);
assert.equal(rate(0,2,22),5);
assert.equal(rate(5,2,22),7);
assert.equal(rate(0,0,0),0);

// ①②⑥均成功，③按实际交公累计模拟，④⑤不参与。仅首个合格周用二级，之后用三级。
// 普通好感每周购买 +10、上缴 +10。物资按期投递，已申请的替换不再申请。
function run(name, initial, growth, stride, end=222) {
  const opportunities = [[29,1],[initial?41:36,2],[59,6]];
  const done = new Set(), hits = [], visits = [];
  let v=0, c=0, frozen=0, a=initial, favor=30, publicSum=0, armed=false, last=-100;
  for (let day=26;day<=end;day++) {
    if (day>frozen) v=Math.min(120,v+rate(a,c,v));
    if ((day-26)%7) continue;
    const due=opportunities.filter(([t,id])=>t<day && !done.has(id))
      .sort(([t,i],[u,j])=>Number(i===3)-Number(j===3)||t-u);
    if(day>=33) for(const [,id] of due.slice(0,2)) {
      done.add(id); favor=Math.min(100,favor+20);
    }
    const rank=Math.min(5,done.size), limit=rank ? rank+Math.max(0,tier(a)-1) : 0;
    favor=Math.min(100,favor+10);
    const target=limit>=3 ? 3 : limit>=2 && !armed ? 2 : 0;
    let extra=0;
    if (stride && target && day-last>=stride*7 && favor>=10*(target-1)) {
      extra=Number(target>rank);
      favor-=10*(target-1);
      if(target===2) armed=true;
      v=Math.min(120,v+4*(target-1+extra));
      c++; last=day;
      visits.push([day,target,rank]);
    }
    favor=Math.min(100,favor+10);
    if(growth!==2) {
      publicSum+=50;
      if(publicSum===500) opportunities.push([day,3]);
    }
    a=Math.min(12,a+Math.min(2,growth+extra));
    const r=rate(a,c,v);
    if(trigger(v,r)) {
      hits.push([day,v/4,(v+5*r)/4]);
      v=0; c=0; frozen=day+5;
    }
    assert(favor>=0 && favor<=100 && a<=12);
  }
  const gaps=hits.slice(1).map(([day],i)=>day-hits[i][0]);
  console.log(name, '首次服务',visits[0]?.[0]??'-','触发日',hits.map(h=>h[0]).join(',')||'-',
    '首轮 V/E',hits[0]?.slice(1).join('/')??'-','平均间隔',gaps.length?(gaps.reduce((x,y)=>x+y,0)/gaps.length).toFixed(1):'-');
  return hits;
}
assert.equal(run('白无服务',0,0,0).length,0);
run('白每周',0,0,1);
run('白隔周',0,0,2);
run('白每三周',0,0,3);
assert.equal(run('灰一档无服务',1,0,0)[0][0],54);
run('灰一档每周',1,0,1);
run('灰每周加一且隔周服务',3,1,2);
run('灰每周加二无服务',3,2,0);
run('灰每周加二每周服务',3,2,1);

// 针对重复日、回拨、跳日及冻结的独立契约断言。
function tick(s,day) {
  if(day<=s.last) return;
  s.last=day;
  if(day>=26 && day>s.frozen && !s.pending) s.v=Math.min(120,s.v+rate(s.a,s.c,s.v));
}
let s={last:0,frozen:0,pending:false,a:5,c:2,v:0};
tick(s,25);assert.equal(s.v,0);
tick(s,26);assert.equal(s.v,7);
s=JSON.parse(JSON.stringify(s));
tick(s,26);tick(s,23);tick(s,29);assert.deepEqual([s.last,s.v],[29,14]);
s.a=0;tick(s,29);assert.equal(s.v,14);
tick(s,30);assert.equal(s.v,19);
s.c=0;s.v=0;s.frozen=35;s.pending=true;
tick(s,35);s.pending=false;tick(s,35);tick(s,36);assert.equal(s.v,0);
s.a=5;s.pending=true;tick(s,37);assert.equal(s.v,0);
s.pending=false;tick(s,38);assert.equal(s.v,5);
console.log('边界、回拨、跳日及冻结模型断言通过');
