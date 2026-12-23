// "Open Window", an original 24-bar loop and UI sounds for Tidy Room.
// Run manually with node Tools/ComposeTidyRoom.cjs. No external samples.
const fs = require('node:fs'), path = require('node:path');
const out = path.join(__dirname, '..', 'Assets', '_Project');
const sr = 32000, tau = Math.PI*2, beat = .8;
const hz = m => 440*2**((m-69)/12);
function wav(file, channels, peak) {
    const n = channels[0].length, bytes=n*channels.length*2;
    const b=Buffer.alloc(44+bytes);
    b.write('RIFF'); b.writeUInt32LE(bytes+36,4); b.write('WAVEfmt ',8);
    b.writeUInt32LE(16,16); b.writeUInt16LE(1,20); b.writeUInt16LE(channels.length,22);
    b.writeUInt32LE(sr,24); b.writeUInt32LE(sr*channels.length*2,28);
    b.writeUInt16LE(2*channels.length,32); b.writeUInt16LE(16,34);
    b.write('data',36); b.writeUInt32LE(bytes,40);
    let max=0, sum=0, ptr=44;
    for(const ch of channels)for(const v of ch)max=Math.max(max,Math.abs(v));
    for(let i=0;i<n;i++)for(const ch of channels) {
        const y=Math.tanh(ch[i]/max*1.15)*peak/Math.tanh(1.15);
        b.writeInt16LE(Math.round(y*32767),ptr); ptr+=2; sum+=y*y;
    }
    fs.writeFileSync(path.join(out,file+'.wav'),b);
    console.log(file,'seconds',n/sr,'rms dB', (10*Math.log10(sum/n/channels.length)).toFixed(1),
        'seam',channels.map((_,j)=>Math.abs(b.readInt16LE(44+2*j)-b.readInt16LE(ptr-2*channels.length+2*j))));
}

const bars=[
    [38,50,57,61,66], [37,49,57,64,69], [35,47,54,57,62], [33,45,52,59,64],
    [31,43,50,59,66], [30,42,50,57,62], [28,40,47,55,62], [33,45,52,57,61],
    [35,47,54,62,66], [33,45,52,57,64], [31,43,50,57,59], [38,50,57,61,66],
    [40,52,59,62,67], [30,42,50,57,62], [31,43,50,59,62], [33,45,52,57,62],
    [38,50,57,61,66], [37,49,57,64,69], [35,47,54,57,62], [30,42,49,57,64],
    [31,43,50,57,59], [28,40,47,55,62], [33,45,52,57,62], [33,45,52,57,61]
];
const melody=[
    [[.55,69],[1.55,74],[2.05,76],[3,78]], [[.12,76],[1.55,73],[3.48,69]],
    [[0,71],[1.55,74],[2.52,76],[3,74]], [[.3,71],[1,69]],
    [[.55,67],[1.55,71],[2,74],[3.5,76]], [[.04,74],[1.52,69]],
    [[0,67],[1,66],[1.52,64],[2.95,71]], [[.05,69],[2.6,73]],
    [[0,74],[1.5,78],[2.52,81]], [[0,76],[1.55,73],[2.04,69]],
    [[.53,71],[1.56,74],[2.08,76],[3,71]], [[0,69],[1.52,66]],
    [[.54,67],[1,71],[1.54,74],[3,79]], [[0,78],[1.52,74],[3,69]],
    [[0,71],[1.57,74],[2.5,78],[3,76]], [[0,74],[1,73],[1.55,69]],
    [[.55,69],[1.55,74],[2.05,76],[3,78]], [[.12,76],[1.55,73],[3,69]],
    [[.06,71],[1.56,74],[2.04,78],[3.51,81]], [[0,76],[1.56,73]],
    [[.54,71],[1.01,74],[1.53,76],[3,71]], [[0,67],[1.55,64],[2.56,71]],
    [[.08,69],[1.56,74],[2.06,76],[3.03,74]], [[.02,73],[1.51,69]]
];
const count=Math.round(sr*bars.length*4*beat);
const L=new Float32Array(count),R=new Float32Array(count);
function note(time,m,amp,pan,life,type) {
    const freq=hz(m), start=Math.round(time*beat*sr), n=Math.round(life*sr);
    const left=Math.sqrt(.5-pan*.48),right=Math.sqrt(.5+pan*.48);
    for(let i=0;i<n;i++){
        const t=i/sr,p=t*freq*tau,decay=Math.exp(-4.15*t/life);
        const env=amp*(1-Math.exp(-t*(type===0?30:108)))*decay*Math.min(1,(life-t)*8);
        let voice=Math.sin(p)+.32*decay*Math.sin(p*2.001)+.135*decay*decay*Math.sin(p*3.006);
        if(type===1)voice+=.24*Math.sin(p*1.0024)+.07*Math.exp(-7*t)*Math.sin(p*4.015);
        if(type===2)voice=.76*Math.sin(p)+.16*decay*Math.sin(p*3.993)+.08*decay*Math.sin(p*5.44);
        if(type===0)voice+=.44*Math.sin(2*p)+.15*Math.sin(3*p);
        const j=(start+i)%count;
        L[j]+=voice*env*left;
        R[j]+=voice*env*right;
    }
}
for(let b=0;b<bars.length;b++){
    const [root,low,fifth,third,top]=bars[b], beat0=b*4;
    note(beat0,root,.44,0,4.7,0);
    note(beat0+.025,low,.36,-.26,3.25,1);
    note(beat0+.535,fifth,.28,-.29,2.8,1);
    note(beat0+1.04,third,.28,.22,3.06,1);
    note(beat0+1.574,top,.21,.4,2.65,1);
    if(b%4!==3)note(beat0+2.54,third,.19,-.23,2.67,1);
    if(b%2===0)note(beat0+3.05,fifth,.17,-.47,3.3,1);
    for(const [at,key] of melody[b])
        note(beat0+at,key,.35+.045*Math.cos(at*2),.17,2.67,b>=8&&b<16?2:1);
    if(b%4===3)note(beat0+2.56,top+12,.105,.51,3,2);
}
// Circular room reflections retain the previous phrase across the loop point.
const dryL=L.slice(),dryR=R.slice();
for(let k=1;k<=18;k++){
    const delay=Math.round((.038*k+.0025*k*k)*sr), gain=.12*Math.exp(-k*.107);
    for(let i=0;i<count;i++){
        const j=(i+delay)%count;
        L[j]+=dryR[i]*gain*(k%2?1:.47);
        R[(j+397)%count]+=dryL[i]*gain*(k%2?.47:1);
    }
}
wav('Audio/bgm_cozy',[L,R],.74);

function sfx(file,length,tones,peak) {
    const ch=new Float32Array(Math.round(length*sr));
    for(const [offset,from,to,life,amp] of tones){
        const start=Math.round(offset*sr);
        let p=0;
        for(let i=0;i<life*sr&&start+i<ch.length;i++){
            const t=i/sr, f=to+(from-to)*Math.exp(-t*9/life);
            p+=tau*f/sr;
            const env=amp*(1-Math.exp(-t*880))*Math.exp(-5*t/life)*Math.min(1,(life-t)*180);
            ch[start+i]+=env*(Math.sin(p)+.21*Math.sin(p*2.002)+.09*Math.sin(3.006*p));
        }
    }
    wav(file,[ch],peak);
}
sfx('Audio/sfx_pick',.18,[[0,310,650,.16,1],[.026,520,882,.12,.32]],.27);
sfx('Audio/sfx_place',.5,[[0,485,222,.14,.8],[.028,656,659,.32,.68],[.09,984,988,.41,.45]],.38);
sfx('Audio/sfx_reject',.28,[[0,350,294,.24,1],[.087,285,220,.19,.59]],.24);
sfx('Audio/sfx_win',1.8,[62,66,69,74,78,81].map((k,i)=>[.11*i,hz(k),hz(k),1.2,.85-i*.064]),.41);
sfx('Resources/Tidy/Tap',.145,[[0,555,300,.11,1],[.012,640,742,.13,.45]],.25);
sfx('Resources/Tidy/PipChirp',.48,[[0,462,844,.23,.6],[.105,848,635,.35,.84],[.14,1697,1252,.25,.18]],.26);
sfx('Resources/Tidy/Bubbles',.43,[[0,356,718,.135,1],[.091,506,954,.16,.72],[.19,642,1235,.2,.5]],.25);
sfx('Resources/Tidy/Coin',.3,[[0,902,988,.18,.64],[.077,1216,1320,.22,.5],[.077,2432,2640,.12,.07]],.24);
sfx('Resources/Tidy/Star',.26,[[0,1172,1174.66,.25,.35],[.01,1754,1760,.19,.19]],.14);
sfx('Resources/Tidy/Timeout',.9,[69,66,62].map((k,i)=>[i*.158,hz(k),hz(k),.57,.58-.06*i]),.26);
