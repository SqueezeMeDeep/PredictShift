// Only capture keys in the focused dock after an explicit Change key click.
const keyGroups=/*KEYMAP*/
const keyNames=new Map(Object.values(keyGroups).flatMap(group=>Object.entries(group).map(([name,vk])=>[vk,name])))
const modifierNames={ControlLeft:'Left Ctrl',ControlRight:'Right Ctrl',AltLeft:'Left Alt',AltRight:'Right Alt',ShiftLeft:'Left Shift',ShiftRight:'Right Shift'}
let recording=false,modifierHeld='',bindTimeout
function shortcutOptions(value){
 const group=Object.entries(keyGroups).map(([name,keys])=>'<optgroup label="'+h(name)+'">'+Object.keys(keys).map(key=>'<option '+(value===key?'selected':'')+'>'+h(key)+'</option>').join('')+'</optgroup>').join('')
 return (value.includes('+')?'<option selected>'+h(value)+'</option>':'')+group
}
function changeBinding(value){
 const input=$('#options [name=ptt]')
 if(!input)return
 if(value)input.innerHTML=shortcutOptions(value)
 stopRecording()
 panel.querySelector('.formError').hidden=true
}
function stopRecording(){
 clearTimeout(bindTimeout)
 recording=false;modifierHeld=''
 const btn=$('#recordPTT')
 if(!btn)return
 btn.textContent='Change key';btn.setAttribute('aria-pressed','false')
 $('#bindHint').textContent='Choose a key from the list or record a shortcut like Ctrl + V.'
 $('#options [name=ptt]').disabled=false
 $('#options .primary').disabled=false
}
function recordBinding(){
 if(recording){stopRecording();return}
 recording=true;modifierHeld=''
 const btn=$('#recordPTT')
 btn.focus()
 btn.textContent='Cancel';btn.setAttribute('aria-pressed','true')
 $('#options [name=ptt]').disabled=true
 $('#options .primary').disabled=true
 $('#bindHint').textContent='Press a key or mouse side button. Esc cancels.'
 panel.querySelector('.formError').hidden=true
 bindTimeout=setTimeout(stopRecording,15000)
}
function keyName(e){
 if(e.type==='mousedown')return ({1:'Middle click',3:'Mouse 4',4:'Mouse 5'})[e.button]
 if(modifierNames[e.code])return modifierNames[e.code]
 if(e.code==='IntlBackslash')return 'Intl backslash'
 return keyNames.get(e.keyCode)
}
function withModifiers(e,key){
 if(!key||e.metaKey)return ''
 if(Object.values(modifierNames).includes(key))return key
 return [e.ctrlKey?'Ctrl':'',e.altKey?'Alt':'',e.shiftKey?'Shift':'',key].filter(Boolean).join('+')
}
function bindEvent(e){
 if(!recording)return
 if(e.type==='mousedown'&&![1,3,4].includes(e.button)){if(e.target.id!=='recordPTT')stopRecording();return}
 e.stopImmediatePropagation();e.preventDefault()
 if(e.repeat)return
 if(e.key==='Escape'){stopRecording();return}
 const key=keyName(e)
 if(e.type==='keyup'){
  if(modifierHeld&&key===modifierHeld)changeBinding(key)
  return
 }
 if(!key||e.metaKey){modifierHeld='';$('#bindHint').textContent='Choose a different key. Esc cancels.';return}
 if(modifierNames[e.code]){
  modifierHeld=key
  $('#bindHint').textContent='Release '+key+' to use it alone, or press another key.'
  return
 }
 changeBinding(withModifiers(e,key))
}
for(const event of ['keydown','keyup','mousedown'])document.addEventListener(event,bindEvent,true)
window.addEventListener('blur',()=>{if(recording)stopRecording()})
panel.addEventListener('close',()=>{if(recording)stopRecording()})
panel.addEventListener('cancel',e=>{if(recording){e.preventDefault();stopRecording()}})
