'use strict';
// Exercise the actual selection helpers against the distributable catalog.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const folder = path.join(__dirname,'..','Configurator');
const catalog = JSON.parse(fs.readFileSync(path.join(folder,'catalog.json'),'utf8'));
const script = fs.readFileSync(path.join(folder,'web','app.js'),'utf8');
const draft = {items:{}};
function section(start, end) {
  const a=script.indexOf('function '+start+'('), b=script.indexOf('function '+end+'(');
  assert(a>=0 && b>a);
  return script.slice(a,b);
}
const {matchesStatus,setItem}=Function('catalog','draft',
  section('selected','effective')+section('setItem','render')+';return {matchesStatus,setItem}')(catalog,draft);
const items=catalog.items.filter(x=>matchesStatus(x,'updated'));
assert.equal(items.filter(x=>x.module==='cards').length,30);
assert.equal(items.filter(x=>x.module==='heroes').length,7);
assert.equal(items.length,37);
assert(items.every(x=>matchesStatus(x,'pig')));
const tickets=items.filter(x=>x.label==='黄金门票');
assert.equal(tickets.length,2);
assert.notEqual(tickets[0].size,tickets[1].size);
assert.notEqual(tickets[0].parts[0].pig,tickets[1].parts[0].pig);
for(const item of items){
  setItem(item,false);
  assert(matchesStatus(item,'original'));
  assert(matchesStatus(item,'updated'));
  assert.equal(items.filter(x=>matchesStatus(x,'pig')).length,36);
  setItem(item,true);
}
const locked=catalog.items.filter(x=>matchesStatus(x,'locked'));
assert.equal(locked.length,17);
for(const item of locked)setItem(item,false);
assert.deepEqual(draft.items,{});
console.log('PASS · 30 cards, 7 skins, 2 independent tickets, 17 locked concepts');
