import { service } from './social.mjs'
import assert from 'node:assert/strict'
import { once } from 'node:events'
let day=100
const server=service(':memory:',()=>day*86400000).listen(0,'127.0.0.1')
await once(server,'listening')
async function send(id,score,invite=''){
  const res=await fetch('http://127.0.0.1:'+server.address().port+'/board',{
    method:'POST',body:JSON.stringify({token:id.toString(16).padStart(64,'0'),score,invite})})
  assert.equal(res.status,score>2400?400:200)
  return res.json()
}
try {
  const a=await send(1,100)
  assert.equal((await send(1,100,a.code)).coins,0)
  const b=await send(2,200,a.code)
  assert.equal(b.coins,25)
  assert.equal((await send(2,1,a.code)).coins,25)
  assert.equal((await send(1,100,b.code)).coins,25)
  await send(3,200)
  const r=await send(1,0)
  assert.deepEqual(r.world.map(x=>x.place),[1,1,3])
  assert.deepEqual(r.friends.map(x=>x.score),[200,100])
  assert.equal(r.friendRank,2)
  assert.equal(r.worldRank,3)
  assert.equal(r.friends[0].streak,1)
  day++
  assert.equal((await send(1,0)).friends[0].streak,1)
  await send(2,0)
  assert.equal((await send(1,0)).friends[0].streak,2)
  day+=2
  assert.equal((await send(1,0)).friends[0].streak,0)
  await send(2,0)
  assert.equal((await send(1,0)).friends[0].streak,1)
  console.log('PASS shared streak, repeat visit, missed day and restart')
  for(let i=4;i<16;i++) await send(i,300,a.code)
  const final=await send(1,1)
  assert.equal(final.coins,250)
  assert.equal(final.world.length,5)
  assert.equal(final.worldRank,15)
  await send(1,2401)
  console.log('PASS HTTP rankings, ties, friend scope, personal rank, invite deduplication, cap and score bounds')
} finally { server.close() }
