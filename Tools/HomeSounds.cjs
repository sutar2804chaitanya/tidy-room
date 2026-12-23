// Original home Foley. The same PCM writer and sample rate as ComposeTidyRoom.
const fs=require('node:fs'), path=require('node:path');
const sr=32000, tau=2*Math.PI;
function render(id,duration,signal){
  const n=Math.round(sr*duration), b=Buffer.alloc(44+2*n);
  b.write("RIFF"); b.writeUInt32LE(b.length-8,4); b.write("WAVEfmt ",8);
  b.writeUInt32LE(16,16); b.writeUInt16LE(1,20); b.writeUInt16LE(1,22);
  b.writeUInt32LE(sr,24); b.writeUInt32LE(sr*2,28); b.writeUInt16LE(2,32);
  b.writeUInt16LE(16,34); b.write("data",36); b.writeUInt32LE(n*2,40);
  for(let i=0;i<n;i++) b.writeInt16LE(Math.round(32000*signal(i/sr)),44+i*2);
  fs.writeFileSync(path.join(__dirname,'../Assets/_Project/Resources/Tidy',id+'.wav'),b);
}
const calls=[[0,1740,720,.22],[.29,2150,-385,.13],[.49,1940,520,.18]];
render('Birdsong',.72,t=>{
  for(const [start,pitch,bend,duration] of calls){
    const u=t-start, x=u/duration;
    if(x>=0&&x<1) return .19*Math.sin(Math.PI*x)**2*Math.sin(tau*u*(pitch+bend*x/2)+.6*Math.sin(108*u));
  }
  return 0;
});
let seed=171, noise=0;
render('Purr',1.65,t=>{
  seed=(Math.imul(1664525,seed)+1013904223)>>>0;
  noise=.925*noise+.075*(seed/2147483648-1);
  const pulse=tau*25*t+.36*Math.sin(8*t);
  return Math.sin(Math.PI*t/1.65)**.6*(.4+.6*Math.cos(pulse)**4)*
    (.15*Math.sin(5*pulse)+.11*Math.sin(7*pulse)+.055*Math.sin(9*pulse)+.42*noise);
});
