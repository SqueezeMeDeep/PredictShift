// The standalone walkthrough opens a sample four-way round. OBS never uses these points.
const walkthrough=!hostMode&&document.documentElement.hasAttribute('data-walkthrough')
const reserved=[...phrases(),'confirm yes','confirm no']
let repeatPreset,revision=0,wasOffline=false
function practice(a,d={}){
 let now=Date.now(),p=state.current
 if(a==='phrase'){
  if(!state.voice)return
  state.heard=d.text
  if(p){
   let i=p.outcomes.findIndex((_,j)=>winCmd(p,j)===d.text||numberCmd(j)===d.text)
   if(i>=0){
    const result=pickKey(p,i)
    if(state.pending&&state.pending!==result)return
    if(!state.pending)practice(result)
    return practice('confirm')
   }
  }
  if(d.text===cmd(4))return state.pending==='refund'?practice('confirm'):undefined
  const action=['lock',null,null,'refund',null,'back','stop'][lang().commands.indexOf(d.text)]
  if(action)return practice(action)
  const preset=state.presets.find(x=>x.alias===d.text)
  if(preset&&!p)return practice('start',{id:preset.id})
  return
 }
 if(a==='start'&&!p){
  let v=state.presets.find(x=>x.id===d.id);if(!v)return
  const labels=optionsFor(v)
  const outcomes=labels.map((title,i)=>({title,channel_points:[848300,399200,257600,142500,94000,80300,62500,53600,39000,14500][i],users:i===0?251:i===1?131:Math.floor(80/i)}))
  repeatPreset=v.id;state.next=0;state.current={id:String(now),q:v.q,outcomes,binary:binary(labels),users:outcomes.reduce((n,x)=>n+x.users,0),end:now+v.sec*1000}
 }
 if(a==='settings'){
  const old=lang(),chosen=speech[d.lang]
  if(old!==chosen)for(const preset of state.presets){
   const j=Number(preset.id)-1
   if(preset.q===old.questions[j]&&preset.alias===old.aliases[j]&&!preset.answers&&!state.presets.some(x=>x.alias===chosen.aliases[j])){
    preset.q=chosen.questions[j];preset.alias=chosen.aliases[j]
   }
  }
  Object.assign(state,d);state.pending=null;state.heard=''
 }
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
 if((a==='refund'||p.outcomes.some((x,i)=>pickKey(p,i)===a))&&!state.pending){
  if(a!=='refund')p.locked=true
  state.pending=a;state.until=now+15000
 }
 if(a==='confirm'&&state.pending&&now<state.until){
  const refund=state.pending==='refund',winner=refund?null:p.outcomes[pickIndex(state.pending)].title,result=translatedResult({winner})
  state.history.unshift({q:p.q,points:p.outcomes.reduce((n,x)=>n+x.channel_points,0),winner,result,demo:true})
  state.history=state.history.slice(0,20)
  state.pending=null;state.current=null
  if(state.repeat&&!refund)state.next=Date.now()+10000
  else state.repeat=false
  message(result+' · '+t('Demo'),1800)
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
 const prior=state;state=res.data;if(state.current)state.current.canRepeat=state.canRepeat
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
  if(!['browser','checkUpdates','downloadUpdate'].includes(a)&&panel.open)closePanel()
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
 if(walkthrough){
  state.presets.unshift({id:'example',q:'Where do we finish?',sec:120,art:2,alias:'placement',answers:['1st place','2nd to 5th','6th to 10th','11th or lower']})
  practice('start',{id:'example'})
 }
 document.addEventListener('keydown',previewKey)
 document.addEventListener('mousedown',previewKey)
 draw()
}
setInterval(()=>{
 if(!hostMode){
  const now=Date.now()
  if(state.current&&now>=state.current.end)state.current.locked=true
  if(state.pending&&now>=state.until){state.pending=null;message(t('Confirmation expired. No points moved.'))}
  if(state.next&&now>=state.next)practice('start',{id:repeatPreset})
  draw()
 }else tick()
},250)
