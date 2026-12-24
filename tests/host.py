import subprocess,os
from urllib.request import Request,urlopen
from urllib.error import HTTPError
from playwright.sync_api import sync_playwright
host=subprocess.Popen(['dotnet','tests/bin/Debug/net8.0/Tests.dll','--serve'],stdout=subprocess.PIPE,text=True)
base='http://127.0.0.1:17641'
try:
 assert host.stdout.readline().strip()=='ready 17641'
 for origin,key in [(base,'wrong'),('https://example.org','test-only')]:
  try:
   urlopen(Request(base+'/api',b'{"a":"state"}',headers={'Content-Type':'application/json','X-PredictShift':key,'Origin':origin}))
   raise Exception('Accepted invalid API request')
  except HTTPError as e:
   assert e.code==403
 with sync_playwright() as pw:
  b=pw.chromium.launch(executable_path=os.environ.get('CHROME'),args=['--disable-gpu'])
  p=b.new_page(viewport={'width':360,'height':458})
  p.set_default_timeout(4200)
  p.on("pageerror",lambda e:print('error',e))
  p.goto(base+'/#test-only')
  p.locator('.play').first.wait_for()
  for width,height in [(280,330),(360,458),(680,720)]:
   p.set_viewport_size(dict(width=width,height=height))
   assert p.evaluate("document.getElementById('dock').offsetWidth===innerWidth && document.getElementById('dock').offsetHeight===innerHeight && main.scrollWidth===main.clientWidth")
  p.set_viewport_size(dict(width=360,height=458))
  p.screenshot(path='out/Presets.png')
  p.locator('.play').first.click()
  p.locator('[data-a=lock]').click()
  p.locator('[data-a=no]').click()
  p.locator('[data-a=confirm]').click()
  p.locator('.play').first.wait_for()
  p.locator('[data-a=history]').click()
  assert 'No won' in p.locator('dialog').inner_text()
  p.locator('[data-a=close]').click()
  p.locator('[data-a=new]').click()
  p.fill('input[name=q]','Can I win again?')
  p.fill('input[name=alias]','win again')
  p.locator('#edit .primary').click()
  p.get_by_text('Can I win again?').first.wait_for()
  p.reload()
  p.get_by_text('Can I win again?').first.wait_for()
  p.locator('[data-a=settings]').click()
  p.select_option('select[name=ptt]','F4')
  p.locator('#options .primary').click()
  p.locator('#voice kbd').filter(has_text='F4').wait_for()
  p.locator('[data-a=settings]').click()
  assert p.locator('[data-a=login]').count()==0
  assert 'Practice build' in p.locator('#panel').inner_text()
  assert 'Client ID' not in p.locator('#panel').inner_text()
  p.locator('[data-a=close]').click()
  # Restart the control host at the same port with a new instance and revision counter.
  host.terminate();host.wait()
  host=subprocess.Popen(['dotnet','tests/bin/Debug/net8.0/Tests.dll','--serve'],stdout=subprocess.PIPE,text=True)
  assert host.stdout.readline().strip()=='ready 17641'
  p.locator('#voice kbd').filter(has_text='F8').wait_for()
  assert p.locator('.play').count()==4
  host.terminate();host.wait()
  host=subprocess.Popen(['dotnet','tests/bin/Debug/net8.0/Tests.dll','--serve','--publisher'],stdout=subprocess.PIPE,text=True)
  port=int(host.stdout.readline().strip().split()[-1])
  p.goto('http://127.0.0.1:'+str(port)+'/#test-only')
  p.locator('[data-a=login]').wait_for()
  assert p.locator('input').count()==0
  assert 'Client ID' not in p.content()
  assert p.locator('.play').count()==4 and p.locator('.play').first.is_disabled()
  assert p.locator('#demoTag').is_hidden()
  assert p.locator('[data-a=login]').bounding_box()['y'] < p.locator('.toolbar').bounding_box()['y']
  for w in (260,320,360):
   p.set_viewport_size({'width':w,'height':458})
   assert p.evaluate("document.getElementById('dock').scrollWidth<=innerWidth && main.scrollWidth<=main.clientWidth")
  p.screenshot(path='out/SignIn.png')
  p.locator('[data-a=login]').click()
  p.locator('[data-a=cancelLogin]').click()
  p.locator('[data-a=login]').wait_for()
  assert p.locator('.play').first.is_disabled()
  p.locator('[data-a=settings]').click()
  p.locator('[data-a=practice]').click()
  p.locator('#demoTag').wait_for()
  p.locator('.play').first.click()
  p.get_by_text('Sample votes only').wait_for()
  p.locator('[data-a=login]').click()
  p.locator('.code').wait_for()
  assert p.locator('.code').inner_text()=='TEST'
  assert p.locator('.play').first.is_disabled()
  p.screenshot(path='out/Authorize.png')
  p.locator('#channel').filter(has_text='@test').wait_for(timeout=12000)
  assert 'Signed in on Twitch' in p.locator('#connection').inner_text()
  assert not p.locator('[data-a=login]').count() and p.locator('#demoTag').is_hidden()
  assert p.locator('.play').first.is_enabled()
  p.screenshot(path='out/Connected.png')
  p.reload()
  p.locator('#channel').filter(has_text='@test').wait_for()
  p.locator('.play').first.click()
  p.get_by_text('Open on Twitch').wait_for()
  assert '382 viewers' not in p.locator('main').inner_text()
  p.locator('[data-a=lock]').click()
  p.locator('[data-a=yes]').click()
  p.locator('[data-a=confirm]').click()
  p.locator('.play').first.wait_for()
  p.locator('[data-a=settings]').click()
  p.locator('[data-a=disconnect]').click()
  p.locator('[data-a=signout]').click()
  p.locator('[data-a=login]').wait_for()
  assert p.locator('.play').first.is_disabled()
  assert p.locator('#demoTag').is_hidden()
  print('PASS sign-in above presets, practice opt-in, approval, status, reload, prediction and sign-out')
  b.close()
  print('PASS local server, secret + origin checks, real dock HTTP actions, settings and reload')
finally:
 host.terminate();host.wait()
