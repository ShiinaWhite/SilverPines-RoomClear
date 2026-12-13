"""Exact Format10 evidence registrations, revalidated from native build hashes.

No player saves, room-color overrides, or general missing-record assumptions.
All resource bytes supporting the reviewed mechanism must still match.
"""
import copy, json, pathlib
from catalog201_rules import digest, signature
ROOT=pathlib.Path(__file__).resolve().parents[1]
def enrich(catalog, game, audit_out, evidence=None, *, revision="204"):
    e=copy.deepcopy(evidence if evidence is not None else json.loads((ROOT/'tools/exploration204.json').read_text(encoding='utf8')))
    def require(ok, reason):
        if not ok: raise ValueError('2.0.'+revision[-1]+' evidence rejected: '+reason)
    require(e['Version']==1 and e['Format']==catalog['Format']==10, 'format')
    game=pathlib.Path(game)
    for key,rel in [('GameAssemblyHash','GameAssembly.dll'),('MetadataHash','Carpenter_Data/il2cpp_data/Metadata/global-metadata.dat'),('AddressablesHash','Carpenter_Data/StreamingAssets/aa/catalog.bin')]:
        require(e[key]==catalog[key]==digest(game/rel), 'native build '+key)
    aa=game/'Carpenter_Data/StreamingAssets/aa/StandaloneWindows64'
    for name,expected in e['Files'].items():
        require(pathlib.PurePosixPath(name).name==name and digest(aa/name)==expected, 'resource '+name)
        require(catalog['Files'].get(name,catalog['SharedFiles'].get(name))==expected, 'catalog resource '+name)
    applied=[]
    for patch in e['Patches']:
        matches=[x for x in catalog[patch['Collection']] if x['Id']==patch['Id']]
        require(len(matches)==1 and signature(matches[0])==patch['ExpectedBeforeSHA256'], 'prior policy '+patch['Id'])
        matches[0].clear();matches[0].update(copy.deepcopy(patch['Template']));applied.append(patch['Id'])
    dest=pathlib.Path(audit_out);dest.mkdir(parents=True,exist_ok=True)
    (dest/('exploration'+revision+'-audit.json')).write_text(json.dumps(dict(Passed=True,NativeBuildVerified=True,ResourcesVerified=len(e['Files']),ExactPolicies=applied,ReadsSaves=False,Format=10),indent=2),encoding='utf8')
    return catalog
