import pathlib, sys, unittest, tempfile
from unittest.mock import patch

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1] / 'tools'))
import catalog180_rules as rules


class ReachabilityAndReuse180Tests(unittest.TestCase):
    def execute(self, kind='barrier', mutate=lambda c, t, ds: None, renew=False, extra_scene_objs=None):
        player_ds = {
            100: dict(m_Script=dict(m_PathID=10), m_Enabled=1),
            101: dict(m_Script=dict(m_PathID=11), m_Enabled=1),
            102: dict(m_Name='Interact', m_IsActive=1),
            103: dict(m_GameObject=dict(m_PathID=102), m_Enabled=1, m_IsTrigger=True, m_Size=dict(x=0.5, y=1.0), m_Offset=dict(x=0.0, y=0.0)),
            104: dict(m_GameObject=dict(m_PathID=102), m_Enabled=1, m_IsTrigger=False),
        }
        player_cls = {100: 'CharacterMovement', 101: 'CharacterInteractor', 102: 'GameObject', 103: 'CapsuleCollider2D', 104: 'BoxCollider2D'}
        player_bs = [
            dict(Bundle='player', Asset='pcab', Component=i, Class=cl, StructureSHA256=rules.signature(player_ds[i]))
            for i, cl in player_cls.items()
        ]

        ds = {}
        cls = {}
        phys, lore, refill = [], [], []
        if kind == 'barrier':
            ds = {
                1: dict(m_Name='Item_Soda', m_IsActive=1),
                2: dict(m_GameObject=dict(m_PathID=1), m_Enabled=1, m_IsTrigger=True),
                3: dict(m_Name='DoorCollision', m_IsActive=1),
                4: dict(m_GameObject=dict(m_PathID=3), m_Enabled=1, m_IsTrigger=False),
            }
            cls = {1: 'GameObject', 2: 'BoxCollider2D', 3: 'GameObject', 4: 'BoxCollider2D'}
            bs = [dict(Bundle='scene', Asset='cab', Component=i, Class=cl, StructureSHA256=rules.signature(ds[i])) for i, cl in cls.items()]
            phys = [dict(
                Source='src', Category='PhysicalBarrier', ExpectedKeys=['k'], ExpectedKind='Item', ExpectedName='Item_Soda',
                ExpectedAreas=['a'], Object=1, BarrierObjects=[3], BarrierColliders=[4], ClearActivationUnknown=False,
                Proof='synthetic barrier', Bindings=bs,
            )]
            src = dict(Id='src', Kind='Item', Name='Item_Soda', Keys=['k'], AcquisitionVerified=True, ActivationUnknown=False, ActivationReasons=[],
                       Obligation=dict(OwnershipReliable=True, Acquisition='Collider2D', RewardLifetime='Finite', LifecycleCertain=True, Proof=[]))
        elif kind == 'subsurface':
            ds = {
                1: dict(m_Name='Money_Coin', m_IsActive=1),
                2: dict(m_GameObject=dict(m_PathID=1), m_Enabled=1, m_IsTrigger=True),
                3: dict(m_Name='Sidewalk', m_IsActive=1),
                4: dict(m_GameObject=dict(m_PathID=3), m_Enabled=1, m_IsTrigger=False),
            }
            cls = {1: 'GameObject', 2: 'BoxCollider2D', 3: 'GameObject', 4: 'EdgeCollider2D'}
            bs = [dict(Bundle='scene', Asset='cab', Component=i, Class=cl, StructureSHA256=rules.signature(ds[i])) for i, cl in cls.items()]
            phys = [dict(
                Source='src', Category='SubsurfaceVerticalIsolation', ExpectedKeys=['k'], ExpectedKind='Money', ExpectedName='Money_Coin',
                ExpectedAreas=['a'], Object=1, BarrierObjects=[3], BarrierColliders=[4], ClearActivationUnknown=False,
                Proof='synthetic subsurface', Bindings=bs,
            )]
            src = dict(Id='src', Kind='Money', Name='Money_Coin', Keys=['k'], AcquisitionVerified=False, ActivationUnknown=False, ActivationReasons=[],
                       Obligation=dict(OwnershipReliable=True, Acquisition='Collider2D', RewardLifetime='Finite', LifecycleCertain=True, Proof=[]))
        elif kind == 'inactive_bg':
            ds = {
                1: dict(m_Name='Crate', m_IsActive=1),
                2: dict(m_GameObject=dict(m_PathID=1), m_Enabled=0, m_IsTrigger=True),
                3: dict(m_Name='BG_Scenes', m_IsActive=0),
                4: dict(m_Script=dict(m_PathID=12), m_GameObject=dict(m_PathID=3), m_Enabled=1),
            }
            cls = {1: 'GameObject', 2: 'BoxCollider2D', 3: 'GameObject', 4: 'BackgroundPrefabHelper'}
            bs = [dict(Bundle='scene', Asset='cab', Component=i, Class=cl, StructureSHA256=rules.signature(ds[i])) for i, cl in cls.items()]
            phys = [dict(
                Source='src', Category='InactiveBackgroundNoCollider', ExpectedKeys=['k'], ExpectedKind='Container', ExpectedName='Crate',
                ExpectedAreas=['a'], Object=1, BarrierObjects=[], BarrierColliders=[], ClearActivationUnknown=True,
                Proof='synthetic inactive bg', Bindings=bs,
            )]
            src = dict(Id='src', Kind='Container', Name='Crate', Keys=['k'], AcquisitionVerified=False, ActivationUnknown=True, ActivationReasons=['unexplained inactive ancestor'],
                       Obligation=dict(OwnershipReliable=True, Acquisition='Unknown', RewardLifetime='Finite', LifecycleCertain=False, Proof=[]))
        elif kind == 'bg_lore':
            ds = {
                1: dict(m_Name='Sign', m_IsActive=1),
                2: dict(m_Script=dict(m_PathID=13), m_GameObject=dict(m_PathID=1), m_Enabled=1),
                3: dict(m_Name='FerryOffice', m_IsActive=1),
                4: dict(m_Script=dict(m_PathID=12), m_GameObject=dict(m_PathID=3), m_Enabled=1),
            }
            cls = {1: 'GameObject', 2: 'LorePickup', 3: 'GameObject', 4: 'BackgroundPrefabHelper'}
            bs = [dict(Bundle='scene', Asset='cab', Component=i, Class=cl, StructureSHA256=rules.signature(ds[i])) for i, cl in cls.items()]
            lore = [dict(
                Source='src', ExpectedKeys=['k'], ExpectedKind='Lore', ExpectedName='Sign',
                ExpectedAreas=['a'], Object=1, BackgroundHelperObject=3, Proof='synthetic bg lore', Bindings=bs,
            )]
            src = dict(Id='src', Kind='Lore', Name='Sign', Keys=['k'], AcquisitionVerified=False, ActivationUnknown=False, ActivationReasons=[],
                       Obligation=dict(OwnershipReliable=True, Acquisition='Unknown', RewardLifetime='Finite', LifecycleCertain=True, Proof=[]))
        elif kind == 'refill':
            ds = {
                1: dict(m_Name='Tree_Interact', m_IsActive=1),
                2: dict(m_Script=dict(m_PathID=14), m_GameObject=dict(m_PathID=1), m_Enabled=1, m_itemType=dict(m_FileID=1, m_PathID=50)),
                3: dict(
                    m_Script=dict(m_PathID=15), m_GameObject=dict(m_PathID=1), m_Enabled=1,
                    m_interactableCommands=[dict(rid=1), dict(rid=2), dict(rid=3)],
                    references=dict(RefIds=[
                        dict(rid=1, type=dict(**{'class': 'InteractableApplyItemCommand'}), data=dict(m_consumeItem=1, m_allowReuse=1)),
                        dict(rid=2, type=dict(**{'class': 'InteractablePickupItemCommand'}), data=dict(m_itemPickup=dict(m_FileID=0, m_PathID=2))),
                        dict(rid=3, type=dict(**{'class': 'InteractableUnityEventCommand'}), data=dict(
                            m_onInteractedTransition=dict(m_PersistentCalls=dict(m_Calls=[dict(
                                m_Target=dict(m_FileID=0, m_PathID=2), m_TargetAssemblyTypeName='ItemPickup', m_MethodName='ReplaceItem',
                            )]))
                        )),
                    ]),
                ),
                50: dict(m_Script=dict(m_PathID=16), m_Name='Healing_Syringe_Blue', m_useItemPostResult=3, m_useResulttemDefinition=dict(m_FileID=0, m_PathID=51)),
                51: dict(m_Script=dict(m_PathID=16), m_Name='Consumable_Syringe_Empty', m_useItemPostResult=0),
            }
            cls = {1: 'GameObject', 2: 'ItemPickup', 3: 'Interactable', 50: 'ItemDefinition', 51: 'ItemDefinition'}
            bs = [dict(Bundle='scene', Asset='cab', Component=i, Class=cl, StructureSHA256=rules.signature(ds[i])) for i, cl in cls.items()]
            refill = [dict(
                Source='src', ExpectedKeys=['k'], ExpectedKind='Item', ExpectedName='Tree_Interact',
                ExpectedAreas=['a'], Object=1, Interactable=3, ItemPickup=2, BlueSyringeComponent=50, EmptySyringeComponent=51,
                Proof='synthetic refill', Bindings=bs,
            )]
            src = dict(Id='src', Kind='Item', Name='Tree_Interact', Keys=['k'], AcquisitionVerified=True, ActivationUnknown=True, ActivationReasons=['event/FSM activation'], NativeRemainder=True,
                       Obligation=dict(OwnershipReliable=True, Acquisition='Collider2D', RewardLifetime='Finite', LifecycleCertain=False, Proof=[]))

        t = dict(
            GameAssemblyHash='native', MetadataHash='meta', AddressablesHash='catalog',
            Files=dict(scene='scenehash', player='playerhash', **{'Script_monoscripts.bundle': 'scripts', 'scriptableobjects-static_assets_all.bundle': 'static'}),
            PlayerContracts=player_bs, PhysicalReachability=phys, BackgroundLore=lore, ReplenishableRefills=refill,
        )
        cat = dict(
            GameAssemblyHash='native', MetadataHash='meta', AddressablesHash='catalog',
            Files=dict(scene='scenehash'), SharedFiles={}, Sources=[src], Areas=[dict(Id='a', Sources=['src'])],
        )
        all_ds = {**player_ds, **ds}
        mutate(cat, t, all_ds)
        if renew:
            for b in player_bs + (phys[0]['Bindings'] if phys else []) + (lore[0]['Bindings'] if lore else []) + (refill[0]['Bindings'] if refill else []):
                b['StructureSHA256'] = rules.signature(all_ds[b['Component']])
        scene_objs = dict(ds)
        if extra_scene_objs:
            scene_objs.update(extra_scene_objs)

        class Obj:
            def __init__(self, i, mapping, cls_map):
                self.path_id = i
                c = cls_map.get(i, 'MonoBehaviour')
                self.type = type('Typ', (), dict(name=c if c in ('GameObject', 'BoxCollider2D', 'CapsuleCollider2D', 'EdgeCollider2D', 'Rigidbody2D') else 'MonoBehaviour'))()
                self._d = mapping[i]
            def read_typetree(self):
                return self._d

        script_map = {10: 'CharacterMovement', 11: 'CharacterInteractor', 12: 'BackgroundPrefabHelper', 13: 'LorePickup', 14: 'ItemPickup', 15: 'Interactable', 16: 'ItemDefinition'}
        scripts = [type('S', (), dict(path_id=i, type=type('T', (), dict(name='MonoScript'))(), read_typetree=lambda self, n=n: dict(m_ClassName=n)))() for i, n in script_map.items()]
        envs = {
            'Script_monoscripts.bundle': type('Env', (), dict(objects=scripts, assets=[]))(),
            'player': type('Env', (), dict(objects=[], assets=[type('A', (), dict(name='pcab', objects={i: Obj(i, all_ds, player_cls) for i in player_ds}))()]))(),
            'scene': type('Env', (), dict(objects=[], assets=[type('A', (), dict(name='cab', objects={i: Obj(i, scene_objs, cls) for i in scene_objs}))()]))(),
        }
        hashes = {'GameAssembly.dll': 'native', 'global-metadata.dat': 'meta', 'catalog.bin': 'catalog', **t['Files']}
        out = pathlib.Path(__file__).resolve().parents[1] / 'artifacts/research-1.9.0'
        out.mkdir(parents=True, exist_ok=True)
        with tempfile.TemporaryDirectory(dir=out) as tmp, patch.object(rules, 'digest', lambda p: hashes[p.name]), patch('UnityPy.load', side_effect=lambda p: envs[pathlib.Path(p).name]):
            return rules.enrich(cat, pathlib.Path(tmp), tmp, t)

    def test_proven_barrier_exclusion(self):
        cat = self.execute('barrier')
        s = cat['Sources'][0]
        self.assertEqual(s['Obligation']['Acquisition'], 'AuditedNoEntry')
        self.assertFalse(s['AcquisitionVerified'])
        self.assertFalse(s['IconCompletionTrusted'])
        self.assertTrue(s['Obligation']['LifecycleCertain'])

    def test_proven_subsurface_exclusion(self):
        cat = self.execute('subsurface')
        s = cat['Sources'][0]
        self.assertEqual(s['Obligation']['Acquisition'], 'AuditedNoEntry')
        self.assertIn('player', s['Obligation']['ResourceFiles'])
        self.assertIn('player', cat['SharedFiles'])

    def test_proven_inactive_background_clears_activation_unknown(self):
        cat = self.execute('inactive_bg')
        s = cat['Sources'][0]
        self.assertEqual(s['Obligation']['Acquisition'], 'AuditedNoEntry')
        self.assertFalse(s['ActivationUnknown'])
        self.assertEqual(s['ActivationReasons'], [])

    def test_proven_background_lore_exclusion(self):
        cat = self.execute('bg_lore')
        s = cat['Sources'][0]
        self.assertEqual(s['Obligation']['Acquisition'], 'AuditedNoEntry')
        self.assertFalse(s['AcquisitionVerified'])

    def test_proven_refill_station_replenishable(self):
        cat = self.execute('refill')
        s = cat['Sources'][0]
        self.assertEqual(s['Obligation']['RewardLifetime'], 'Replenishable')
        self.assertTrue(s['Obligation']['LifecycleCertain'])
        self.assertFalse(s['ActivationUnknown'])
        self.assertFalse(s['NativeRemainder'])

    def test_native_fingerprint_mismatch_rejected(self):
        with self.assertRaisesRegex(ValueError, 'fingerprint'):
            self.execute('barrier', lambda c, t, d: c.update(MetadataHash='other'))

    def test_player_interact_capsule_mutation_rejected(self):
        with self.assertRaisesRegex(ValueError, 'capsule'):
            self.execute('subsurface', lambda c, t, d: d[103].update(m_Size=dict(x=0.5, y=2.0)), renew=True)

    def test_disabled_barrier_rejected_even_if_rehashed(self):
        with self.assertRaisesRegex(ValueError, 'Barrier collider'):
            self.execute('barrier', lambda c, t, d: d[4].update(m_Enabled=0), renew=True)

    def test_trigger_barrier_rejected_even_if_rehashed(self):
        with self.assertRaisesRegex(ValueError, 'Barrier collider'):
            self.execute('barrier', lambda c, t, d: d[4].update(m_IsTrigger=True), renew=True)

    def test_subsurface_floor_disabled_rejected(self):
        with self.assertRaisesRegex(ValueError, 'Floor collider'):
            self.execute('subsurface', lambda c, t, d: d[4].update(m_Enabled=0), renew=True)

    def test_inactive_bg_enabled_collider_rejected(self):
        with self.assertRaisesRegex(ValueError, 'collider became enabled'):
            self.execute('inactive_bg', lambda c, t, d: d[2].update(m_Enabled=1), renew=True)

    def test_background_lore_scene_caller_rejected(self):
        with self.assertRaisesRegex(ValueError, 'scene caller'):
            self.execute('bg_lore', extra_scene_objs={99: dict(m_GameObject=dict(m_PathID=500), m_Script=dict(m_PathID=15), m_lorePickup=dict(m_FileID=0, m_PathID=2))})

    def test_refill_without_allow_reuse_rejected(self):
        def mut(c, t, d):
            d[3]['references']['RefIds'][0]['data']['m_allowReuse'] = 0
        with self.assertRaisesRegex(ValueError, 'refill contract'):
            self.execute('refill', mut, renew=True)

    def test_refill_without_post_result_3_rejected(self):
        with self.assertRaisesRegex(ValueError, 'refill contract'):
            self.execute('refill', lambda c, t, d: d[50].update(m_useItemPostResult=0), renew=True)

    def test_identity_change_rejected(self):
        with self.assertRaisesRegex(ValueError, 'identity'):
            self.execute('barrier', lambda c, t, d: c['Sources'][0].update(Keys=['other']))

    def test_area_mismatch_rejected(self):
        with self.assertRaisesRegex(ValueError, 'area'):
            self.execute('barrier', lambda c, t, d: c['Areas'][0].update(Sources=[]))


if __name__ == '__main__':
    unittest.main()
