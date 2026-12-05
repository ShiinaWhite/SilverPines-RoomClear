import pathlib,json,re,gzip,hashlib
root=pathlib.Path(__file__).resolve().parents[1]
(root/'artifacts/release-2.0.2').mkdir(parents=True,exist_ok=True)
runtime='\n'.join(p.read_text(encoding='utf8') for p in (root/'src').rglob('*.cs') if not any(x in p.parts for x in ('obj','bin')))
for method in ('GenerateLoot','GenerateItemAmount','ReceiveDataStoreEntry','GetPopulatedPersistentData','GetDataEntry','GetMapAreaDynamicData','SetDiscovered','SetCleared','SetItemRevealed','SetMapIconStateBit','ClearMapIconStateBit','UnlockDoor','SetHealth'):
    if re.search(r'\.'+method+r'\s*\(',runtime): raise AssertionError('Disallowed native call: '+method)
for pattern in (r'\.sharedMaterial\s*\.\s*color\s*=',r'\bFile\.(Write|Append)',r'\.ItemAmount\s*=',r'\.m_itemsRemaining\s*='):
    if re.search(pattern,runtime): raise AssertionError('Unexpected write: '+pattern)
plain=(root/'artifacts/catalog.json').read_bytes()
assert gzip.decompress((root/'artifacts/catalog.json.gz').read_bytes())==plain
c=json.loads(plain)
assert len({s['Id'] for s in c['Sources']})==len(c['Sources'])
ids={s['Id'] for s in c['Sources']}
assert all(set(a['Sources'])<=ids for a in c['Areas'])
assert all(not s['NativeRemainder'] or (not s['Repeatable'] and not s['ActivationUnknown']) for s in c['Sources'])
assert all(not a['Audited'] or bool(a['Bundle']) for a in c['Areas'])
keys=[k for s in c['Sources'] for k in s['Keys']]
icons=[k for s in c['Sources'] for k in s['Icons']]
for key in set(keys):
    owners=[s for s in c['Sources'] if key in s['Keys']]
    if len(owners)>1:
        assert all(s.get('NativeExact') for s in owners) and len({s['StateStore'] for s in owners})==1,'Unproven shared persistent key'
assert all(not s.get('UnwiredVisual') or (s['Kind']=='Item' and not s['Icons']) for s in c['Sources'])
assert all(not s.get('NoCollectibleDefinition') or s['Kind']=='Lore' for s in c['Sources'])
assert all(not s.get('InspectionProxy') or (not s['InitialPositive'] and not s['NativeRemainder']) for s in c['Sources'])
assert all(not s.get('IconCompletionTrusted') or (s.get('AcquisitionVerified') and s['Kind'] in ('Item','Lore')) for s in c['Sources'])
assert len(icons)==len(set(icons)), 'Cross-source native icon collision'
result=dict(ForbiddenNativeCallsAbsent=True,SharedMaterialWritesAbsent=True,NativeItemStateWritesAbsent=True,DiskSaveWritesAbsent=True,CatalogCompressionMatches=True,SourceReferencesValid=True,NativeRemainderGuardsValid=True,NativeSharedIdentityGuardsValid=True,ManualRoomWhitelist=False)
(root/'artifacts/release-2.0.2/static-checks.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print('PASS static safety checks and embedded catalog consistency.')
