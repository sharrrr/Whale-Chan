// One gate per application. Accept only complete, visible messages from the active Codex thread.
// No text, thread content or model output is held here. Only usage counters can be exported.
class RemarkGate {
  constructor(options={}, counters={}) {
    this.limits={intervalSeconds:120,hour:30,day:300,tokens:200000,pausePercent:10,...options};
    this.count={date:'',last:null,recent:[],calls:0,tokens:0,...counters};
    this.seen=new Set();
    this.busy=false;
  }
  rollover(now=Date.now()) {
    const c=this.count,d=new Date(now);
    const date=[d.getFullYear(),d.getMonth()+1,d.getDate()].join('-');
    if(c.date!==date){c.date=date;c.calls=0;c.tokens=0}
    c.recent=c.recent.filter(t=>now-t<3600000);
  }
  consider(e,now=Date.now()) {
    if(!e.enabled||!e.focused||!e.current||e.internal||!e.visibleText||!e.id) return 'ignore';
    if(e.role!=='user'&&!(e.role==='assistant'&&['commentary','final_answer'].includes(e.phase)))return 'ignore';
    if(this.seen.has(e.id))return 'duplicate';
    this.seen.add(e.id);
    if(this.seen.size>1024)this.seen.delete(this.seen.values().next().value);
    if(this.busy)return 'busy';
    this.rollover(now);
    const l=this.limits,c=this.count;
    if(c.last!==null&&now-c.last<1000*l.intervalSeconds)return 'cooldown';
    if(c.recent.length>=l.hour)return 'hour';
    if(c.calls>=l.day)return 'day';
    if(!Number.isFinite(e.estimate)||e.estimate<=0||c.tokens+e.estimate>l.tokens)return 'tokens';
    if(Number.isFinite(e.remainingPercent)&&e.remainingPercent<=l.pausePercent)return 'low';
    this.busy=true;
    c.last=now;c.recent.push(now);c.calls++;c.tokens+=Math.ceil(e.estimate);
    return 'request';
  }
  finish(){this.busy=false}
}
if(typeof module!=='undefined')module.exports=RemarkGate;
