import json,sys
d=json.load(open(sys.argv[1],encoding='utf-8'))
for n in d['nodes']:
    if n['path'].endswith(sys.argv[2]) or (len(sys.argv)>3 and sys.argv[2] in n['path']):
        print(n['path'], n['active'], json.dumps(n['rt']))
        for c in n['c']:
            print('   ', json.dumps(c,ensure_ascii=False)[:6000])
