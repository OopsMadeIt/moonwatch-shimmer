"""Offline x64 build. Run python -I -B -X utf8 build.py. Build into a fresh directory."""
from pathlib import Path
import sys,os,hashlib,shutil,subprocess as sp,ctypes as c,struct,runpy
here=Path(__file__).resolve().parent
os.chdir(here)
out=here/'Build'; player=out/'Runtime'; work=out/'Work'
fw=Path(os.environ['SystemRoot'])/'Microsoft.NET/Framework64/v4.0.30319'
refs=['WPF/PresentationFramework','WPF/PresentationCore','WPF/WindowsBase','System.Xaml','System.Core','System.Runtime.Serialization','System.Xml','System.Windows.Forms','Microsoft.CSharp','System.Management','System.Drawing']
themes=['media','paper']; langs=['en','zh','ja','ko']
def run(*args,cwd=here):
    sp.run(list(map(str,args)),check=True,creationflags=sp.CREATE_NO_WINDOW,cwd=cwd)
def digest(f):
    with f.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def compiler():
    run(fw/'csc.exe','/nologo','/optimize+','/platform:x64','/codepage:65001','/out:Build/Runtime/Moonwatch.exe','/target:winexe','/win32manifest:Player/app.manifest','/win32icon:Player/moon.ico','/main:Silvernight.Once',*['/r:'+str(fw/(r+'.dll')) for r in refs],*[str(f.relative_to(here)) for f in sorted((here/'Player').glob('*.cs'))])
def native(name,src,*args):
    run('g++','-std=c++17','-O3','-static','-shared','-s','-mssse3','-Wl,--no-insert-timestamp',src,*args,'-o','Build/Runtime/'+name+'.dll')
def compile_assets():
    out.mkdir();work.mkdir()
    shutil.copytree(here/'Assets',player)
    runpy.run_path('mix.py')['render'](player/'Audio')
    compiler()
    for name in ('libEGL','libGLESv2','z'):
        run('dlltool','-d',('Renderer/' if name!='z' else '')+name+'.def','-l','Build/Work/'+name+'.a')
    native('Shimmer','Native/Live.cpp','Build/Work/libEGL.a','Build/Work/libGLESv2.a')
    native('SilkStage','Player/Display.cpp','-ld2d1','-ldwrite','-lgdi32','-luser32','-lole32','-luuid')
    native('SilkCache','codec.cpp','-DSIGNED_INDEX','Build/Work/z.a')
    native('Encoder','codec.cpp','Build/Work/z.a')
    run(fw/'csc.exe','/nologo','/platform:x64','/optimize+','/codepage:65001','/out:Build/Runtime/Render.exe','/main:PrepareCache','/win32manifest:Player/app.manifest',*['/r:'+str(fw/(r+'.dll')) for r in refs],'Bake.cs',*[str(f.relative_to(here)) for f in sorted((here/'Player').glob('*.cs'))])
def bundle():
    run(sys.executable,'-I','-B','-X','utf8','installer.py')
    run(sys.executable,'-I','-B','-X','utf8','bundle.py')
if __name__=='__main__':
    if not __debug__:raise RuntimeError('Use Python without -O')
    run(sys.executable,'-I','-B','-X','utf8','verify.py')
    if not sys.argv[1:]:
        compile_assets()
        bundle()
    elif sys.argv[1:]==['--full']:
        if not (out/'Verified').exists():
            run(out/'Moonwatch-Shimmer-17.9-Setup.exe','--prepare-only',cwd=out)
        run(sys.executable,'-I','-B','-X','utf8','installer.py','--full')
    else:raise ValueError('Run build.py first, then optionally build.py --full')
