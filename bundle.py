"""Bundle the offline installer without shipping pre-rendered frames."""
from pathlib import Path
import os,hashlib,zipfile,subprocess as sp
root=Path(__file__).resolve().parent;os.chdir(root)
out=root/'Build';rt=out/'Runtime'
fw=Path(os.environ['SystemRoot'])/'Microsoft.NET/Framework64/v4.0.30319'
layout=out/'Layout.txt'
def sha(f):
    with f.open('rb') as fp:return hashlib.file_digest(fp,'sha256').hexdigest()
def add(z,name,f,kind):
    info=zipfile.ZipInfo(name,(2026,1,1,0,0,0))
    info.create_system=0;info.external_attr=32
    z.writestr(info,f.read_bytes(),compress_type=kind,compresslevel=9 if kind else None)
def build():
    files={};vendor='Moonwatch-17.9-Source.zip'
    manifest=(root/'SHA256SUMS.txt').read_text('utf8').splitlines()
    for record in manifest:
        _,n=record.split('  ',1)
        if n.startswith('Assets/'):files[n[7:]]=(root/n,'S')
    files['Readme.txt']=(root/'Readme.txt','S')
    for n in ['Moonwatch.exe','Shimmer.dll','SilkStage.dll','SilkCache.dll','Encoder.dll','Render.exe']+['Audio/'+l+'.wav' for l in ['en','zh','ja','ko']]:
        files[n]=(rt/n,'B')
    files[vendor]=(out/vendor,'B');files['Install.msi']=(out/'Install.msi','B')
    lines=[]
    with zipfile.ZipFile(out/'Payload.zip','w') as z:
        for n,(f,t) in sorted(files.items()):
            lines.append(t+' '+str(f.stat().st_size)+' '+sha(f)+' '+n+'\n')
            if t=='B':add(z,n,f,zipfile.ZIP_STORED if n==vendor else zipfile.ZIP_DEFLATED)
    for s in (root/'Cache.txt').read_text('ascii').splitlines():
        n,size,digest=s.split();lines.append('G '+size+' '+digest+' '+n+'\n')
    assert len(lines)==38
    layout.write_bytes(''.join(lines).encode('ascii'))
    refs=['WPF/PresentationFramework','WPF/PresentationCore','WPF/WindowsBase','System.Xaml','System.Core','System.IO.Compression','System.Xml']
    sp.run([str(fw/'csc.exe'),'/nologo','/optimize+','/platform:x64','/codepage:65001','/out:Build/Moonwatch-Shimmer-17.9-Setup.exe','/target:winexe','/win32manifest:Player/app.manifest','/win32icon:Player/moon.ico','/resource:Build/Payload.zip,offline','/resource:Build/Layout.txt,layout',*['/r:'+str(fw/(r+'.dll')) for r in refs],'Setup.cs'],check=True)
    f=out/'Moonwatch-Shimmer-17.9-Setup.exe'
    print('PASS setup',f.stat().st_size,sha(f),flush=True)
if __name__=='__main__':build()
