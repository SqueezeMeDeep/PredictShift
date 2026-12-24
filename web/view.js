const $=s=>document.querySelector(s), main=$('#view'), panel=$('#panel')
const h=t=>String(t??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]))
const icon=(key,size=18)=>`<svg width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${icons[key]}</svg>`
const palette=[['Trophy','#bea1ff'],['Crosshair','#ffa986'],['Medal','#79c6fd'],['Shield','#70dcb1'],['Swords','#ff91bd'],['Gamepad2','#ffd281']]
const defaults=[
 ['Will we win this game?',120,'win game'],
 ['Will we get 10+ kills?',90,'ten kills'],
 ['Will we finish top 5?',120,'top five'],
 ['Will we survive off spawn?',60,'survive spawn']
].map(([q,sec,alias],i)=>({id:String(i+1),q,sec,alias,art:i}))
let state={lang:"en-US",presets:defaults,history:[],demo:true,ptt:'F8',voice:true,hotkeys:false,repeat:false},busy=false,sig='',modal='',timer,prevId
const dur=s=>s%60===0?s/60+' min':s>60?Math.floor(s/60)+' min '+s%60+' s':s+' s'
const fmt=n=>Number(n||0).toLocaleString(state.lang)
const timeText=s=>String(Math.floor(s/60)).padStart(2,'0')+':'+String(s%60).padStart(2,'0')
const sw=(action,label,on,im)=>`<button class="switch" data-a="${action}" role="switch" aria-checked="${!!on}"><span class="name">${icon(im,16)}${label}</span><span class="track"></span></button>`
const play='<svg width="15" height="15" viewBox="0 0 15 15" aria-hidden="true"><path fill="currentColor" d="M3 2.65c0-1 1.1-1.61 1.97-1.09l8.05 4.85a1.27 1.27 0 0 1 0 2.18l-8.05 4.85A1.3 1.3 0 0 1 3 12.35Z"/></svg>'
function needsLogin(){return hostMode&&state.demo&&state.configured&&(!state.practice||!!state.code)}
function home(){
 return `<div class="toolbar"><h1>${t('Presets')}</h1><button class="new" data-a="new">${icon("Plus",16)}${t('New preset')}</button></div><div class="list">`+state.presets.map((p,i)=>{
 const [ic,c]=palette[p.art]||palette[0],count=optionsFor(p).length
 return `<div class="item"><button class="pick" data-a="edit" data-i="${i}" aria-label="${t('Edit preset')} · ${h(p.q)}" title="${t('Edit preset')}"><span class="symbol" style="--hue:${c}">${icon(ic,20)}</span><span class="txt">${h(p.q)}<span class="sub">${dur(p.sec)}${count>2?'<i class="clockdot"></i>'+t('{0} answers',count):''}<i class="clockdot"></i>${icon('Mic',12)}${h(p.alias)}</span></span></button><button class="play" ${needsLogin()?'disabled':''} data-a="start" data-i="${i}" aria-label="${t('Start prediction')} · ${h(p.q)}" title="${t(needsLogin()?'Sign in with Twitch':'Start prediction')}">${play}</button></div>`
 }).join('')+'</div>'+(state.presets.length?'':'<p class="empty">'+t('Add a preset to start your first prediction.')+'</p>')
}
function live(p){
 const list=p.outcomes,total=list.reduce((sum,x)=>sum+x.channel_points,0),pending=state.pending,lock=p.locked
 const status=lock?`<div class="badge locked">${icon('LockKeyhole',15)}${t(state.demo?'Demo closed':'Voting closed')}</div>`:`<div class="badge ${state.demo?'sample':''}">${t(state.demo?'Sample votes only':'Open on Twitch')}</div>`
 const time=lock?`<button class="quiet" data-a="refund">${t('Refund')}</button>`:`<div class="time">${icon('Timer',16)}<span id="clock"></span></div>`
 const stats=`<div class="stats"><span class="name">${icon('Coins',15)}${fmt(total)} ${t('points')}</span><span class="name">${icon('Users',15)}${fmt(p.users)} ${t('viewers')}</span></div>`
 const a=list[0].channel_points,b=list[1].channel_points,share=total?Math.round(100*a/total):0
 const graph=p.binary?`<div class="score"><div class="share"><div class="side blue">${h(list[0].title)}<span class="big">${total?share+'%':'–'}</span></div><div class="side pink"><span class="big">${total?100-share+'%':'–'}</span>${h(list[1].title)}</div></div>
 <div class="bar ${total?'split':''}" aria-hidden="true">${a?'<i style="flex:'+a+'"></i>':''}${b?'<b style="flex:'+b+'"></b>':''}</div>${stats}</div>`:
 `<div class="standings">${lock&&!pending?'<p class="hint">'+t('Select the winner')+'</p>':''}${list.map((x,i)=>{
  const pct=total?100*x.channel_points/total:0,click=lock&&!pending,tag=click?'button':'div'
  return `<${tag} class="outcome" ${click?'data-a="'+pickKey(p,i)+'" aria-label="'+t('Select the winner')+' · '+(i+1)+' · '+h(x.title)+'"':''}>
  <span class="num">${i+1}</span><span class="answerName">${h(x.title)}<span class="meter"><i style="width:${pct}%"></i></span></span>
  <span class="amount">${total?Math.round(pct)+'%':'–'}<small>${fmt(x.channel_points)}</small></span>${click?icon('Trophy',15):''}</${tag}>`
 }).join('')}${stats}</div>`
 const ix=pending&&pickIndex(pending)
 const confirm=pending?`<div class="pending" role="alert"><strong>${pending==='refund'?t('Refund everyone?'):t('Pay out “{0}”?',h(list[ix].title))}</strong><p class="hint">${state.voice&&!state.voiceError&&!missingPack()?t('Say “{0}”',pending==='refund'?cmd(4):winCmd(p,ix)):t('Click Confirm')} <span id="expire"></span></p><div class="buttons"><button data-a="back">${t('Go back')}</button><button class="primary" data-a="confirm">${t('Confirm')}</button></div></div>`:''
 const buttons=lock?(p.binary?`<div class="buttons"><button data-a="yes" class="positive">${t('{0} wins',h(list[0].title))}</button><button data-a="no" class="negative">${t('{0} wins',h(list[1].title))}</button></div>`:''):`<div class="buttons"><button class="primary fav" data-a="lock">${icon('LockKeyhole',16)}${t('Lock voting')}</button><button data-a="refund">${icon('RotateCcw',15)}${t('Refund')}</button></div>`
 return `<div class="live"><div class="row">${status}${pending?'':time}</div><h2>${h(p.q)}</h2>${confirm}${graph}${pending?'':buttons+(p.canRepeat===false?'':sw('repeat',t('Auto-repeat'),state.repeat,'Repeat2'))}</div>`
}
const updateMessages={
 checking:'Checking GitHub…', current:'You’re up to date.', failed:'Could not check GitHub. Try again later.',
 new:'Close OBS before running the installer.', openFailed:'Could not open the browser. Try again.',
 saveFailed:'Could not save the update settings.'
}
function drawUpdates(){
 const bar=$('#updateBar'),tag=state.update
 bar.hidden=!hostMode||!tag||!state.showUpdate||wasOffline||state.listening||state.current||state.next||state.code
 const label=t('Download {0}',tag)
 if(!bar.hidden){
  const download=$('#updateBar [data-a=downloadUpdate]'),dismiss=$('[data-a=hideUpdate]')
  if(download.dataset.tag!==tag||bar.lang!==state.lang){
   bar.lang=state.lang
   download.dataset.tag=dismiss.dataset.tag=tag
   download.innerHTML=icon('ExternalLink',14)+'<span>'+h(t('Update available'))+' · '+h(label)+'</span>'
   download.title=t('Close OBS before running the installer.')
   dismiss.title=t('Dismiss this version')
   dismiss.setAttribute('aria-label',dismiss.title)
   dismiss.innerHTML=icon('X',15)
  }
 }
 const status=$('#updateStatus')
 if(!status||!panel.open)return
 const check=$('[data-a=checkUpdates]'),get=$('#getInstaller')
 check.disabled=!!state.checking||wasOffline
 const text=state.checking?t('Checking GitHub…'):state.checkStatus?t(updateMessages[state.checkStatus]):tag&&state.notifyUpdates?t('Close OBS before running the installer.'):''
 if(status.textContent!==text)status.textContent=text
 get.hidden=!tag||wasOffline||state.checking||(!state.notifyUpdates&&!['new','openFailed','saveFailed'].includes(state.checkStatus))
 if(!get.hidden&&(get.dataset.tag!==tag||get.textContent!==label)){
  get.dataset.tag=tag;get.textContent=label
 }
}
function draw(){
 drawUpdates()
 document.documentElement.lang=state.lang
 for(const [action,label] of [['history','History'],['settings','Settings'],['voice','Voice commands']]){
  const b=$('[data-a='+action+']');b.title=t(label);b.setAttribute('aria-label',t(label))
 }
 $('#demoTag').textContent=t('Demo')
 let p=state.current
 showConnection()
 const next=JSON.stringify([state.lang,state.voice,state.voiceError,state.speechLanguages,needsLogin(),state.practice,state.code,state.presets,p,state.pending,state.repeat,state.blocked,state.next,state.external,state.demo])
 if(sig!==next){
  sig=next
  const prior=document.activeElement?.dataset.a
  const top=main.scrollTop
  main.innerHTML=state.blocked||state.external?`<p class="empty">${t(state.blocked?'Connecting to PredictShift…':'Check this prediction on Twitch.')}</p>`:state.next?`<div class="empty">${t('Next round starts in')} <span id="next"></span><button data-a="stop" class="full">${t('Stop auto-repeat')}</button></div>`:p?live(p):home()
  if(state.pending){main.scrollTop=0;prevId=p?.id}
  else if(prevId===p?.id){main.scrollTop=top;if(prior&&document.body.classList.contains('keys'))main.querySelector('[data-a="'+prior+'"]')?.focus({preventScroll:true})}
  else{main.scrollTop=0;prevId=p?.id}
 }
 const v=$('#voice')
 const voiceText=needsLogin()?t(state.code?'Waiting for Twitch approval':'Sign in to use voice commands'):state.listening?t('Listening…'):!state.voice?t('Voice off'):missingPack()?t('Speech pack unavailable.'):t('Hold {0} to talk','<kbd>'+h(state.ptt)+'</kbd>')
 v.classList.toggle('talking',!!state.listening)
 const heard=!needsLogin()&&state.voice&&state.heard&&!state.listening?'<span class="heard">'+t('Heard “{0}”',h(state.heard))+'</span>':''
 const content=icon(state.listening?'AudioLines':state.voice?'Mic':'MicOff',18)+'<span>'+voiceText+heard+'</span>'+icon('CircleHelp',17)
 if(v.dataset.content!==content){v.innerHTML=content;v.dataset.content=content}
 tick()
}
function tick(){
 if($('#clock'))$('#clock').textContent=timeText(Math.max(0,Math.ceil((state.current.end-Date.now())/1000)))
 if($('#expire'))$('#expire').textContent='· '+Math.max(0,Math.ceil((state.until-Date.now())/1000))+'s'
 if($('#next'))$('#next').textContent=Math.max(0,Math.ceil((state.next-Date.now())/1000))+'s'
}
$('[data-a=history]').innerHTML=icon('History',18)
$('[data-a=settings]').innerHTML=icon('Settings',18)
