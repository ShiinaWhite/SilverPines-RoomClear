"""Resolve map levels through Addressables, then verify the actual scene container."""
from collections import defaultdict
from pathlib import PureWindowsPath

def scene_bundles(address, index, levels):
    locations = defaultdict(set)
    for offset in {i for refs in address.keys.values() for i in refs}:
        path = address.location(offset)['Internal'].lower()
        if path.endswith('.unity'):
            locations[path].add(offset)
    scene_files = {name for asset, name in index.items() if asset.endswith('.sharedAssets')}
    result = {}
    for key, level in levels.items():
        if not level.get('m_mapAreaMetadatas'):
            continue
        path = level['m_sceneName'].lower()
        if len(locations[path]) != 1:
            raise ValueError(f'Expected one Addressables location for {path}')
        loc = address.location(next(iter(locations[path])))
        dependencies = {PureWindowsPath(address.location(i)['Internal']).name for i in loc['Dependencies']}
        matches = dependencies & scene_files
        if len(matches) != 1:
            raise ValueError(f'Ambiguous or missing scene dependency for {path}: {matches}')
        bundle = matches.pop()
        if bundle in result:
            raise ValueError(f'Multiple mapped levels in {bundle}')
        result[bundle] = key
    return result

def verify_scene(container, path):
    scenes = [str(k).lower() for k in container if str(k).lower().endswith('.unity')]
    if scenes != [path.lower()]:
        raise ValueError(f'Scene container mismatch for {path}: {scenes}')
