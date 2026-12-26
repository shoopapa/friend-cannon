#!/usr/bin/env python3
# lock.py shared|alone <command...>  Tests and builds share this Mac; a benchmark waits for them and then runs alone.
import fcntl,os,subprocess,sys,tempfile
d=os.path.join(tempfile.gettempdir(),'goofy-locks');os.makedirs(d,exist_ok=True)
gate=open(d+'/gate','w');main=open(d+'/main','w');alone=sys.argv[1]=='alone'
fcntl.flock(gate,fcntl.LOCK_EX);fcntl.flock(main,fcntl.LOCK_EX if alone else fcntl.LOCK_SH)
if not alone:fcntl.flock(gate,fcntl.LOCK_UN)
sys.exit(subprocess.call(sys.argv[2:],close_fds=True))
