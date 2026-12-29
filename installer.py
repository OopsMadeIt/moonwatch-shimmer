"""Build the compact layout or a stand-alone MSI from the exact verified cache."""
from pathlib import Path
import win32com.client as com, subprocess as sp, sys, os, uuid, hashlib, zipfile, re, shutil
here=Path(__file__).resolve().parent
os.chdir(here)
build=here/'Build'; runtime=build/'Runtime'
if __name__ != '__main__' or sys.argv[1:] not in ([], ['--full']):
    raise SystemExit('Use build.py or build.py --full')
full = bool(sys.argv[1:])
if full:
    runtime=build/'Verified'
import runpy
verify = runpy.run_path(str(here/'verify.py'))['verify']
verify()
tmp=build/('Msi'+uuid.uuid4().hex[:8])
tmp.mkdir()
engine=com.Dispatch("WindowsInstaller.Installer")
def prop(o,n,*a):
    v=o._oleobj_
    return v.Invoke(v.GetIDsOfNames(n),0,2,True,*a)
def put(o,n,*a):
    v=o._oleobj_
    v.Invoke(v.GetIDsOfNames(n),0,4,False,*a)
def sha(f):
    with f.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def guid(u):return '{'+str(u).upper()+'}'
def caches():
    return {n:(int(size),digest) for n,size,digest in (line.split() for line in (here/'Cache.txt').read_text('ascii').splitlines())}
def collect():
    files=[]
    for line in (here/'SHA256SUMS.txt').read_text('utf8').splitlines():
        digest,rel=line.split('  ',1)
        f=(here/rel).resolve()
        if not f.is_relative_to(here) or sha(f)!=digest:raise ValueError('source integrity: '+rel)
        files.append(f)
    files.append(here/'SHA256SUMS.txt')
    zipfile_path=build/'Moonwatch-17.9-Source.zip'
    if full:
        with zipfile.ZipFile(zipfile_path) as z:
            assert z.namelist()==[f.relative_to(here).as_posix() for f in files]
            for f in files:
                assert z.read(f.relative_to(here).as_posix()) == f.read_bytes()
    else:
        pack_source(files,zipfile_path)
    entries={f.relative_to(here/'Assets').as_posix() for f in files if f.is_relative_to(here/'Assets')}
    entries.update(['Moonwatch.exe','Shimmer.dll','SilkCache.dll','SilkStage.dll','guide.bin','silk.bin'])
    entries.update('Audio/'+k+'.wav' for k in ('en','ja','zh','ko'))
    entries.update(t+'-'+l+'.slc' for t in ('media','paper') for l in ('en','ja','zh','ko'))
    payload={k:runtime/k for k in sorted(entries)}
    payload[zipfile_path.name]=zipfile_path
    payload['Readme.txt']=here/'Readme.txt'
    hashes={line.split()[3]:line.split()[2] for line in (build/'Layout.txt').read_text('ascii').splitlines()} if full else {}
    for rel,f in payload.items():
        if rel in caches() and not full:continue
        if not f.is_file() or not f.resolve().is_relative_to(here) or f.is_symlink():raise ValueError(rel)
        if full and (sha(f)!=hashes[rel] or (rel in caches() and sha(f)!=caches()[rel][1])):raise ValueError(rel)
    return payload
def pack_source(files,zipfile_path):
    with zipfile.ZipFile(zipfile_path,'x',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
        for f in files:
            zi=zipfile.ZipInfo(f.relative_to(here).as_posix(),(2026,1,1,0,0,0))
            zi.create_system=0;zi.external_attr=32
            z.writestr(zi,f.read_bytes(),compress_type=zipfile.ZIP_DEFLATED,compresslevel=9)
def cabinet(entries):
    lines=['.OPTION EXPLICIT','.Set CabinetNameTemplate=payload.cab','.Set DiskDirectoryTemplate=.','.Set MaxDiskSize=0','.Set MaxCabinetSize=0','.Set MaxDiskFileCount=0','.Set CompressionType=MSZIP','.Set Cabinet=on','.Set Compress=on','.Set FolderSizeThreshold=10000000','.Set RptFileName=packing.rpt','.Set InfFileName=packing.inf']
    for ident,f in entries:
        lines.append('"'+os.path.relpath(f,tmp)+'" '+ident)
    (tmp/'files.ddf').write_text('\n'.join(lines)+'\n','ascii')
    with (tmp/'cab.log').open('wb') as log:
        sp.run([str(Path(os.environ['SystemRoot'])/'System32/makecab.exe'),'/F','files.ddf'],cwd=tmp,stdout=log,stderr=sp.STDOUT,check=True)
    return tmp/'payload.cab'
def table(name,cols,pk,rows):
    spec=[x.split(':') for x in cols.split()]
    lines=[[f[0] for f in spec],[f[1] for f in spec],[name]+pk.split()]+list(rows)
    for row in lines[3:]:
        if len(row)!=len(spec):raise ValueError((name,row))
    data=''.join('\t'.join(str(v) for v in row)+'\r\n' for row in lines)
    (tmp/(name+'.idt')).write_bytes(data.encode('gbk'))
    try:db.Import(str(tmp),name+'.idt')
    except Exception:
        print('ERROR importing',name,flush=True);raise
def stream(cab):
    r=engine.CreateRecord(2);put(r,'StringData',1,'payload.cab');r.SetStream(2,str(cab))
    v=db.OpenView('INSERT INTO ~_Streams~ (~Name~, ~Data~) VALUES (?, ?)'.replace('~',chr(96)))
    v.Execute(r);v.Close()
def create(files):
    global db
    product=uuid.uuid4()
    destination=build/('Moonwatch-Shimmer-17.9-x64.msi' if full else 'Install.msi')
    if destination.exists():raise FileExistsError(destination)
    db=engine.OpenDatabase(str(tmp/'setup.msi'),3)
    (tmp/'cp.idt').write_bytes(b'\r\n\r\n936\t_ForceCodepage\r\n')
    db.Import(str(tmp),'cp.idt')
    summary=com.Dispatch(prop(db,'SummaryInformation',18))
    for k,val in {1:936,2:'Installation Database',3:'Moonwatch Shimmer 17.9',4:'Moonwatch',5:'Installer',7:'x64;2052',9:guid(uuid.uuid4()),14:500,15:(10 if full else 8),18:'Moonwatch Build',19:2}.items():
        put(summary,'Property',k,val)
    summary.Persist()
    props={'ProductCode':guid(product),'ProductName':'月泊星河 · 微闪 17.9','ProductVersion':'17.9.0','ProductLanguage':2052,'Manufacturer':'Moonwatch','ARPNOMODIFY':1,'ARPURLINFOABOUT':'','INSTALLLEVEL':1,'UpgradeCode':'{4F6CCDB8-C859-446F-A033-4CD7C72895A1}','DefaultUIFont':'Body','SecureCustomProperties':'PREVIOUS'}
    table('Property','Property:s72 Value:l0','Property',[(k,v) for k,v in props.items() if v!=''])
    table('Upgrade','UpgradeCode:s38 VersionMin:S20 VersionMax:S20 Language:S255 Attributes:i4 Remove:S255 ActionProperty:s72','UpgradeCode VersionMin VersionMax Language Attributes',[(props['UpgradeCode'],'0.0.0','','',258,'','PREVIOUS')])
    table('LaunchCondition','Condition:s255 Description:l255','Condition',[
        ['Installed OR (VersionNT64 AND NOT ALLUSERS)','需要 64 位 Windows，安装范围为当前用户。'],
        ['Installed OR NOT PREVIOUS','检测到另一份微闪安装，请先在已安装的应用中卸载它。']])
    dirs=[('TARGETDIR','','SourceDir'),('LocalAppDataFolder','TARGETDIR','.'),('DPROG','LocalAppDataFolder','Programs:.'),('DAPP','DPROG','MW179|Moonwatch-Shimmer-17.9:.'),('DART','DAPP','media:media'),('DDAY','DAPP','paper:paper'),('DAUDIO','DAPP','Audio:Audio'),('ProgramMenuFolder','TARGETDIR','.'),('DMENU','ProgramMenuFolder','MOON179|月泊星河 - 微闪'),('DesktopFolder','TARGETDIR','.'),('DDESK','DesktopFolder','.')]
    if full:dirs=[(key,up,default.split(':')[0]) for key,up,default in dirs]
    table('Directory','Directory:s72 Directory_Parent:S72 DefaultDir:l255','Directory',dirs)
    comp=[];registry=[];ft=[];cabinet_order=[];fid={}
    key=r'Software\MoonwatchShimmer179'
    for j,(rel,f) in enumerate(files.items(),1):
        folder={'media':'DART','paper':'DDAY','Audio':'DAUDIO','.':'DAPP'}[str(Path(rel).parent)]
        ident='F%03d'%j;fid[rel]=ident
        name=Path(rel).name
        if not re.fullmatch(r'[a-zA-Z0-9_]{1,8}(\.[a-zA-Z0-9]{1,3})?',name):
            name=ident+'.'+(Path(rel).suffix[1:4].upper() or 'BIN')+'|'+name
        comp.append(('C'+ident,guid(uuid.uuid5(product,rel)),folder,260,'','R'+ident))
        registry.append(('R'+ident,1,key+'\\Files',ident,'#1','C'+ident))
        ft.append((ident,'C'+ident,name,caches()[rel][0] if rel in caches() else f.stat().st_size,'17.9.0.0' if rel=='Moonwatch.exe' else '','',16384 if full else 8192,j))
        cabinet_order.append((ident,f))
    main='C'+fid['Moonwatch.exe']
    registry.append(('RDefaults',1,key,'*','',main))
    table('Feature','Feature:s38 Feature_Parent:S38 Title:L64 Description:L255 Display:I2 Level:i2 Directory_:S72 Attributes:i2','Feature',[('Main','','Moonwatch','Shimmer 17.9',1,1,'DAPP',0)])
    table('Component','Component:s72 ComponentId:S38 Directory_:s72 Attributes:i2 Condition:S255 KeyPath:S72','Component',comp)
    table('FeatureComponents','Feature_:s38 Component_:s72','Feature_ Component_',[('Main',r[0]) for r in comp])
    table('Registry','Registry:s72 Root:i2 Key:l255 Name:L255 Value:L0 Component_:s72','Registry',registry)
    table('File','File:s72 Component_:s72 FileName:l255 FileSize:i4 Version:S72 Language:S20 Attributes:I2 Sequence:i4','File',ft)
    table('Media','DiskId:i2 LastSequence:i4 DiskPrompt:L64 Cabinet:S255 VolumeLabel:S32 Source:S72','DiskId',[(1,len(files),'','#payload.cab' if full else '','','')])
    links=[]
    for j,(folder,name,args) in enumerate([('DDESK','月泊星河 · 微闪',''),('DMENU','月泊星河 · 微闪',''),('DMENU','设置与试播','--settings'),('DMENU','仅播放动画','--preview')]):
        links.append(('S'+str(j),folder,'MW179'+str(j)+'|'+name,main,'[#'+fid['Moonwatch.exe']+']',args,'Moonwatch Shimmer 17.9','','','',1,'DAPP'))
    table('Shortcut','Shortcut:s72 Directory_:s72 Name:l128 Component_:s72 Target:s72 Arguments:S255 Description:L255 Hotkey:I2 Icon_:S72 IconIndex:I2 ShowCmd:I2 WkDir:S72','Shortcut',links)
    table('RemoveFile','FileKey:s72 Component_:s72 FileName:L255 DirProperty:s72 InstallMode:i2','FileKey',[('EmptyMenu',main,'','DMENU',2)])
    plan={'FindRelatedProducts':25,'LaunchConditions':100,'ValidateProductID':700,'CostInitialize':800,'FileCost':900,'CostFinalize':1000,'InstallValidate':1400,'InstallInitialize':1500,'ProcessComponents':1600,'UnpublishFeatures':1800,'RemoveRegistryValues':2600,'RemoveShortcuts':3200,'RemoveFiles':3500,'InstallFiles':4000,'CreateShortcuts':4500,'WriteRegistryValues':5000,'RegisterUser':6000,'RegisterProduct':6100,'PublishFeatures':6300,'PublishProduct':6400,'InstallFinalize':6600}
    seq='Action:s72 Condition:S255 Sequence:I2'
    table('InstallExecuteSequence',seq,'Action',[(k,'',n) for k,n in plan.items()])
    table('AdminExecuteSequence',seq,'Action',[(k,'',plan[k]) for k in ['CostInitialize','FileCost','CostFinalize','InstallValidate','InstallInitialize','InstallFiles','InstallFinalize']])
    table('InstallUISequence',seq,'Action',[(k,'',n) for k,n in plan.items() if n<=1000]+[('Welcome','NOT Installed',1100),('ExecuteAction','',1300),('Finished','NOT Installed',-1)])
    table('TextStyle','TextStyle:s72 FaceName:s32 Size:i2 Color:I4 StyleBits:I2','TextStyle',[('Body','Microsoft YaHei UI',9,3419178,0),('Title','Microsoft YaHei UI',15,7488294,1),('Tag','Segoe UI',9,11226467,1)])
    dialogs=[];controls=[];events=[]
    for name,caption,first,second in [('Welcome','安装月泊星河 · 微闪','取消','安装'),('Finished','安装完成','','完成')]:
        dialogs.append((name,50,50,362,184,3,caption,'OK','OK','Back' if first else 'OK'))
        def ctrl(tag,kind,x,y,w,h,text,nextkey=''):
            controls.append((name,tag,kind,x,y,w,h,3,'',text,nextkey,''))
        ctrl('Tag','Text',18,12,319,16,'{\\Tag}MOONWATCH     /     SHIMMER     17.9')
        ctrl('Title','Text',17,31,319,26,'{\\Title}'+('月泊星河 · 微闪' if first else '月泊星河已安装'))
        if first:
            message='仅安装到当前账户。新建独立的桌面和开始菜单入口，保留原有快捷方式。\\n\\n包含四语配音、深浅主题和源码。无需联网，安装约需 800 MB 空间。'
        else:
            message='使用桌面上的「月泊星河 · 微闪」启动。已安装反重力时，它会一同打开。\\n\\n在开始菜单打开「设置与试播」更换语言和主题。'
        ctrl('Info','Text',19,63,318,65,message.replace('\\n','  '))
        ctrl('Rule','Line',0,134,362,1,'')
        if first:
            ctrl('Back','PushButton',187,146,73,23,first,'OK')
            events.append((name,'Back','EndDialog','Exit','1',1))
        ctrl('OK','PushButton',268,146,74,23,second,'Back' if first else 'OK')
        events.append((name,'OK','EndDialog','Return','1',1))
    table('Dialog','Dialog:s72 HCentering:i2 VCentering:i2 Width:i2 Height:i2 Attributes:I4 Title:L128 Control_First:s50 Control_Default:S50 Control_Cancel:S50','Dialog',dialogs)
    table('Control','Dialog_:s72 Control:s50 Type:s20 X:i2 Y:i2 Width:i2 Height:i2 Attributes:I4 Property:S50 Text:L0 Control_Next:S50 Help:L50','Dialog_ Control',controls)
    table('ControlEvent','Dialog_:s72 Control_:s50 Event:s50 Argument:s255 Condition:S255 Ordering:I2','Dialog_ Control_ Event Argument Condition',events)
    print('PASS tables',len(files),'files',guid(product),flush=True)
    if full:stream(cabinet(cabinet_order))
    db.Commit()
    (tmp/'files.txt').write_text('\n'.join(k+' '+rel for (k,f),rel in zip(cabinet_order,files)),'utf8')
    (tmp/'msi-guid.txt').write_text(guid(product),'ascii')
    return tmp/'setup.msi',destination
if __name__=='__main__':
    files=collect()
    first,last=create(files)
    del db
    first.rename(last)
    print('PASS',last.name,last.stat().st_size,sha(last),flush=True)
