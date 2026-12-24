const reserved=['lock prediction','resolve yes','resolve no','confirm yes','confirm no','refund prediction','confirm refund','go back','stop repeat']
let repeatPreset,revision=0,wasOffline=false
function practice(a,d={}){
 let now=Date.now(),p=state.current
 if(a==='phrase'){
  if(!state.voice)return
  state.heard=d.text
  if(d.text==='resolve yes'||d.text==='resolve no'){
   const result=d.text==='resolve yes'?'yes':'no'
   if(!p||(state.pending&&state.pending!==result))return
   if(!state.pending)practice(result)
   return practice('confirm')
  }
  if(d.text==='confirm refund')return state.pending==='refund'?practice('confirm'):undefined
  const command={'lock prediction':'lock','refund prediction':'refund','go back':'back','stop repeat':'stop'}[d.text]
  if(command)return practice(command)
  const preset=state.presets.find(x=>x.alias===d.text)
  if(preset&&!p)return practice('start',{id:preset.id})
  return
 }
 if(a==='start'&&!p){
  let v=state.presets.find(x=>x.id===d.id);if(!v)return
  repeatPreset=v.id;state.next=0;state.current={id:String(now),q:v.q,y:848300,n:399200,users:382,yes:'Yes',no:'No',end:now+v.sec*1000}
 }
 if(a==='settings')Object.assign(state,d)
 if(a==='remove')state.presets=state.presets.filter(x=>x.id!==d.id)
 if(a==='save'){
  let v=d.preset
  if(!v.id)state.presets.push({...v,id:String(now)})
  else state.presets=state.presets.map(x=>x.id===v.id?v:x)
 }
 if(a==='stop'){state.repeat=false;state.next=0}
 if(!p)return
 if(a==='repeat')state.repeat=!state.repeat
 if(a==='lock')p.locked=true
 if(a==='back')state.pending=null
 if(['yes','no','refund'].includes(a)&&!state.pending){
  if(a!=='refund')p.locked=true
  state.pending=a;state.until=now+15000
 }
 if(a==='confirm'&&state.pending&&now<state.until){
  const refund=state.pending==='refund',result=refund?'Refunded':p[state.pending]+' won'
  state.history.unshift({q:p.q,points:p.y+p.n,result,demo:true})
  state.history=state.history.slice(0,20)
  state.pending=null;state.current=null
  if(state.repeat&&!refund)state.next=Date.now()+10000
  else state.repeat=false
  message(result+' · Demo',1800)
 }
}
const secret=location.hash.slice(1)
let previousMessage=0,polling=false,instance=null
const retired=new Set()
async function rpc(a,d={}){
 let r=await fetch('/api',{method:'POST',headers:{'Content-Type':'application/json','X-PredictShift':secret},cache:'no-store',body:JSON.stringify({a,editing:panel.open&&(modal==='settings'||modal==='edit'),context:state.context,round:state.current?.id||'',confirm:state.ticket||'',...d}),signal:AbortSignal.timeout(15000)})
 if(!r.ok)throw Error(r.status===403?'Restart OBS to refresh the session.':'Waiting for PredictShift. Restart OBS if this continues.')
 return r.json()
}
function accept(res){
 if(retired.has(res.instance))return
 if(instance!==res.instance){
  if(instance!==null){retired.add(instance);closePanel();sig='';message('Reconnected to PredictShift')}
  instance=res.instance;revision=0;previousMessage=0
 }
 if(res.seq<revision)return
 revision=res.seq
 const prior=state;state=res.data
 if(wasOffline){wasOffline=false;message('Connected')}
 if(res.error)fail(res.error)
 else if(state.msgId&&previousMessage!==state.msgId){previousMessage=state.msgId;message(state.msg,4500)}
 if((state.pending&&!prior.pending)||state.current?.id!==prior.current?.id||state.demo!==prior.demo)closePanel()
 if(state.code&&panel.open)closePanel()
 draw()
}
async function send(a,d={}){
 if(busy)return
 busy=true
 try{
  if(hostMode){let res=await rpc(a,d);accept(res);if(res.error)return}
  else practice(a,d)
  if(a!=='browser'&&panel.open)closePanel()
  draw()
 }catch(e){fail(e.message)}
 finally{busy=false}
}
async function poll(){
 if(polling||busy)return
 polling=true
 try{accept(await rpc('state'))}
 catch(e){wasOffline=true;state.blocked=true;state.listening=false;draw();message(e.message.includes('Restart OBS')?e.message:'Waiting for PredictShift. Restart OBS if this continues.',0)}
 finally{polling=false}
}
if(hostMode){
 state.blocked=true;state.demo=false;state.voice=false;draw();poll()
 setInterval(poll,400)
}else{
 function previewKey(e){
  if(panel.open||e.repeat||recording)return
  const name=keyName(e)
  if(!name)return
  if(state.voice&&(state.ptt===name||state.ptt===withModifiers(e,name))){e.preventDefault();voiceHelp();return}
  if(!state.hotkeys)return
  const cmd=['start','lock','yes','no','refund','confirm'][state.keys.indexOf(name)]
  if(cmd){e.preventDefault();send(cmd,{id:state.presets[0]?.id})}
 }
 document.addEventListener('keydown',previewKey)
 document.addEventListener('mousedown',previewKey)
 draw()
}
setInterval(()=>{
 if(!hostMode){
  const now=Date.now()
  if(state.current&&now>=state.current.end)state.current.locked=true
  if(state.pending&&now>=state.until){state.pending=null;message('Confirmation expired. No points moved.')}
  if(state.next&&now>=state.next)practice('start',{id:repeatPreset})
  draw()
 }else tick()
},250)
