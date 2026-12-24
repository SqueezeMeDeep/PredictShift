"""Compare plugin imports with an unpacked Windows OBS Studio 33 build."""
from pathlib import Path
import sys
import pefile
root=Path(sys.argv[1])
out=Path('out')
plugin=pefile.PE(str(out/'PredictShift.dll'))
runtime=pefile.PE(str(out/'PredictShift.Runtime.dll'))
for dll in (plugin,runtime):
    assert dll.FILE_HEADER.Machine == 0x8664 and dll.is_dll()
    assert dll.OPTIONAL_HEADER.DllCharacteristics & 0x140 == 0x140
def exports(dll):
    return {e.name for e in dll.DIRECTORY_ENTRY_EXPORT.symbols if e.name}
required={b'obs_module_'+x for x in (b'load',b'unload',b'name',b'description',b'set_pointer',b'ver')}
assert required <= exports(plugin)
files={f.name.lower():f for f in (root/'bin'/'64bit').glob('*.dll')}
targets={'qt6widgets.dll','qt6core.dll','obs.dll','obs-frontend-api.dll'}
count=0
for mod in plugin.DIRECTORY_ENTRY_IMPORT:
    name=mod.dll.decode().lower()
    if name not in targets:
        assert name in {'kernel32.dll','vcruntime140.dll','vcruntime140_1.dll','msvcp140.dll','user32.dll','ole32.dll','qt6gui.dll'} or name.startswith('api-ms-win-'),name
        continue
    symbols=exports(pefile.PE(str(files[name]),max_symbol_exports=65536))
    needed={item.name for item in mod.imports}
    assert not needed-symbols,(name,needed-symbols)
    count+=len(needed)
    targets.remove(name)
assert not targets,targets
browser=next(root.rglob('obs-browser.dll'))
assert {b'obs_browser_create_qcef',b'obs_browser_qcef_version_export'} <= exports(pefile.PE(str(browser)))
print('PASS both x64 DLLs, six OBS entry points,',count,'OBS/Qt imports, two browser exports')
