#!/usr/bin/env python3
"""Minimal .NET metadata reader: lists types, methods and IL body sizes.
Usage: dotnet_map.py <assembly.dll> [out.tsv]"""
import struct, sys

def u16(b, o): return struct.unpack_from('<H', b, o)[0]
def u32(b, o): return struct.unpack_from('<I', b, o)[0]

class Asm:
    def __init__(self, path):
        self.b = b = open(path, 'rb').read()
        pe = u32(b, 0x3c)
        nsec = u16(b, pe + 6)
        optsz = u16(b, pe + 20)
        opt = pe + 24
        magic = u16(b, opt)
        ddir = opt + (96 if magic == 0x10b else 112)
        self.secs = []
        so = opt + optsz
        for i in range(nsec):
            o = so + 40 * i
            vsize, va, rsize, rptr = struct.unpack_from('<IIII', b, o + 8)
            self.secs.append((va, max(vsize, rsize), rptr))
        cli_rva = u32(b, ddir + 14 * 8)
        cli = self.off(cli_rva)
        md = self.off(u32(b, cli + 8))
        vlen = u32(b, md + 12)
        p = md + 16 + vlen + 2
        nstreams = u16(b, p); p += 2
        self.streams = {}
        for _ in range(nstreams):
            so_, sz = struct.unpack_from('<II', b, p); p += 8
            e = b.index(b'\0', p)
            name = b[p:e].decode()
            p = (e + 4) & ~3
            self.streams[name] = (md + so_, sz)
        self.parse_tables()

    def off(self, rva):
        for va, sz, raw in self.secs:
            if va <= rva < va + sz:
                return rva - va + raw
        raise ValueError(hex(rva))

    def s(self, idx):
        base, _ = self.streams['#Strings']
        e = self.b.index(b'\0', base + idx)
        return self.b[base + idx:e].decode('utf-8', 'replace')

    def parse_tables(self):
        b = self.b
        t, _ = self.streams.get('#~') or self.streams['#-']
        hs = b[t + 6]
        self.sidx = 4 if hs & 1 else 2
        self.gidx = 4 if hs & 2 else 2
        self.bidx = 4 if hs & 4 else 2
        valid = struct.unpack_from('<Q', b, t + 8)[0]
        p = t + 24
        self.rows = [0] * 64
        for i in range(64):
            if valid >> i & 1:
                self.rows[i] = u32(b, p); p += 4
        self.tstart = p

    def idx(self, table):
        return 4 if self.rows[table] > 0xFFFF else 2

    def coded(self, bits, tables):
        m = max(self.rows[x] for x in tables)
        return 4 if m >= (1 << (16 - bits)) else 2

    def read(self, sz, o):
        return u32(self.b, o) if sz == 4 else u16(self.b, o)

    def run(self):
        S, G, B = self.sidx, self.gidx, self.bidx
        tdor = self.coded(2, [2, 1, 27])
        rscope = self.coded(2, [0, 26, 35, 1])
        # row sizes for tables 0..6
        sz = {
            0: 2 + S + 3 * G,
            1: rscope + 2 * S,
            2: 4 + 2 * S + tdor + self.idx(4) + self.idx(6),
            3: self.idx(4),
            4: 2 + S + B,
            5: self.idx(6),
            6: 4 + 2 + 2 + S + B + self.idx(8),
        }
        off = {}
        p = self.tstart
        for i in range(7):
            off[i] = p
            p += sz[i] * self.rows[i]
        # TypeRef names for base classes
        def typeref(i):
            o = off[1] + (i - 1) * sz[1] + rscope
            ns = self.s(self.read(S, o + S)); n = self.s(self.read(S, o))
            return (ns + '.' if ns else '') + n
        types = []
        for i in range(self.rows[2]):
            o = off[2] + i * sz[2]
            flags = u32(self.b, o); o += 4
            name = self.s(self.read(S, o)); o += S
            ns = self.s(self.read(S, o)); o += S
            ext = self.read(tdor, o); o += tdor
            o += self.idx(4)
            mlist = self.read(self.idx(6), o)
            tag, ix = ext & 3, ext >> 2
            base = typeref(ix) if tag == 1 and ix else ('' if ix == 0 else f'td#{ix}')
            types.append([ns, name, base, mlist])
        out = []
        nm = self.rows[6]
        for ti, (ns, name, base, ml) in enumerate(types):
            end = types[ti + 1][3] if ti + 1 < len(types) else nm + 1
            for mi in range(ml, end):
                o = off[6] + (mi - 1) * sz[6]
                rva = u32(self.b, o)
                mname = self.s(self.read(S, o + 8))
                size = 0
                if rva:
                    h = self.off(rva)
                    f = self.b[h]
                    if f & 3 == 2: size = f >> 2
                    else: size = u32(self.b, h + 4)
                out.append((ns, name, base, mname, size))
        return types, out

if __name__ == '__main__':
    a = Asm(sys.argv[1])
    types, methods = a.run()
    dst = open(sys.argv[2], 'w') if len(sys.argv) > 2 else sys.stdout
    dst.write('namespace\ttype\tbase\tmethod\til_bytes\n')
    for r in methods:
        dst.write('\t'.join(map(str, r)) + '\n')
    print(f'{sys.argv[1]}: {len(types)} types, {len(methods)} methods', file=sys.stderr)
