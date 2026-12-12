#!/usr/bin/env python3
"""Find which methods call a given external method name (MemberRef) in an assembly.
Usage: find_calls.py <dll> <name> [<name>...]"""
import sys, struct
sys.path.insert(0, __file__.rsplit('/',1)[0])
from dotnet_map import Asm, u32
a=Asm(sys.argv[1]); names=set(sys.argv[2:])
S=a.sidx; B=a.bidx
tdor=a.coded(2,[2,1,27]); rscope=a.coded(2,[0,26,35,1]); mrp=a.coded(3,[2,1,26,6,27])
sz={0:2+S+3*a.gidx,1:rscope+2*S,2:4+2*S+tdor+a.idx(4)+a.idx(6),3:a.idx(4),4:2+S+B,5:a.idx(6),
    6:4+2+2+S+B+a.idx(8),7:a.idx(8),8:2+2+S,9:a.idx(2)+tdor,10:mrp+S+B}
off={};p=a.tstart
for i in range(11): off[i]=p; p+=sz[i]*a.rows[i]
targets={}
for r in range(a.rows[10]):
    o=off[10]+r*sz[10]; n=a.s(a.read(S,o+mrp))
    if n in names: targets[0x0A000000|(r+1)]=n
print('memberrefs:',{hex(k):v for k,v in targets.items()})
types=[]
for i in range(a.rows[2]):
    o=off[2]+i*sz[2]; types.append((a.s(a.read(S,o+4+S)), a.s(a.read(S,o+4)), a.read(a.idx(6),o+4+2*S+tdor+a.idx(4))))
def owner(mi):
    best=None
    for ns,n,ml in types:
        if ml<=mi: best=(ns,n)
        else: break
    return best
for mi in range(1,a.rows[6]+1):
    o=off[6]+(mi-1)*sz[6]; rva=u32(a.b,o)
    if not rva: continue
    h=a.off(rva); f=a.b[h]
    code,size=(h+1,f>>2) if f&3==2 else (h+(a.b[h+1]>>4)*4,u32(a.b,h+4))
    body=a.b[code:code+size]
    for tok,n in targets.items():
        pat=bytes([0x28])+struct.pack('<I',tok)
        pat2=bytes([0x6F])+struct.pack('<I',tok)
        if pat in body or pat2 in body:
            ns,tn=owner(mi); print(f'{n} <- {ns}.{tn}::{a.s(a.read(S,o+8))}')
