"""Publish only summaries. Never put logs, account IDs, mod lists or save files in Git."""
import argparse
import hashlib
import json
import re
from pathlib import Path
from oni_log import validate
from oni_profile import sha, DRIVER, CANDIDATE, EXP, OPTIONAL

ROOT = Path(__file__).resolve().parents[2]
CASES = {
    'oni-clean': ('oni','menu',False,False),
    'oni-all': ('oni','menu',True,False),
    'oni-new': ('oni','new',False,False),
    'oni-full-load': ('oni','load',True,True),
    'moono-all-mods': ('moono','menu',True,True),
}


def require(ok, what):
    if not ok:
        raise ValueError('Runtime check failed: '+what)


def source_hash():
    digest=hashlib.sha256()
    for folder,suffix in [('src','*.cs'),('mod','*.yaml')]:
        for f in sorted((ROOT/folder).rglob(suffix), key=lambda p:p.as_posix()):
            digest.update(f.relative_to(ROOT).as_posix().encode()+b'\0')
            digest.update(f.read_bytes().replace(b'\r\n',b'\n')+b'\0')
    return digest.hexdigest()


def collect(results, version):
    dll=sha(ROOT/'build/PuddingSlimes/PuddingSlimes.dll')
    summary={}
    comparison=None
    for name,(engine,mode,all_dlc,with_mods) in CASES.items():
        d=results/name
        data=json.loads((d/'result.json').read_text(encoding='utf8'))
        text=(d/'Player.log').read_text(encoding='utf-8-sig',errors='replace')
        mods=data['companions']
        active={EXP,*OPTIONAL} if all_dlc else {EXP}
        require(set(data['dlc'])==active and data['dll']==dll and data['version']==version,name)
        require(data['engine']==engine and data['mode']==mode and data['source']==CANDIDATE,name)
        require(data['outcome']=='stable' and not data['problems'] and data['exitCode']==0,name)
        require((d/'backup/restored').is_file(),name+' settings')
        require(not validate(text,version,CANDIDATE,active,mode,engine,mods),name+' log')
        companions=[m for m in mods if m!=DRIVER]
        require((DRIVER in mods)==(mode!='menu') and bool(companions)==with_mods,name+' profile')
        if with_mods:
            require(comparison is None or comparison==companions,name+' changed mod list')
            comparison=companions
        summary[name]={'passed':True,'extraMods':len(companions),'exit':0,'logSha256':sha(d/'Player.log')}
    return {'version':version,'sourceSha256':source_hash(),'dllSha256':dll,'checks':summary}


def verify(doc,version):
    require(doc['version']==version and doc['sourceSha256']==source_hash(),'version or source mismatch')
    require(re.fullmatch('[0-9a-f]{64}',doc['dllSha256']),'missing DLL digest')
    checks=doc['checks']
    require(checks.keys()==CASES.keys(),'matrix incomplete')
    for name,(_,_,_,others) in CASES.items():
        row=checks[name]
        require(row['passed'] is True and row['exit']==0 and re.fullmatch('[0-9a-f]{64}',row['logSha256']),name)
        require(row['extraMods']>0 if others else row['extraMods']==0,name+' coverage')
    require(len({c['logSha256'] for c in checks.values()})==len(CASES),'duplicate logs')
    require(checks['moono-all-mods']['extraMods']==checks['oni-full-load']['extraMods'],'coverage differs')


if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('--results',type=Path)
    p.add_argument('--tag')
    args=p.parse_args()
    ver=re.search(r'(?m)^version:\s*(\S+)',(ROOT/'mod/mod_info.yaml').read_text(encoding='utf-8-sig'))[1]
    if args.tag:
        require(args.tag=='v'+ver,'tag mismatch')
    out=ROOT/'docs/releases'/('v'+ver)/'runtime.json'
    if args.results:
        report=collect(args.results,ver)
        verify(report,ver)
        out.parent.mkdir(parents=True,exist_ok=True)
        out.write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
    else:
        verify(json.loads(out.read_text(encoding='utf8')),ver)
    print('Verified local runtime evidence for '+ver+' / '+', '.join(CASES))
