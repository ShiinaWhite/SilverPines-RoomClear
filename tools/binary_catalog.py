"""Strict, read-only decoder for the shipped Addressables binary v2 key/location subset.
Layout verified against Unity package 2.7.6 ContentCatalogData/BinaryStorageBuffer.
Unknown key types are skipped; no heuristic string proximity associations.
"""
import struct, functools
class BinaryCatalog:
    def __init__(self,data):
        self.data=data
        magic,version,keys=struct.unpack_from('<III',data)
        if magic!=0x0de38942 or version!=2: raise ValueError('Unknown binary catalog')
        size=self.uint(keys-4)
        if size%8 or keys+size>len(data): raise ValueError('Invalid key table')
        self.keys={}
        for off in range(keys,keys+size,8):
            keyptr,locations=struct.unpack_from('<II',data,off)
            typeptr,valueptr=struct.unpack_from('<II',data,keyptr)
            _,classname=struct.unpack_from('<II',data,typeptr)
            if self.string(classname,'.')!='System.String': continue
            sid,sep=struct.unpack_from('<IH',data,valueptr)
            key=self.string(sid,chr(sep) if sep else '')
            self.keys[key]=self.array(locations)
    def uint(self,offset):
        if offset<0 or offset+4>len(self.data): raise ValueError('Catalog offset out of range')
        return struct.unpack_from('<I',self.data,offset)[0]
    def array(self,offset):
        if offset==0xffffffff: return []
        size=self.uint(offset-4)
        if size%4 or offset+size>len(self.data): raise ValueError('Invalid catalog array')
        return list(struct.unpack_from('<'+'I'*(size//4),self.data,offset))
    @functools.lru_cache(maxsize=100000)
    def string(self,offset,sep=''):
        if offset==0xffffffff: return ''
        if sep and offset&0x40000000:
            chunks=[]; seen=set()
            while offset!=0xffffffff:
                if offset in seen: raise ValueError('Catalog string cycle')
                seen.add(offset)
                sid,offset=struct.unpack_from('<II',self.data,offset&0x3fffffff)
                chunks.append(self.string(sid))
            return sep.join(reversed(chunks))
        pos=offset&0x3fffffff; ln=self.uint(pos-4)
        if pos+ln>len(self.data): raise ValueError('Catalog string out of range')
        return self.data[pos:pos+ln].decode('utf-16le' if offset&0x80000000 else 'ascii')
    @functools.lru_cache(maxsize=50000)
    def location(self,offset):
        primary,internal,provider,deps,_,extra,typ=struct.unpack_from('<7I',self.data,offset)
        return dict(Primary=self.string(primary,'/'),Internal=self.string(internal,'/'),Provider=self.string(provider,'.'),Dependencies=self.array(deps))
