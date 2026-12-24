import json,pathlib
P=pathlib.Path
def pack(mode,dest):
    css=P('web/theme.css').read_text(encoding='utf8')
    app='\n'.join(P('web/'+f+'.js').read_text(encoding='utf8') for f in ['locales','view','bindings','actions','driver'])
    app=app.replace('/*KEYMAP*/',P('web/keys.json').read_text(encoding='utf8'))
    app=app.replace('/*SPEECH*/',P('web/speech.json').read_text(encoding='utf8'))
    app=app.replace('/*STRINGS*/',P('web/strings.json').read_text(encoding='utf8'))
    html=P('web/index.html').read_text(encoding='utf8').replace('/*STYLE*/',css).replace('/*ICONS*/',P('web/icons.json').read_text(encoding='utf8')).replace('/*HOST*/',json.dumps(mode)).replace('/*APP*/',app)
    if mode:
        html=html.replace('<body>', '<body class="obs">')
    notices=P('assets/Lucide-LICENSE.txt').read_text(encoding='utf8').replace('--','—')
    P(dest).write_text(html+'\n<!-- '+notices+' -->',encoding='utf8')
P('out').mkdir(exist_ok=True)
pack(False,'out/PredictShift-Preview.html')
pack(True,'out/Dock.html')
sample=P('out/PredictShift-Preview.html').read_text(encoding='utf8').replace('<html lang="en">','<html lang="en" data-walkthrough>')
P('out/PredictShift-0.3.0-Preview.html').write_text(sample, encoding='utf8')
