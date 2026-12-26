"""Build a verified delta ZIP from complete release manifests; no game mutation."""
import argparse,hashlib,json,re,shutil,zipfile
from pathlib import Path
from prepare_release import read,digest,safe

def main():
    ap=argparse.ArgumentParser();ap.add_argument('--base',required=True,type=Path);ap.add_argument('--release',required=True,type=Path);args=ap.parse_args()
    base=args.base.resolve();out=args.release.resolve();report=read(out/'release-report.json');version=report['version']
    full=out/('Dazhuzha-v'+version);manifest=read(full/'package-files.json');previous=read(base/'package-files.json')
    baseline=previous['releaseVersion']
    if not re.fullmatch(r'[0-9]+(?:\.[0-9]+){2}(?:-[A-Za-z0-9.-]+)?',baseline) or baseline==version:
        raise ValueError('Expected a distinct release version for the base package.')
    if previous['brand']!=manifest['brand'] or previous['schemaVersion']!=manifest['schemaVersion'] or previous.get('updatePackage'):
        raise ValueError('Use a full package of the same brand and schema as the baseline.')
    if len({e['target'].lower() for e in previous['files']})!=len(previous['files']):
        raise ValueError('Duplicated target in baseline manifest.')
    if len({e['target'].lower() for e in manifest['files']})!=len(manifest['files']):
        raise ValueError('Duplicated target in new manifest.')
    old={x['target']:x for x in previous['files']};name='Dazhuzha-v'+version+'-Update-from-v'+baseline;stage=out/name
    if stage.exists():raise ValueError('Use a fresh update output; existing package preserved.')
    stage.mkdir();selected=set();changed=[];retained=[]
    for entry in manifest['files']:
        prior=old.get(entry['target']);src=safe(full,entry['source']);assert digest(src)==entry['sha256']
        if prior and prior['sha256']==entry['sha256']:
            assert digest(safe(base,prior['source']))==entry['sha256'];retained.append(entry['target']);continue
        dst=safe(stage,entry['source']);dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dst);selected.add(entry['source']);changed.append(entry)
    tracked={x['source'] for x in manifest['files']}
    for src in full.rglob('*'):
        if not src.is_file():continue
        rel=src.relative_to(full).as_posix()
        if rel in tracked or rel=='package-files.json':continue
        assert src.name not in ('installation.json','settings.json','安装结果.json'),'Private installation state must not enter archive.'
        dst=safe(stage,rel);dst.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(src,dst)
    (stage/'Configurator').mkdir(exist_ok=True)
    manifest.update(updatePackage=True,baseReleaseVersion=previous['releaseVersion'])
    (stage/'package-files.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n','utf-8')
    assert all(e['source'] in selected or e['target'] in retained for e in manifest['files'])
    dest=out/(name+'.zip')
    with zipfile.ZipFile(dest,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=1) as z:
        for src in sorted(stage.rglob('*')):
            if src.is_file():z.write(src,name+'/'+src.relative_to(stage).as_posix(),compress_type=zipfile.ZIP_STORED if src.suffix in ('.png','.webp') else zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(dest) as z:
        assert z.testzip() is None
        for info in z.infolist():
            rel=info.filename[len(name)+1:]
            with z.open(info) as f:assert hashlib.file_digest(f,'sha256').hexdigest()==digest(safe(stage,rel))
    record={'file':dest.name,'bytes':dest.stat().st_size,'sha256':digest(dest),'changedPayloadFiles':len(changed),'requiredUnchangedFiles':len(retained),'baseReleaseVersion':previous['releaseVersion'],'crcAndEveryFileSha256Verified':True}
    report['updateArchive']=record;(out/'release-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n','utf-8')
    with (out/'SHA256SUMS.txt').open('a',encoding='utf-8') as f:f.write(record['sha256']+'  '+dest.name+'\n')
    print(json.dumps(record,ensure_ascii=False),flush=True)

if __name__=='__main__':main()
