"""Exercise the hosted update UI with simulated releases. Never start a real download."""
import json, os, subprocess
from pathlib import Path
from queue import Queue
from threading import Thread
from playwright.sync_api import sync_playwright, expect

catalog=list(json.loads(Path('web/speech.json').read_text()))
strings=json.loads(Path('web/strings.json').read_text())
host=subprocess.Popen(['dotnet','tests/bin/Debug/net8.0/Tests.dll','--serve','--publisher'],stdout=subprocess.PIPE,text=True)
try:
 port=int(host.stdout.readline().strip().split()[-1])
 lines=Queue()
 Thread(target=lambda:lines.put(host.stdout.readline().strip()),daemon=True).start()
 with sync_playwright() as pw:
  b=pw.chromium.launch(executable_path=os.environ.get('CHROME'),args=['--disable-gpu'])
  p=b.new_page(viewport={'width':340,'height':555})
  p.set_default_timeout(5000)
  errors=[]
  p.on('pageerror',lambda e:errors.append(str(e)))
  def tap(a):p.locator('[data-a="'+a+'"]:visible').last.click()
  def fit():
   for w in (260,325,390):
    p.set_viewport_size({'width':w,'height':550})
    assert p.evaluate('main.scrollWidth<=main.clientWidth && (!panel.open || panel.scrollWidth<=panel.clientWidth) && document.body.scrollWidth<=innerWidth'),w
  bar=p.locator('#updateBar')
  toggle=p.locator('[name=notifyUpdates]')
  download=p.locator('#getInstaller')
  p.goto('http://127.0.0.1:'+str(port)+'/#test-only')
  p.locator('[data-a=login]').wait_for()
  tap('settings')
  expect(toggle).not_to_be_checked()
  expect(download).to_be_hidden()
  tap('checkUpdates')
  expect(download).to_be_visible()
  expect(download).to_contain_text('v0.4.0')
  expect(toggle).not_to_be_checked()
  tap('downloadUpdate')
  assert lines.get(timeout=4)=='installer https://github.com/SqueezeMeDeep/PredictShift/releases/download/v0.4.0/PredictShift-0.4.0-Setup-x64.exe'
  expect(bar).to_be_hidden()
  toggle.check()
  p.locator('#options .primary').click()
  expect(bar).to_be_visible()
  for i,code in enumerate(catalog):
   tap('settings')
   expect(toggle).to_be_checked()
   p.select_option('#language',code)
   p.locator('#options .primary').click()
   expect(p.locator('html')).to_have_attribute('lang',code)
   expect(bar).to_contain_text('Update available' if i==0 else strings['Update available'][i-1])
   expect(bar).to_contain_text('v0.4.0')
   fit()
   tap('settings')
   expect(p.locator('[data-a=checkUpdates]')).to_have_text('Check for updates' if i==0 else strings['Check for updates'][i-1])
   expect(download).to_be_visible()
   fit()
   tap('close')
  p.set_viewport_size({'width':340,'height':560})
  p.screenshot(path='out/UpdateNotice.png')
  tap('settings');tap('practice');p.locator('#demoTag').wait_for()
  tap('start')
  p.locator('.blue').wait_for()
  expect(bar).to_be_hidden()
  tap('lock');tap('yes');tap('confirm')
  expect(bar).to_be_visible()
  tap('hideUpdate')
  expect(bar).to_be_hidden()
  p.reload()
  tap('settings')
  expect(toggle).to_be_checked()
  expect(bar).to_be_hidden()
  tap('checkUpdates')
  expect(download).to_be_visible()
  expect(bar).to_be_hidden()
  assert not errors,errors
  print('PASS manual check, installer URL, opt-in, five languages, narrow docks, active round and dismissal')
  b.close()
finally:
 host.terminate();host.wait()
