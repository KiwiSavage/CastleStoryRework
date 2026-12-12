#!/usr/bin/env python3
"""Locate a method's IL body in a .NET assembly and dump it / search byte patterns.
Usage: il_find.py <dll> <TypeName> <MethodName>"""
import sys, struct
sys.path.insert(0, __file__.rsplit('/', 1)[0])
from dotnet_map import Asm, u32, u16

def bodies(a, tname, mname):
    S = a.sidx
    tdor = a.coded(2, [2, 1, 27]); rscope = a.coded(2, [0, 26, 35, 1])
    sz = {0: 2+S+3*a.gidx, 1: rscope+2*S, 2: 4+2*S+tdor+a.idx(4)+a.idx(6),
          3: a.idx(4), 4: 2+S+a.bidx, 5: a.idx(6), 6: 4+2+2+S+a.bidx+a.idx(8)}
    off = {}; p = a.tstart
    for i in range(7):
        off[i] = p; p += sz[i]*a.rows[i]
    types = []
    for i in range(a.rows[2]):
        o = off[2]+i*sz[2]
        name = a.s(a.read(S, o+4))
        ml = a.read(a.idx(6), o+4+2*S+tdor+a.idx(4))
        types.append((name, ml))
    res = []
    for ti, (name, ml) in enumerate(types):
        if name != tname: continue
        end = types[ti+1][1] if ti+1 < len(types) else a.rows[6]+1
        for mi in range(ml, end):
            o = off[6]+(mi-1)*sz[6]
            rva = u32(a.b, o); n = a.s(a.read(S, o+8))
            if n == mname and rva:
                h = a.off(rva); f = a.b[h]
                if f & 3 == 2: code, size = h+1, f >> 2
                else: code, size = h+(a.b[h+1] >> 4)*4, u32(a.b, h+4)
                res.append((mi, code, size))
    return res

if __name__ == '__main__':
    a = Asm(sys.argv[1])
    for mi, code, size in bodies(a, sys.argv[2], sys.argv[3]):
        print(f'method#{mi} code@0x{code:x} size={size}')
        print(a.b[code:code+size].hex(' '))
