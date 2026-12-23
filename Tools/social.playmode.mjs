import { service } from './social.mjs'
import { once } from 'node:events'
import { spawn } from 'node:child_process'
import { resolve } from 'node:path'
const server=service(':memory:').listen(8787,'127.0.0.1')
await once(server,'listening')
try {
  const seed=async (digit,score)=>(await fetch('http://127.0.0.1:8787/board',{
    method:'POST',body:JSON.stringify({token:digit.repeat(64),score})})).json()
  const friend=await seed('a',1250)
  await seed('b',1650)
  const child=spawn('C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe',
    ['-batchmode','-projectPath',process.cwd(),'-logFile',resolve('Logs/Social.log'),
     '-executeMethod','TidyRoom.Editor.RoomFlowCheck.CheckSocial'],
    {windowsHide:true,env:{...process.env,TIDY_LOCAL_BOARD:'1',TIDY_TEST_CODE:friend.code}})
  process.exitCode=(await once(child,'exit'))[0]??1
} finally { server.close() }
