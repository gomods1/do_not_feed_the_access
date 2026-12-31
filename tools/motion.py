"""Resolve human-reviewed pose numbers into runtime keys, without shipping Unity art."""
from pathlib import Path
import collections, json, re, sys, argparse
base=Path(__file__).resolve().parents[1]
src=base/'src'
parser=argparse.ArgumentParser()
mode=parser.add_mutually_exclusive_group()
mode.add_argument('--check',action='store_true',help='resolve private pose references and compare the compiled table')
mode.add_argument('--check-compiled',action='store_true',help='check the public table and translations without game assets')
args=parser.parse_args()
db=base/'.work/data/motion'
authored=base/'docs/action-index.tsv'
records=collections.OrderedDict()
keys=set()
priorities={}
def poses(file):
    return {int(parts[0]):[tuple(s.rsplit(' ',1)) for s in parts[1:]]
        for line in file.read_text(encoding='utf-8-sig').splitlines() if (parts:=line.split('\t'))}
def ids(s):
    for item in s.split(','):
        seq=list(map(int,item.split('-')))
        yield from range(seq[0],seq[-1]+1)
for record in authored.read_text(encoding='utf-8-sig').splitlines():
    if not record or record.startswith('#'):continue
    scene,tag,rank,values=record.split('\t')
    key='action.'+scene+'.'+tag
    assert rank in '0123' and key not in keys,(scene,tag)
    keys.add(key)
    priorities[key]=(scene,rank)
    if args.check_compiled:continue
    refs=poses(db/(scene+'.tsv'))
    actors=json.loads((db/(scene+'.json')).read_text(encoding='utf-8'))
    for spec in values.split(';'):
        spec,_,sprite=spec.partition('=')
        nums,_,filter_=spec.partition(':')
        resolved=set()
        for i in ids(nums):
            for actor,clip in refs[i]:
                if filter_ and not re.fullmatch(filter_,actor+' '+clip):continue
                assert clip in actors[actor],(actor,clip)
                resolved.add((scene,actor,'#'+sprite if sprite else clip))
        if not resolved:raise ValueError((scene,tag,spec))
        for ref in sorted(resolved):
            assert ref not in records or records[ref][0]==key,(ref,key,records.get(ref))
            records[ref]=(key,rank)
def check(path,expected):
    if args.check:assert path.read_text(encoding='utf-8-sig').rstrip()==expected.rstrip(),path
    else:path.write_text(expected,encoding='utf-8',newline='\n')
if args.check_compiled:
    for row in (src/'Actions.tsv').read_text(encoding='utf-8-sig').splitlines():
        if not row or row.startswith('#'):continue
        scene,actor,clip,key,rank=row.split('\t')
        ref=(scene,actor,clip)
        if not actor or not clip or ref in records or priorities.get(key)!=(scene,rank):
            raise ValueError(f'Bad or duplicate action entry {row}')
        records[ref]=(key,rank)
    unused=keys-{v[0] for v in records.values()}
    if unused:raise ValueError(f'Unused actions {sorted(unused)}')
else:
    out='# feed\ttransform\tclip (. is fallback)\ttext key\tpriority\n'
    out+=''.join('\t'.join(ref+v)+'\n' for ref,v in records.items())
    check(src/'Actions.tsv',out)
found=set()
for f in (src/'Locale').glob('motion*.txt'):
    for row in f.read_text(encoding='utf-8-sig').splitlines():
        if not row or row[0]=='#':continue
        k=row.split('|')[0]
        if k in found:raise ValueError('repeat '+k)
        found.add(k)
if found!=keys:raise ValueError((keys-found,found-keys))
print(len(keys),'action descriptions across',len(set(k[0] for k in records)),'feeds,',len(records),'tracks')
