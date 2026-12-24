"""Exercise all five languages, numbered winners and the real hosted dock in practice mode."""
from pathlib import Path
from playwright.sync_api import sync_playwright, expect
import json,os,subprocess
catalog=json.loads(Path('web/speech.json').read_text())
names=list(catalog)
strings=json.loads(Path('web/strings.json').read_text())
host=subprocess.Popen(['dotnet','tests/bin/Debug/net8.0/Tests.dll','--serve','--publisher'],stdout=subprocess.PIPE,text=True)
try:
 port=int(host.stdout.readline().strip().split()[-1])
 with sync_playwright() as pw:
  b=pw.chromium.launch(executable_path=os.environ.get('CHROME'),args=['--disable-gpu'])
  p=b.new_page(viewport={'width':340,'height':555})
  p.set_default_timeout(4200)
  errors=[]
  p.on('pageerror',lambda e:errors.append(str(e)))
  dest=Path('out')
  def tap(a):p.locator('[data-a="'+a+'"]:visible').last.click()
  def locale(code):
   tap('settings')
   p.select_option('#language',code)
   p.locator('#options .primary').click()
   expect(p.locator('html')).to_have_attribute('lang',code)
   expect(p.locator('h1')).to_have_text('Presets' if code==names[0] else strings['Presets'][names.index(code)-1])
   assert catalog[code]['questions'][0] in p.locator('.pick').first.inner_text()
  def fit():
   for w in (260,325,390):
    p.set_viewport_size({'width':w,'height':550})
    assert p.evaluate("main.scrollWidth<=main.clientWidth && (!panel.open || panel.scrollWidth<=panel.clientWidth) && document.body.scrollWidth<=innerWidth"),(w,p.locator('body').inner_text())
  def add(n,alias):
   tap('new')
   p.fill('[name=q]','Where do we finish?')
   p.fill('[name=alias]',alias)
   for i in range(n-2):tap('addAnswer')
   if n==10:assert p.locator('#addAnswer').is_hidden()
   for i,x in enumerate(['1st place','2nd to 5th','6th to 10th','11th or lower'] if n==4 else ['Option '+str(i+1) for i in range(n)]):
    p.locator('[name=answer]').nth(i).fill(x)
   fit()
   p.locator('#edit .primary').click()
   p.locator('dialog').wait_for(state='hidden')
  p.goto(Path('out/PredictShift-0.3.0-Preview.html').resolve().as_uri())
  expect(p.locator('.outcome')).to_have_count(4)
  tap('voice');p.locator('[data-text="resolve option three"]').click()
  tap('history');expect(p.locator('dialog')).to_contain_text('6th to 10th won')
  p.goto(Path('out/PredictShift-Preview.html').resolve().as_uri())
  add(4,'prédiction finale')
  for code,l in catalog.items():
   locale(code)
   fit();tap('settings');fit();tap('close')
   tap('start');expect(p.locator('.outcome')).to_have_count(4)
   fit()
   if code=='en-US':p.screenshot(path='out/Four.png')
   tap('voice')
   command=l['prefix']+' '+l['numbers'][2]
   p.locator('[data-text="'+command+'"]').click()
   tap('history');assert '6th to 10th' in p.locator('dialog').inner_text()
   tap('close');p.locator('.play').first.click()
   assert p.locator('.blue').inner_text().startswith(l['pair'][0])
   tap('voice');p.locator('[data-text="'+l['commands'][1]+'"]').click()
   assert p.locator('.play').count()==5
   print('PASS preview',code,command)
  add(10,'último lugar')
  tap('start');tap('lock');tap('opt10')
  expect(p.locator('.pending')).to_contain_text('Option 10')
  tap('confirm');tap('history');expect(p.locator('dialog')).to_contain_text('Option 10')
  tap('close')
  p.goto('http://127.0.0.1:'+str(port)+'/#test-only')
  p.locator('[data-a=login]').wait_for()
  locale('es-ES')
  tap('settings');tap('practice');p.locator('#demoTag').wait_for()
  add(4,'primera posición')
  p.reload()
  expect(p.locator('html')).to_have_attribute('lang','es-ES')
  expect(p.locator('.play')).to_have_count(5)
  tap('start');tap('lock');tap('opt3');expect(p.locator('.pending')).to_contain_text('6th to 10th')
  tap('confirm');p.locator('.play').first.wait_for()
  tap('history');expect(p.locator('dialog')).to_contain_text('Ganó 6th to 10th')
  tap('close')
  assert not errors,errors
  print('PASS hosted dock, saved language, accented shortcut, four answers, third winner and localized history')
  b.close()
finally:
 host.terminate();host.wait()
