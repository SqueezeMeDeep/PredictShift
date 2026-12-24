function message(s,ms=3300){
 const n=$('#notice')
 clearTimeout(timer); n.hidden=!s; n.textContent=feedback(s)
 if(ms&&s)timer=setTimeout(()=>{n.hidden=true},ms)
}
function show(title,body,kind){
 modal=kind
 panel.innerHTML='<div class="row dialogtitle"><h2 id="paneltitle">'+h(t(title))+'</h2><button class="icon" data-a="close" aria-label="'+t('Close')+'">'+icon('X')+'</button></div>'+body+'<div class="formError" role="alert" hidden></div>'
 if(!panel.open)panel.showModal()
 panel.scrollTop=0
}
function closePanel(){if(recording)stopRecording();panel.close();modal=''}
function fail(s){if(panel.open){let x=$('.formError');x.textContent=feedback(s);x.hidden=false;x.scrollIntoView({block:'nearest'})}else message(s,5500)}
function answers(values,index){
 const box=$('#answers')
 box.innerHTML=values.map((a,i)=>`<div class="answerInput"><span class="num">${i+1}</span><input required maxlength="25" name="answer" value="${h(a)}" aria-label="${t('Answer')} ${i+1}">${values.length>2?`<button class="icon" type="button" data-a="drop" data-i="${i}" aria-label="${t('Remove answer')} ${i+1}">${icon('X',15)}</button>`:''}</div>`).join('')
 $('#addAnswer').hidden=values.length>=10
 if(index!=null)box.querySelectorAll('input')[Math.min(index,values.length-1)].focus()
}
function edit(i){
 let item=state.presets[i],p=item||{sec:120,art:0,alias:'',q:''}
 show(item?'Edit preset':'New preset',`<form id="edit">
 <input type="hidden" name="id" value="${h(p.id)}">
 <label>${t('Question')}<input name="q" required maxlength="45" value="${h(p.q)}" placeholder="${h(lang().questions[0])}"></label>
 <fieldset><legend>${t('Answers')} · 2–10</legend><div id="answers"></div><button type="button" id="addAnswer" class="quiet" data-a="addAnswer">${icon('Plus',15)}${t('Add answer')}</button></fieldset>
 <label>${t('Voice shortcut')}<input name="alias" required maxlength="28" value="${h(p.alias)}" placeholder="${h(lang().aliases[0])}" autocapitalize="off"></label>
 <p class="hint">${t('Spell out numbers.')}</p>
 <div class="fields top"><label>${t('Seconds')}<input name="sec" type="number" min="1" max="1800" step="1" required value="${p.sec}"></label><label>${t('Icon')}<select name="art">${palette.map(([x],j)=>'<option value="'+j+'" '+(j===p.art?'selected':'')+'>'+t(x)+'</option>').join('')}</select></label></div>
 <div class="buttons">${item?'<button type="button" class="danger" data-a="delete" data-i="'+i+'">'+t('Delete')+'</button>':''}<button class="primary">${t('Save preset')}</button></div></form>`,'edit')
 answers(optionsFor(p))
}
function voiceHelp(){
 const item=(key,desc)=>'<div class="hist"><strong>'+h(key)+'</strong><br>'+h(desc)+'</div>'
 const p=state.external?null:state.current,examples=state.presets.map(x=>x.alias),winners=p?.outcomes?.map((_,i)=>winCmd(p,i))||[]
 const s=state.pending?[state.pending==='refund'?cmd(4):winners[pickIndex(state.pending)],cmd(5)]:state.next?[cmd(6)]:p?[...(p.locked?[]:[cmd(0)]),...winners,cmd(3),...(state.repeat?[cmd(6)]:[])]:examples
 show('Voice commands',`<p>${hostMode?t('Hold {0}, speak and release.','<kbd>'+h(state.ptt)+'</kbd>'):t('Tap a phrase to simulate speech.')}</p>
 ${missingPack()?'<p class="danger top">'+t('Install a compatible Windows speech pack and restart OBS.')+'</p>':state.voiceError?'<p class="danger top">'+h(feedback(state.voiceError))+'</p>':''}
 ${!hostMode&&state.voice?'<div class="examples">'+s.map(x=>'<button class="full" data-a="phrase" data-text="'+h(x)+'">“'+h(x)+'”</button>').join('')+'</div>':''}
 ${p?.outcomes&&!p.binary?p.outcomes.map((x,i)=>item((i+1)+' · '+x.title,numberCmd(i))).join(''):item(examples.slice(0,3).join(' · '),t('Start a saved prediction.'))}
 ${item(cmd(0),t('Close voting early.'))}
 ${item(p?.outcomes&&!p.binary?numberCmd(Math.min(2,winners.length-1)):cmd(1)+' / '+cmd(2),t('A spoken winner pays out immediately.'))}
 ${item(cmd(3)+' → '+cmd(4),t('Return all points.'))}
 ${item(cmd(5),t('Cancel a pending choice.'))}
 <button class="full" data-a="settings">${t('Voice settings')}</button>`,'voice')
}
function showPack(code){
 const hint=$('#packHint')
 if(hint)hint.textContent=missingPack(code)?t('Install a compatible Windows speech pack and restart OBS.'):t('The dock and voice commands use this language.')
}
function settings(){
 const fkeys=Array.from({length:24},(_,i)=>'F'+(i+1))
 const select=(k,val)=>'<select name="'+k+'">'+fkeys.map(x=>'<option '+(val===x?'selected':'')+'>'+x+'</option>').join('')+'</select>'
 const actions=['Start first preset','Lock','Pick Yes','Pick No','Refund','Confirm']
 const hot=state.keys||['F6','F7','F9','F10','F11','F12']
 const status=!hostMode?t('Preview with sample points.'):!state.configured?t('Practice build. No real Channel Points are used.'):state.demo?t(state.practice?'Preview with sample points.':'Sign in with Twitch'):t('Signed in on Twitch')+' <strong>@'+h(state.login||'Twitch')+'</strong>'
 const account=!hostMode||!state.configured||state.code?'':!state.demo?'<button class="full" data-a="disconnect">'+t('Disconnect Twitch')+'</button>':state.practice?'<button class="full" data-a="exitPractice">'+t('Exit practice')+'</button>':'<button class="full" data-a="practice">'+t('Practice offline with sample points')+'</button>'
 show('Settings',`<p>${status}</p>${account}
 <form id="options"><label>${t('Language')}<select name="lang" id="language">${names.map(k=>'<option value="'+k+'" '+(k===state.lang?'selected':'')+'>'+speech[k].label+'</option>').join('')}</select></label>
 <p id="packHint" class="hint"></p>
 <label><input type="checkbox" name="voice" ${state.voice?'checked':''}>${t('Enable push-to-talk')}</label>
 <div class="row bindTitle"><label for="ptt">${t('Push-to-talk key')}</label><button class="quiet" data-a="resetPTT" type="button">${t('Reset to F8')}</button></div>
 <div class="row bindRow"><select name="ptt" id="ptt" aria-describedby="bindHint">${shortcutOptions(state.ptt)}</select>
 <button type="button" id="recordPTT" aria-pressed="false" data-a="recordPTT">${t('Change key')}</button></div>
 <p id="bindHint" role="status">${t('Choose a key or record a shortcut like Ctrl + V.')}</p>
 <label class="top"><input type="checkbox" name="hotkeys" ${state.hotkeys?'checked':''}>${t('Enable action hotkeys')}</label>
 <details><summary>${t('Keyboard and Stream Deck')}</summary><p>${t('Yes and No keys only work on Yes/No predictions.')}</p>
 ${actions.map((x,i)=>'<label class="key">'+t(x)+select('k'+i,hot[i])+'</label>').join('')}</details>
 ${hostMode?`<div class="updatePrefs">
 <label><input type="checkbox" name="notifyUpdates" ${state.notifyUpdates?'checked':''}>${t('Notify me about new releases')}</label>
 <p class="hint">${t('Checks GitHub once a day when OBS is idle. Includes betas.')}</p>
 <button type="button" class="full" data-a="checkUpdates">${t('Check for updates')}</button>
 <p id="updateStatus" class="hint" role="status"></p>
 <button type="button" id="getInstaller" class="full" data-a="downloadUpdate" hidden></button>
 </div>`:''}
 <button class="primary full">${t('Save settings')}</button></form><p class="buildTag">PredictShift 0.3.1 · ${state.configured?"Twitch":t("Offline")}</p>`,'settings')
 showPack(state.lang)
 drawUpdates()
 $('#language').onchange=e=>showPack(e.target.value)
}
function historyView(){
 show('Recent predictions',state.history.length?state.history.map(x=>'<div class="hist"><strong>'+h(x.q)+'</strong><br>'+h(translatedResult(x))+' · '+fmt(x.points)+' '+t('points')+(x.demo?' · '+t('Demo'):'')+'</div>').join(''):'<p>'+t('Your last 20 predictions will appear here.')+'</p>','history')
}
let connectionKey=''
function showConnection(){
 const bar=$('#connection')
 const key=JSON.stringify([state.lang,state.demo,state.configured,state.practice,state.login,state.code])
 if(key===connectionKey)return
 connectionKey=key
 bar.hidden=!hostMode
 $('#demoTag').hidden=hostMode&&!(state.demo&&state.practice&&!state.code)
 if(!hostMode)return
 if(!state.configured&&state.demo){
  bar.innerHTML=`<div class="connectionLine">${t('Preview with sample points.')}</div>`
 }else if(state.code){
  bar.innerHTML=`<div class="authPending"><div class="row"><span>${t('Approve on Twitch')}</span><strong class="code">${h(state.code)}</strong></div>
  <p>${t('Use this code at twitch.tv/activate if prompted.')}</p><div class="row"><button data-a="browser">${t('Reopen Twitch')}</button><button class="quiet" data-a="cancelLogin">${t('Cancel')}</button></div></div>`
 }else if(state.demo){
  bar.innerHTML=`<button class="twitch" data-a="login">${t('Sign in with Twitch')} ${icon('ExternalLink',15)}</button>`
 }else if(state.login){
  bar.innerHTML=`<div class="connectionLine signed">${icon('Check',16)}<span>${t('Signed in on Twitch')}</span><strong id="channel" title="@${h(state.login)}">@${h(state.login)}</strong></div>`
 }else{
  bar.innerHTML=`<div class="connectionLine">${t('Checking Twitch connection…')}</div>`
 }
}
document.addEventListener('click',async e=>{
 let b=e.target.closest('button[data-a]'); if(!b||busy)return
 let a=b.dataset.a,i=Number(b.dataset.i)
 switch(a){
 case 'drop':case 'addAnswer':{
  const values=[...panel.querySelectorAll('[name=answer]')].map(x=>x.value)
  if(a==='drop'&&values.length>2)values.splice(i,1)
  if(a==='addAnswer'&&values.length<10)values.push('')
  return answers(values,a==='drop'?i:values.length-1)
 }
 case 'checkUpdates':return send(a)
 case 'downloadUpdate':case 'hideUpdate':return send(a,{id:b.dataset.tag})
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
  b.disabled=true;b.textContent=t('Opening Twitch…')
  try{await send('login')}finally{b.disabled=false;b.innerHTML=initial}
  return
 }
 case 'disconnect':return show('Disconnect Twitch?','<p>'+t('Manage active predictions on Twitch after disconnecting.')+'</p><button data-a="signout" class="danger full">'+t('Disconnect Twitch')+'</button>','disconnect')
 case 'delete':return show('Delete preset?','<p>'+h(state.presets[i].q)+'</p><button class="danger full" data-a="remove" data-i="'+i+'">'+t('Delete preset')+'</button>','remove')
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
  d.alias=d.alias.normalize()
  if(!d.q||!d.alias||!/^['’\p{L}\p{M} -]+$/u.test(d.alias)||!/[\p{L}]/u.test(d.alias))return fail('Choose a unique voice shortcut.')
  const values=fd.getAll('answer').map(a=>a.trim().normalize())
  delete d.answer
  if(values.length<2||values.length>10||values.some(x=>!x||x.length>25)||new Set(values.map(x=>x.toLowerCase())).size!==values.length)return fail('Enter 2–10 unique answers of 1–25 characters.')
  d.answers=values.every((x,i)=>x===lang().pair[i])?null:values
  if(reserved.includes(d.alias)||state.presets.some(p=>p.id!==d.id&&p.alias===d.alias))return fail('Choose a unique voice shortcut.')
  return send('save',{preset:d})
 }
 if(e.target.getAttribute('id')==='options'){
  let keys=Array.from({length:6},(_,i)=>d['k'+i])
  if(recording||!d.ptt)return
  if(d.hotkeys&&keys.includes(d.ptt.split('+').pop()))return fail('This key is assigned to an action. Choose another key.')
  if(d.hotkeys&&new Set(keys).size!==6)return fail('Choose a different function key for each action.')
  return send('settings',{lang:d.lang,notifyUpdates:!!d.notifyUpdates,voice:!!d.voice,ptt:d.ptt,hotkeys:!!d.hotkeys,keys})
 }

})
document.addEventListener('keydown',()=>document.body.classList.add('keys'))
document.addEventListener('pointerdown',()=>document.body.classList.remove('keys'))
