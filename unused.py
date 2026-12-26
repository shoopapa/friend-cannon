#!/usr/bin/env python3
# Lists fetched art whose name appears nowhere in the code (so it only makes the download bigger). Names built from pieces ("Male_Adult_" + i) are NOT understood: check before deleting. Delete the folder AND its .meta.
import os,glob
src=''.join(open(f,errors='ignore').read() for f in glob.glob('Assets/**/*.cs',recursive=True));tot=0
for d in sorted(glob.glob('Assets/Resources/Art/*/*')+glob.glob('Assets/Resources/Sfx/*')):
    if d.endswith('.meta'):continue
    n=os.path.basename(d).rsplit('.',1)[0] if os.path.isfile(d) else os.path.basename(d)
    if n in src:continue
    s=sum(os.path.getsize(p+'/'+f) for p,_,fs in os.walk(d) for f in fs) if os.path.isdir(d) else os.path.getsize(d);tot+=s;print(f'{s/1e6:7.1f} MB  {d}')
print(f'{tot/1e6:7.1f} MB source in total')
