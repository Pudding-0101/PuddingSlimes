"""Run only on an idle, interactive Windows test machine with Steam already online."""
from pathlib import Path
import argparse
import contextlib
import json
import os
import re
import shutil
import subprocess
import time

from oni_profile import CANDIDATE, DRIVER, WORKSHOP, EXP, OPTIONAL, ensure_idle, profile_config, sha
from oni_log import validate, failures


@contextlib.contextmanager
def transient(folder, source):
    if folder.exists() or folder.is_symlink():
        raise FileExistsError(folder)
    if folder.parent.resolve() != folder.resolve().parent:
        raise ValueError('Unexpected test folder')
    try:
        shutil.copytree(source, folder)
        yield
    finally:
        ensure_idle()
        if folder.is_dir() and not folder.is_symlink() and folder.name in (DRIVER, CANDIDATE):
            shutil.rmtree(folder)


@contextlib.contextmanager
def world_files(profile, job):
    # WorldGenScreen replaces the previous generator cache even before embarking.
    files = list(profile.glob('WorldGen*'))
    if any(not p.is_file() or p.is_symlink() for p in files):
        raise ValueError('Unexpected world cache entry')
    saved = job/'world-cache'
    saved.mkdir()
    for p in files:
        shutil.copy2(p, saved/p.name)
    try:
        yield
    finally:
        ensure_idle()
        for p in profile.glob('WorldGen*'):
            if p.is_file() and not p.is_symlink() and not (saved/p.name).exists():
                shutil.move(p,job/p.name)
        for p in saved.iterdir():
            shutil.copy2(p, profile/p.name)


def monitor(process, logfile, mode, timeout):
    marker = '-- MAIN MENU --' if mode=='menu' else '[SlimeCI] PASS '+mode
    deadline=time.monotonic()+timeout
    reached=None
    outcome='timeout'
    while time.monotonic() < deadline:
        if process.poll() is not None:
            return 'early-exit'
        if logfile.is_file():
            text=logfile.read_text(encoding='utf-8-sig',errors='replace')
            if failures(text):
                return 'errors'
            if marker in text:
                reached = reached or time.monotonic()
                if time.monotonic()-reached >= 12:
                    return 'stable'
        time.sleep(1)
    return outcome


def close(process):
    if process.poll() is not None:
        return process.returncode
    # Only the process we started. No /F or image-name kill.
    subprocess.run(['taskkill.exe','/PID',str(process.pid)],capture_output=True)
    return process.wait(timeout=240)


def execute(opts):
    profile,game,job=opts.profile.resolve(),opts.game.resolve(),opts.out.resolve()
    ensure_idle()
    job.mkdir(parents=True,exist_ok=False)
    log=job/'Player.log'
    mode=opts.mode
    target=WORKSHOP if opts.workshop else CANDIDATE
    source=profile/'mods'/'Steam'/WORKSHOP if opts.workshop else opts.package.resolve()
    version=re.search(r'(?m)^version:\s*(\S+)',(source/'mod_info.yaml').read_text(encoding='utf-8-sig'))[1]
    digest=sha(source/'PuddingSlimes.dll')
    active={EXP}
    if opts.all_dlc:
        active.update(OPTIONAL)
    extras=list(opts.extra)
    env=dict(os.environ,SteamAppId='457140',SteamGameId='457140',SLIME_CI_MODE=mode)
    exe=game/'OxygenNotIncluded.exe'
    args=[str(exe),'-logFile',str(log),'-screen-fullscreen','0','-screen-width','1024','-screen-height','768']
    if opts.moono:
        if mode!='menu':
            raise ValueError('Moono is tested independently at the main menu')
        args=[str(opts.moono.resolve()),'--game',str(game),'--log',str(log),
              '--no-focus','--max-frame-rate','60','--frames','3000']
    if mode=='load':
        copy=job/'SlimeCI-copy.sav'
        shutil.copyfile(opts.save,copy)
        env['SLIME_CI_FIXTURE']=str(copy)
    with contextlib.ExitStack() as stack:
        if mode!='menu':
            stack.enter_context(world_files(profile,job))
            stack.enter_context(transient(profile/'mods'/'local'/DRIVER,opts.driver.resolve()))
            extras.append(DRIVER)
        if target==CANDIDATE:
            stack.enter_context(transient(profile/'mods'/'local'/CANDIDATE,source))
        stack.enter_context(profile_config(profile,job/'backup',target,active,extras))
        si=subprocess.STARTUPINFO()
        si.dwFlags |= subprocess.STARTF_USESHOWWINDOW
        si.wShowWindow=0
        process=subprocess.Popen(args,cwd=game,env=env,startupinfo=si)
        print('Starting',job.name,version,process.pid,flush=True)
        (job/'pid').write_text(str(process.pid))
        try:
            outcome=monitor(process,log,mode,opts.timeout)
        finally:
            if opts.moono:
                # Wait for Moono's frame budget, including its log watcher.
                code=process.wait(timeout=opts.timeout)
            else:
                code=close(process)
        text=log.read_text(encoding='utf-8-sig',errors='replace') if log.exists() else ''
        engine='moono' if opts.moono else 'oni'
        problems=validate(text,version,target,active,mode,engine,extras)
        if outcome!='stable':
            problems.append(outcome)
        if code!=0:
            problems.append('abnormal-exit')
        if sha(source/'PuddingSlimes.dll')!=digest:
            problems.append('package-changed')
    summary=dict(case=job.name,engine=engine,mode=mode,version=version,dll=digest,
                 dlc=sorted(active),source=target,companions=extras,outcome=outcome,
                 exitCode=code,problems=problems)
    (job/'result.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
    print(job.name, outcome, problems, "exit", code)
    return int(bool(problems))


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    for name in ['profile','game','out']:
        p.add_argument('--'+name,type=Path,required=True)
    choice=p.add_mutually_exclusive_group(required=True)
    choice.add_argument('--workshop',action='store_true')
    choice.add_argument('--package',type=Path)
    p.add_argument('--mode',choices=['menu','load','new'],default='menu')
    p.add_argument('--extra',nargs='*',default=[])
    p.add_argument('--moono',type=Path)
    p.add_argument('--driver',type=Path)
    p.add_argument('--save',type=Path)
    p.add_argument('--timeout',type=int,default=300)
    p.add_argument('--all-dlc',action='store_true')
    opts=p.parse_args()
    if opts.mode=='load' and not opts.save or opts.mode!='menu' and not opts.driver:
        p.error('Missing fixture or driver')
    raise SystemExit(execute(opts))
