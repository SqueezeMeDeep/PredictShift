function message(s,ms=3300){
 const n=$('#notice')
 clearTimeout(timer); n.hidden=!s; n.textContent=s||''
 if(ms&&s)timer=setTimeout(()=>{n.hidden=true},ms)
}
function show(title,body,kind){
 modal=kind
 panel.innerHTML='<div class="row dialogtitle"><h2 id="paneltitle">'+h(title)+'</h2><button class="icon" data-a="close" aria-label="Close">'+icon('X')+'</button></div>'+body+'<div class="formError" role="alert" hidden></div>'
 if(!panel.open)panel.showModal()
 panel.scrollTop=0
}
function closePanel(){if(recording)stopRecording();panel.close();modal=''}
function fail(s){if(panel.open){let x=$('.formError');x.textContent=s;x.hidden=false;x.scrollIntoView({block:'nearest'})}else message(s,5500)}
function edit(i){
 let item=state.presets[i],p=item||{sec:120,art:0,alias:'',q:''}
 show(item?'Edit preset':'New preset',`<form id="edit">
 <input type="hidden" name="id" value="${h(p.id)}">
 <label>Question<input name="q" required maxlength="45" value="${h(p.q)}" placeholder="Will we win this game?"></label>
 <label>Voice shortcut<input name="alias" required maxlength="28" pattern="[A-Za-z ]+" value="${h(p.alias)}" placeholder="win game" autocapitalize="off"></label>
 <p class="hint">Use English words, spelling out numbers.</p>
 <div class="fields top"><label>Seconds<input name="sec" type="number" min="1" max="1800" step="1" required value="${p.sec}"></label><label>Icon<select name="art">${palette.map(([x],j)=>'<option value="'+j+'" '+(j===p.art?'selected':'')+'>'+x+'</option>').join('')}</select></label></div>
 <p class="hint top">Viewers choose Yes or No.</p>
 <div class="buttons">${item?'<button type="button" class="danger" data-a="delete" data-i="'+i+'">Delete</button>':''}<button class="primary">Save preset</button></div></form>`,'edit')
}
function voiceHelp(){
 const item=(key,desc)=>'<div class="hist"><strong>'+h(key)+'</strong><br>'+h(desc)+'</div>'
 let p=state.current
 let examples=state.presets.map(x=>x.alias)
 const s=state.pending?[state.pending==='refund'?'confirm refund':'resolve '+state.pending,'go back']:p?[...(p.locked?[]:['lock prediction']),'resolve yes','resolve no','refund prediction']:examples
 show('Voice commands',`<p>${hostMode?'Hold <kbd>'+h(state.ptt)+'</kbd>, speak one command and release. Hold again for the next command.':'This preview simulates speech. Tap a phrase to try it. Windows uses the microphone while you hold '+h(state.ptt)+'.'}</p>
 ${state.voiceError?'<p class="danger top">'+h(state.voiceError)+'</p>':''}
 ${!hostMode&&state.voice?'<div class="examples">'+s.map(x=>'<button class="full" data-a="phrase" data-text="'+h(x)+'">“'+h(x)+'”</button>').join('')+'</div>':''}
 ${item(examples.length?'“'+examples.slice(0,3).join('”, “')+'”':'Add a preset','Start a saved prediction.')}
 ${item('“Lock prediction”','Close voting early.')}
 ${item('“Resolve yes” or “Resolve no”','Close voting and settle immediately when you release the key. No second command is needed.')}
 ${item('“Refund prediction” then “Confirm refund”','Cancel and return everyone’s points.')}
 ${item('“Go back”','Cancel a pending button choice or refund.')}
 <button class="full" data-a="settings">Voice settings</button>`,'voice')
}
function settings(){
 const fkeys=Array.from({length:24},(_,i)=>'F'+(i+1))
 const select=(k,val)=>'<select name="'+k+'">'+fkeys.map(x=>'<option '+(val===x?'selected':'')+'>'+x+'</option>').join('')+'</select>'
 const names=['Start first preset','Lock','Pick Yes','Pick No','Refund','Confirm']
 const hot=state.keys||['F6','F7','F9','F10','F11','F12']
 const status=!hostMode?'Preview with sample points. Tap the microphone for example commands.':!state.configured?'Practice build. No real Channel Points are used.':state.demo?(state.practice?'Offline practice uses sample points.':'Sign in above the presets to run Twitch predictions.'):'Connected to <strong>@'+h(state.login||'Twitch')+'</strong>'
 const account=!hostMode||!state.configured||state.code?'':!state.demo?'<button class="full" data-a="disconnect">Disconnect Twitch</button>':state.practice?'<button class="full" data-a="exitPractice">Exit practice</button>':'<button class="full" data-a="practice">Practice offline with sample points</button>'
 show('Settings',`<p>${status}</p>${account}
 <form id="options"><label><input type="checkbox" name="voice" ${state.voice?'checked':''}>Enable push-to-talk</label>
 <div class="row bindTitle"><label for="ptt">Push-to-talk key</label><button class="quiet" data-a="resetPTT" type="button">Reset to F8</button></div>
 <div class="row bindRow"><select name="ptt" id="ptt" aria-describedby="bindHint">${shortcutOptions(state.ptt)}</select>
 <button type="button" id="recordPTT" aria-pressed="false" data-a="recordPTT">Change key</button></div>
 <p id="bindHint" role="status">Choose a key from the list or record a shortcut like Ctrl + V.</p>
 <label class="top"><input type="checkbox" name="hotkeys" ${state.hotkeys?'checked':''}>Enable action hotkeys</label>
 <details><summary>Keyboard and Stream Deck</summary><p>Assign these keys to Hotkey actions in Stream Deck. Keep shortcuts unique.</p>
 ${names.map((x,i)=>'<label class="key">'+x+select('k'+i,hot[i])+'</label>').join('')}</details>
 <button class="primary full">Save settings</button></form><p class="buildTag">PredictShift 0.2.3 · ${state.configured?"Twitch edition":"Offline"}</p>`,'settings')
}
function historyView(){
 show('Recent predictions',state.history.length?state.history.map(x=>'<div class="hist"><strong>'+h(x.q)+'</strong><br>'+h(x.result)+' · '+fmt(x.points)+' points'+(x.demo?' · Demo':'')+'</div>').join(''):'<p>Your last 20 completed predictions will appear here.</p>','history')
}
let connectionKey=''
function showConnection(){
 const bar=$('#connection')
 const key=JSON.stringify([state.demo,state.configured,state.practice,state.login,state.code])
 if(key===connectionKey)return
 connectionKey=key
 bar.hidden=!hostMode
 $('#demoTag').hidden=hostMode&&!(state.demo&&state.practice&&!state.code)
 if(!hostMode)return
 if(!state.configured&&state.demo){
  bar.innerHTML='<div class="connectionLine">Offline edition · Sample points only</div>'
 }else if(state.code){
  bar.innerHTML=`<div class="authPending"><div class="row"><span>Approve on Twitch</span><strong class="code">${h(state.code)}</strong></div>
  <p>Use this code at twitch.tv/activate if prompted.</p><div class="row"><button data-a="browser">Reopen Twitch</button><button class="quiet" data-a="cancelLogin">Cancel</button></div></div>`
 }else if(state.demo){
  bar.innerHTML=`<button class="twitch" data-a="login">Sign in with Twitch ${icon('ExternalLink',15)}</button>`
 }else if(state.login){
  bar.innerHTML=`<div class="connectionLine signed">${icon('Check',16)}<span>Signed in on Twitch</span><strong id="channel" title="@${h(state.login)}">@${h(state.login)}</strong></div>`
 }else{
  bar.innerHTML='<div class="connectionLine">Checking Twitch connection…</div>'
 }
}
document.addEventListener('click',async e=>{
 let b=e.target.closest('button[data-a]'); if(!b||busy)return
 let a=b.dataset.a,i=Number(b.dataset.i)
 switch(a){
 case 'history':return historyView()
 case 'settings':settings();if(hostMode)poll();return
 case 'recordPTT':return recordBinding()
 case 'resetPTT':return changeBinding('F8')
 case 'close':return closePanel()
 case 'new':case 'edit':edit(i);if(hostMode)poll();return
 case 'voice':return voiceHelp()
 case 'practice':case 'exitPractice':return send(a)
 case 'login':{
  const initial=b.innerHTML
  b.disabled=true;b.textContent='Opening Twitch…'
  try{await send('login')}finally{b.disabled=false;b.innerHTML=initial}
  return
 }
 case 'disconnect':return show('Disconnect Twitch?','<p>Control any running prediction from Twitch. Sign in again above the presets to reconnect.</p><button data-a="signout" class="danger full">Disconnect</button>','disconnect')
 case 'delete':return show('Delete preset?','<p>'+h(state.presets[i].q)+'</p><button class="danger full" data-a="remove" data-i="'+i+'">Delete preset</button>','remove')
 case 'phrase':closePanel();return send('phrase',{text:b.dataset.text})
 case 'start':case 'remove':return send(a,{id:state.presets[i].id})
 default:return send(a)
 }
})
document.addEventListener('submit',e=>{
 e.preventDefault()
 if(busy)return
 let fd=new FormData(e.target),d=Object.fromEntries(fd)
 if(e.target.getAttribute('id')==='edit'){
  d.sec=Number(d.sec);d.art=Number(d.art);d.q=d.q.trim();d.alias=d.alias.trim().toLowerCase().replace(/ +/g,' ')
  if(!d.q||!d.alias||!/^[a-z ]+$/.test(d.alias))return fail('Enter a question and a spoken shortcut using English words.')
  if(reserved.includes(d.alias)||state.presets.some(p=>p.id!==d.id&&p.alias===d.alias))return fail('Choose a unique shortcut that is not a command.')
  return send('save',{preset:d})
 }
 if(e.target.getAttribute('id')==='options'){
  let keys=Array.from({length:6},(_,i)=>d['k'+i])
  if(recording||!d.ptt)return
  if(d.hotkeys&&keys.includes(d.ptt.split('+').pop()))return fail('This key is assigned to an action. Choose another key.')
  if(d.hotkeys&&new Set(keys).size!==6)return fail('Choose a different function key for each action.')
  return send('settings',{voice:!!d.voice,ptt:d.ptt,hotkeys:!!d.hotkeys,keys})
 }

})
document.addEventListener('keydown',()=>document.body.classList.add('keys'))
document.addEventListener('pointerdown',()=>document.body.classList.remove('keys'))
