import { DatabaseSync } from 'node:sqlite'
import { createServer } from 'node:http'
import { randomBytes, createHash } from 'node:crypto'
import { pathToFileURL } from 'node:url'

export function service(file, clock=Date.now) {
  const db = new DatabaseSync(file)
  db.exec(`
    CREATE TABLE IF NOT EXISTS players(
      id INTEGER PRIMARY KEY, identity TEXT UNIQUE, code TEXT UNIQUE,
      score INTEGER, coins INTEGER DEFAULT 0, referred INTEGER DEFAULT 0);
    CREATE TABLE IF NOT EXISTS friends(
      a INTEGER, b INTEGER, PRIMARY KEY(a,b), CHECK(a<b));
    CREATE TABLE IF NOT EXISTS visits(id INTEGER PRIMARY KEY, day INTEGER);
    CREATE TABLE IF NOT EXISTS streaks(a INTEGER,b INTEGER,day INTEGER,
      length INTEGER, PRIMARY KEY(a,b));
  `)
  const query = sql => db.prepare(sql)
  const byId = id => query('SELECT * FROM players WHERE id=?').get(id)
  function update({token,score,invite=''}) {
    if (!/^[a-f0-9]{64}$/.test(token) || !Number.isInteger(score) || score<0 || score>2400 ||
        typeof invite!=='string' || !/^([A-F0-9]{8})?$/.test(invite)) throw Error()
    const key = createHash('sha256').update(token).digest('hex')
    db.exec('BEGIN IMMEDIATE')
    try {
      let me = query('SELECT * FROM players WHERE identity=?').get(key)
      if (!me) {
        let code
        do { code=randomBytes(4).toString('hex').toUpperCase() }
        while (query('SELECT id FROM players WHERE code=?').get(code))
        me=byId(query('INSERT INTO players(identity,code,score) VALUES(?,?,?)').run(key,code,score).lastInsertRowid)
      }
      const id=me.id
      query('UPDATE players SET score=max(score,?) WHERE id=?').run(score,id)
      let message=''
      if (invite) {
        const other=query('SELECT * FROM players WHERE code=?').get(invite)
        if (!other || other.id===id) message='Use a different friend code.'
        else {
          const added=query('INSERT OR IGNORE INTO friends VALUES(?,?)')
            .run(Math.min(id,other.id),Math.max(id,other.id)).changes
          message=added?'Friend added!':'Already friends.'
          // Only the first code redeemed by a player can trigger a bonus.
          if (added && !me.referred) {
            query('UPDATE players SET referred=1 WHERE id=?').run(id)
            query('UPDATE players SET coins=coins+25 WHERE id IN (?,?) AND coins<250').run(id,other.id)
          }
        }
      }
      const day=Math.floor(clock()/86400000)
      query('INSERT OR REPLACE INTO visits VALUES(?,?)').run(id,day)
      query(`INSERT INTO streaks(a,b,day,length)
        SELECT a,b,$day,1 FROM friends JOIN visits
          ON visits.id=CASE WHEN a=$me THEN b ELSE a END
        WHERE (a=$me OR b=$me) AND visits.day=$day
        ON CONFLICT(a,b) DO UPDATE SET day=$day,
          length=CASE WHEN streaks.day=$day-1 THEN length+1 ELSE 1 END
        WHERE streaks.day<$day`).run({me:id,day})
      const board = filter => query(`WITH ranked AS (
        SELECT id,score,rank() OVER (ORDER BY score DESC) AS place FROM players ${filter}
      ) SELECT 'Tidy ' || id AS name, score, place, id=$me AS mine,
        coalesce((SELECT length FROM streaks WHERE a=min($me,id)
          AND b=max($me,id) AND day>=$yesterday),0) AS streak FROM ranked
        ORDER BY score DESC,id LIMIT 5`).all({me:id,yesterday:day-1})
      const scope='WHERE id=$me OR id IN (SELECT a FROM friends WHERE b=$me UNION SELECT b FROM friends WHERE a=$me)'
      me=byId(id)
      const place = filter => query(`SELECT 1+count(*) AS n FROM (SELECT score FROM players ${filter}) WHERE score>$score`)
        .get(filter?{score:me.score,me:id}:{score:me.score}).n
      const result={code:me.code,name:'Tidy '+id,coins:me.coins,message,
        world:board(''),friends:board(scope),worldRank:place(''),friendRank:place(scope)}
      db.exec('COMMIT')
      return result
    } catch(e) { db.exec('ROLLBACK'); throw e }
  }
  const server=createServer(async (req,res)=>{
    res.setHeader('Content-Type','application/json')
    res.setHeader('Cache-Control','no-store')
    if(req.method!=='POST'||req.url!=='/board') return res.writeHead(404).end()
    try {
      let body=''
      for await (const chunk of req) {
        body+=chunk
        if(body.length>2048) throw Error()
      }
      res.end(JSON.stringify(update(JSON.parse(body))))
    } catch { res.writeHead(400).end('{}') }
  })
  server.on('close',()=>db.close())
  return server
}

if(process.argv[1] && import.meta.url===pathToFileURL(process.argv[1]).href)
  service(process.env.TIDY_DB || 'Logs/tidy-social.sqlite').listen(8787,'127.0.0.1')
