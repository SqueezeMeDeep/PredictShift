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
let state={presets:defaults,history:[],demo:true,ptt:'F8',voice:true,hotkeys:false,repeat:false},busy=false,sig='',modal='',timer,prevId
const dur=s=>s%60===0?s/60+' min':s>60?Math.floor(s/60)+' min '+s%60+' sec':s+' sec'
const fmt=n=>Number(n||0).toLocaleString('en-US')
const timeText=s=>String(Math.floor(s/60)).padStart(2,'0')+':'+String(s%60).padStart(2,'0')
const sw=(action,label,on,im)=>`<button class="switch" data-a="${action}" role="switch" aria-checked="${!!on}"><span class="name">${icon(im,16)}${label}</span><span class="track"></span></button>`
const play='<svg width="15" height="15" viewBox="0 0 15 15" aria-hidden="true"><path fill="currentColor" d="M3 2.65c0-1 1.1-1.61 1.97-1.09l8.05 4.85a1.27 1.27 0 0 1 0 2.18l-8.05 4.85A1.3 1.3 0 0 1 3 12.35Z"/></svg>'
function needsLogin(){return hostMode&&state.demo&&state.configured&&(!state.practice||!!state.code)}
function home(){
 return `<div class="toolbar"><h1>Presets</h1><button class="new" data-a="new">${icon("Plus",16)}New preset</button></div><div class="list">`+state.presets.map((p,i)=>{
 const [ic,c]=palette[p.art]||palette[0]
 return `<div class="item"><button class="pick" data-a="edit" data-i="${i}" aria-label="Edit ${h(p.q)}" title="Edit preset"><span class="symbol" style="--hue:${c}">${icon(ic,20)}</span><span class="txt">${h(p.q)}<span class="sub">${dur(p.sec)}<i class="clockdot"></i>${icon('Mic',12)}${h(p.alias)}</span></span></button><button class="play" ${needsLogin()?'disabled':''} data-a="start" data-i="${i}" aria-label="Start ${h(p.q)}" title="${needsLogin()?'Sign in with Twitch to start':'Start prediction'}">${play}</button></div>`
 }).join('')+'</div>'+(state.presets.length?'':'<p class="empty">Add a preset to start your first prediction.</p>')
}
function live(p){
 const a=p.y||0,b=p.n||0,total=a+b,yes=total?Math.round(100*a/total):0
 const pending=state.pending,lock=p.locked
 const status=lock?`<div class="badge locked">${icon('LockKeyhole',15)}${state.demo?'Demo closed':'Voting closed'}</div>`:state.demo?'<div class="badge sample">Sample votes only</div>':'<div class="badge">Open on Twitch</div>'
 const time=lock?'<button class="quiet" data-a="refund">Refund</button>':`<div class="time">${icon('Timer',16)}<span id="clock"></span></div>`
 const graph=`<div class="score"><div class="share"><div class="side blue">${h(p.yes)}<span class="big">${total?yes+'%':'–'}</span></div><div class="side pink"><span class="big">${total?100-yes+'%':'–'}</span>${h(p.no)}</div></div>
 <div class="bar ${total?'split':''}" aria-hidden="true">${a?'<i style="flex:'+a+'"></i>':''}${b?'<b style="flex:'+b+'"></b>':''}</div><div class="stats"><span class="name">${icon('Coins',15)}${fmt(total)} points</span><span class="name">${icon('Users',15)}${fmt(p.users)} viewers</span></div></div>`
 const confirm=pending?`<div class="pending" role="alert"><strong>${pending==='refund'?'Refund everyone?':'Pay out “'+h(p[pending])+'”?'}</strong><p class="hint">${state.voice&&!state.voiceError?'Say “'+(pending==='refund'?'confirm refund':'resolve '+h(pending))+'”':state.hotkeys?'Press '+h(state.keys[5])+' or click Confirm':'Click Confirm'} <span id="expire"></span></p><div class="buttons"><button data-a="back">Go back</button><button class="primary" data-a="confirm">Confirm</button></div></div>`:''
 const buttons=lock?`<div class="buttons"><button data-a="yes" class="positive">${h(p.yes)} wins</button><button data-a="no" class="negative">${h(p.no)} wins</button></div>`:`<div class="buttons"><button class="primary fav" data-a="lock">${icon('LockKeyhole',16)}Lock voting</button><button data-a="refund">${icon('RotateCcw',15)}Refund</button></div>`
 return `<div class="live"><div class="row">${status}${pending?'':time}</div><h2>${h(p.q)}</h2>${graph}${pending?confirm:buttons+sw('repeat','Auto-repeat',state.repeat,'Repeat2')}</div>`
}
function draw(){
 let p=state.current
 showConnection()
 const next=JSON.stringify([needsLogin(),state.practice,state.code,state.presets,p,state.pending,state.repeat,state.blocked,state.next,state.external,state.demo])
 if(sig!==next){
  sig=next
  const prior=document.activeElement?.dataset.a
  const top=main.scrollTop
  main.innerHTML=state.blocked?'<p class="empty">Connecting to PredictShift…</p>':state.external?'<p class="empty">A different prediction is running. Finish it on Twitch to use your presets.</p>':state.next?'<div class="empty">Next round starts in <span id="next"></span><button data-a="stop" class="full">Stop auto-repeat</button></div>':p?live(p):home()
  if(prevId===p?.id){main.scrollTop=top;if(prior&&document.body.classList.contains('keys'))main.querySelector('[data-a="'+prior+'"]')?.focus({preventScroll:true})}
  else{main.scrollTop=0;prevId=p?.id}
 }
 const v=$('#voice')
 const voiceText=needsLogin()?(state.code?'Waiting for Twitch approval':'Sign in to use voice commands'):state.listening?'Listening…':state.voice?'Hold <kbd>'+h(state.ptt)+'</kbd> to talk':'Voice off'
 v.classList.toggle('talking',!!state.listening)
 const heard=!needsLogin()&&state.voice&&state.heard&&!state.listening?'<span class="heard">Heard “'+h(state.heard)+'”</span>':''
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
