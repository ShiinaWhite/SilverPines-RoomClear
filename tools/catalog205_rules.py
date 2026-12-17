"""Exact water-level gated finite pickup. Reuse the audited Format10 registration checks."""
import json, pathlib
from catalog204_rules import enrich as register
from catalog201_rules import signature
ROOT=pathlib.Path(__file__).resolve().parents[1]
IDENTITY='Downtown_Market_ST_Alley/2340/Item/-1'
REGISTRY_SIGNATURE='61344177e64a6515b1f1681091927b38ac84397cc3fcc1801c100042804c312c'
def enrich(catalog, game, audit_out, evidence=None):
    e=evidence if evidence is not None else json.loads((ROOT/'tools/exploration205.json').read_text(encoding='utf8'))
    if signature(e)!=REGISTRY_SIGNATURE or [p['Id'] for p in e['Patches']]!=[IDENTITY]:
        raise ValueError('2.0.5 evidence rejected: unreviewed registration')
    return register(catalog,game,audit_out,e,revision="205")
