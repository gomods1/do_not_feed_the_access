"""Check mod strings and look up terminology in an indexed, private copy of the game."""
import argparse
from collections import Counter
import json
from pathlib import Path
import random
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
LANGS = ('en', 'es', 'ru', 'ch', 'ge', 'ko')
FIELDS = re.compile(r'\{\d+(?::[^{}]+)?\}')
CJK = re.compile('[\u3400-\u9fff]')
HANGUL = re.compile('[\uac00-\ud7af]')
CYRILLIC = re.compile('[\u0400-\u04ff]')
SOURCE = ROOT/'src/Locale'
GUIDES = {'en':'README.txt','es':'README.es.txt','ru':'README.ru.txt',
          'ch':'README.zh-CN.txt','ge':'README.de.txt','ko':'README.ko.txt'}


def guide_problems(folder=ROOT/'docs/player'):
    """Every guide names the same files, commands and keys."""
    for lang in LANGS:
        path = folder / GUIDES[lang]
        if not path.is_file():
            yield f'Missing player guide {path.name}'
            continue
        text = path.read_text('utf-8-sig')
        for token in ('4480036','64','.NET Framework 4.8','Steam','1.0.6.10','dnftm.exe',
                      'F1','F2','F3','F4','F10','Escape','+Tab','+C','+R','+T','+H','+M',
                      'DoNotFeedTheMonkeysAccessibilityInstaller.exe','--cli','Browse','Install','Uninstall',
                      'DoNotFeedTheAccess\\Setup','.\\Prepare.exe uninstall','DoNotFeedTheAccess\\Original',
                      'Prism','access.log','bridge.log','preferences.txt','NOTICE',
                      'miniaudio','LICENSE-Cecil.txt'):
            if token not in text:
                yield f'{path.name} missing {token}'
        script = {'ru':CYRILLIC,'ko':HANGUL,'ch':CJK}.get(lang)
        if script and not script.search(text):
            yield f'{path.name} missing language script'
        if re.search(r'[\ufffd\u200b\ufeff]|[A-Za-z]:[\\/]Users[\\/]|\.work[\\/]',text,re.I):
            yield f'{path.name} unexpected character or private path'


def glossary(pattern, limit):
    """Only print matches. Never write game strings to source or a bundle."""
    game = {}
    for lang in LANGS:
        files = list((ROOT/'.work/data/text').glob('*-' + lang + '.txt'))
        if not files:
            raise ValueError('Run the private game indexer first')
        game[lang] = json.loads(max(files, key=lambda f:f.stat().st_size).read_text('utf-8-sig'))
    query = re.compile(pattern, re.I)
    count = 0
    print('key', *LANGS, sep=' | ')
    for group, section in game['en'].items():
        if not isinstance(section,dict):
            continue
        for key in section:
            words = [str(d.get(group,{}).get(key,'')) if isinstance(d.get(group),dict) else '' for d in game.values()]
            if query.search(group+'.'+key) or any(query.search(v) for v in words):
                print(group+'.'+key, *[s.replace('\n',' ')[:130] for s in words],sep=' | ')
                count += 1
                if count >= limit:
                    return


def translations():
    for path in sorted(SOURCE.glob('*.txt')):
        for num,line in enumerate(path.read_text(encoding='utf-8-sig').splitlines(),1):
            if line and not line.startswith('#'):
                yield f'{path.name}:{num}',line.split('|')


def problems(key, lang, base, value):
    if not value.strip() or value != value.strip():
        yield 'blank or untrimmed text'
    if any(ord(c)<32 or c in '\ufeff\ufffd\u200b' for c in value):
        yield 'encoding or whitespace'
    if Counter(FIELDS.findall(base))!=Counter(FIELDS.findall(value)):
        yield 'placeholder mismatch'
    if re.search(r'[{}]',FIELDS.sub('',value)):
        yield 'unresolved braces'
    if lang not in ('ch',) and CJK.search(value) or lang!='ko' and HANGUL.search(value) or lang!='ru' and CYRILLIC.search(value):
        yield 'unexpected script'
    if lang!='en' and value.casefold()==base.casefold() and len(value)>=12 and re.search(r'[A-Za-z]{3,}\s+[A-Za-z]{3,}',value):
        yield 'possible untranslated English'
    if lang in ('ru','ko','ch') and len(base)>=25 and not {'ru':CYRILLIC,'ko':HANGUL,'ch':CJK}[lang].search(value):
        yield 'missing language script'


def requested():
    required=set()
    for path in (ROOT/'src/Mod').rglob('*.cs'):
        code=path.read_text(encoding='utf-8-sig')
        required.update(re.findall(r'\b(?:L|Words\.Get|Toggle\(v,)\s*\(?\s*"([^"]+)"\s*(?=[,)])',code))
        required.update(re.findall(r'\.Help\s*=\s*"([^"]+)"\s*;',code))
        required.update(re.findall(r'"(help[A-Z]\w+)"',code))
    for line in (ROOT/'src/Actions.tsv').read_text(encoding='utf-8-sig').splitlines():
        if line and not line.startswith('#'):
            required.add(line.split('\t')[3])
    return required


def audit(partial=False,sample=0):
    data={}
    errors=[] if partial else list(guide_problems())
    missing=Counter()
    for location, row in translations():
        key,*cols=row
        # Some illustration lookup names intentionally end with spaces.
        if key in data or not key.strip() or (key.strip()!=key and not key.startswith('image.')):
            errors.append(f'{location} invalid or duplicate key {key}')
        if len(cols)>len(LANGS):
            errors.append(f'{location} unexpected column')
        data[key]=cols
        for i,lang in enumerate(LANGS):
            if i>=len(cols) or not cols[i]:
                missing[lang]+=1
                if not partial or i<2:
                    errors.append(f'{location} {key} {lang} missing')
                continue
            for error in problems(key,lang,cols[0],cols[i]):
                errors.append(f'{location} {key} {lang} {error}')
    for key in sorted(requested()-data.keys()):
        errors.append(f'Code requests missing key {key}')
    print(f'{len(data)} keys. '+', '.join(f'{lang} {len(data)-missing[lang]}' for lang in LANGS))
    if sample:
        rng=random.Random(658850)
        for i,lang in enumerate(LANGS):
            choices=[(k,v[i]) for k,v in data.items() if len(v)>i]
            for key,word in rng.sample(choices,min(len(choices),sample)):
                print(lang,key,word)
    if errors:
        print('\n'.join(errors[:35]))
        raise ValueError(f'{len(errors)} localization problems')


if __name__=='__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('--terms',help='regular expression to look up in the local game')
    args.add_argument('--limit',type=int,default=10)
    args.add_argument('--partial',action='store_true',help='report work in progress without accepting it for release')
    args.add_argument('--sample',type=int,default=0)
    opts=args.parse_args()
    try:
        if opts.terms:
            glossary(opts.terms,opts.limit)
        else:
            audit(opts.partial,opts.sample)
    except ValueError as exc:
        sys.exit(str(exc))
