"""Test shortcut capture and conflicts inside a locally hosted, simulated dock."""
from playwright.sync_api import sync_playwright
import os,subprocess
host=subprocess.Popen(['dotnet','tests/bin/Debug/net8.0/Tests.dll','--serve','--publisher'],stdout=subprocess.PIPE,text=True)
try:
 port=int(host.stdout.readline().strip().split()[-1])
 with sync_playwright() as pw:
  b=pw.chromium.launch(executable_path=os.environ.get('CHROME'),args=['--disable-gpu'])
  p=b.new_page(viewport={'width':360,'height':500})
  p.set_default_timeout(4600)
  errors=[]
  p.on('pageerror',lambda err:errors.append(str(err)))
  p.goto('http://127.0.0.1:'+str(port)+'/#test-only')
  def tap(a):p.locator('[data-a="'+a+'"]:visible').last.click()
  def save():p.locator('#options .primary').click()
  def key():return p.input_value('#ptt')
  p.locator('[data-a=login]').wait_for()
  tap('settings');tap('practice')
  p.locator('#demoTag').wait_for()
  tap('settings')
  assert key()=='F8'
  tap('recordPTT');p.keyboard.press('Escape')
  assert key()=='F8' and p.locator('#options').is_visible()
  tap('recordPTT');tap('recordPTT')
  assert p.locator('#ptt').is_enabled()
  for k,expected in [('v','V'),('Control+Shift+t','Ctrl+Shift+T'),('AltLeft','Left Alt'),('Space','Space'),('F12','F12'),('2','2'),('Control+v','Ctrl+V')]:
   tap('recordPTT');p.keyboard.press(k)
   assert key()==expected,(key(),expected)
  p.screenshot(path='out/Bindings.png')
  save()
  p.locator('#voice kbd').filter(has_text='Ctrl+V').wait_for()
  tap('settings');assert key()=='Ctrl+V'
  for n,expected in [(1,'Middle click'),(3,'Mouse 4'),(4,'Mouse 5')]:
   tap('recordPTT')
   p.dispatch_event('#recordPTT','mousedown',dict(button=n))
   assert key()==expected,(key(),expected)
  p.check('input[name=hotkeys]')
  tap('recordPTT');p.keyboard.press('Control+F6');save()
  assert p.locator('.formError').is_visible()
  tap('resetPTT');assert key()=='F8'
  p.select_option('#ptt','Mouse 4');save()
  p.locator('#voice kbd').filter(has_text='Mouse 4').wait_for()
  p.reload()
  p.locator('#voice kbd').filter(has_text='Mouse 4').wait_for()
  tap('settings')
  for width in (260,280,360,440):
   p.set_viewport_size({'width':width,'height':380})
   assert p.evaluate("panel.scrollWidth<=panel.clientWidth"),width
  assert not errors,errors
  print('PASS keyboard, modifier, chord, mouse buttons, reset, cancel, conflict, reload and narrow layouts')
  b.close()
finally:
 host.terminate();host.wait()
