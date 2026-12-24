const speech=/*SPEECH*/
const names=Object.keys(speech)
const lang=()=>speech[state.lang]||speech['en-US']
const optionsFor=p=>p.answers||lang().pair
const binary=labels=>labels.length===2&&Object.values(speech).some(l=>l.pair.every((a,i)=>a.toLowerCase()===labels[i].toLowerCase()))
const cmd=i=>lang().commands[i]
const numberCmd=i=>lang().prefix+' '+lang().numbers[i]
const pickKey=(p,i)=>p.binary?['yes','no'][i]:'opt'+(i+1)
const pickIndex=k=>k==='yes'?0:k==='no'?1:Number(k.slice(3))-1
const winCmd=(p,i)=>p.binary?cmd(i+1):numberCmd(i)
const missingPack=(code=state.lang)=>hostMode&&Array.isArray(state.speechLanguages)&&!state.speechLanguages.includes(code)
const phrases=()=>Object.values(speech).flatMap(l=>[...l.commands,...l.numbers.map(x=>l.prefix+' '+x)])
const translations=/*STRINGS*/
function t(s,...args){
 const i=names.indexOf(state.lang)
 const line=i>0&&translations[s]?.[i-1]||s
 return line.replace(/\{(\d+)\}/g,(_,n)=>args[n]??'')
}
function translatedResult(x){return x.winner?t('{0} won',x.winner):t('Refunded')}
function feedback(msg){
 if(!msg)return ''
 if(state.lang===names[0])return msg
 if(msg===state.history?.[0]?.result+(state.history?.[0]?.demo?' · Demo':''))return translatedResult(state.history[0])+(state.history[0].demo?' · '+t('Demo'):'')
 if(msg.startsWith('Twitch rejected the prediction.'))return t('Check Channel Points on Twitch.')
 if(msg.startsWith('Twitch denied access'))return t('Check Twitch permissions and Channel Points.')
 if(msg.startsWith('Check the existing round'))return t('Finish the current round first.')
 if(msg.startsWith('Twitch returned '))return t('Check the latest result on Twitch.')
 return t(related[msg]||msg)
}
// Equivalent recovery messages from Windows, Twitch and local validation.
const related={
 'Prediction changed. Check the current round.':'Prediction changed. Try again.',
 'The account changed. Check the dock.':'Prediction changed. Try again.',
 'The connection changed. Try again.':'Prediction changed. Try again.',
 'That confirmation is no longer valid.':'Confirmation expired. No points moved.',
 'Choose a function key for each action.':'Choose a different function key for each action.',
 'Pick a different key for each action.':'Choose a different function key for each action.',
 'Hold the key for the whole command.':'Hold the key until you finish speaking.',
 'Sign in with Twitch before starting a prediction.':'Sign in with Twitch',
 'Connect Twitch first.':'Sign in with Twitch',
 'Missing token. Reconnect Twitch.':'Session expired. Connect Twitch again.',
 'Could not validate Twitch sign-in.':'Sign-in failed. Request another code.',
 'No code from Twitch. Try again.':'Sign-in failed. Request another code.',
 'Check the connection first.':'Twitch is unreachable. Check your connection and retry.',
 'Unexpected prediction. Waiting for Twitch.':'Wait for Twitch to sync first.',
 'Invalid outcome. Check Twitch.':'Check this prediction on Twitch.',
 'Verify the lock on Twitch.':'Check this prediction on Twitch.',
 'Account or permissions changed. Connect Twitch again.':'Session expired. Connect Twitch again.',
 'Command failed. Check the prediction before trying again.':'Check this prediction on Twitch.',
 'Session refreshed. Check the result and try again.':'Check the latest result on Twitch.'
}
