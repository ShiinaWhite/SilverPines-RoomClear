// Only the actual RuntimeState + managed doubles. No native/game assembly in this process.
using RoomClear;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Text.Json;
using L=RoomClear.Lighthouse205Rules;
static class Lighthouse205Tests
{
    public static void Run(Action<bool,string> check)
    {
        var cat=JsonSerializer.Deserialize<Catalog>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"catalog205.json")))!;
        Plugin.Enabled.Value=true;Plugin.ResourceOK=_=>true;SceneManager.ThrowInventory=false;
        Plugin.Catalog=cat;Plugin.Sources=cat.Sources.ToDictionary(s=>s.Id);Plugin.Areas=cat.Areas.ToDictionary(a=>a.Id);
        Plugin.Objectives=cat.Objectives.ToDictionary(s=>s.Id);Plugin.Unlocks=cat.Unlocks.ToDictionary(s=>s.Id);
        var src=Plugin.Sources[L.SourceId];
        var checks=new List<(string name,bool pass,string? expected,string? observed,int mode)>();var errors=new List<string>();var perf=new List<object>();
        int mode=0;
        void E<T>(string name,T expected,T observed)
        {
            var pass=EqualityComparer<T>.Default.Equals(expected,observed);
            checks.Add((name,pass,expected?.ToString(),observed?.ToString(),mode));
            if(!pass)errors.Add($"{mode}: {name}: expected {expected}, got {observed}");
        }
        for(mode=0;mode<4;mode++)
        {
            Plugin.IncludePermanentAccessUnlocks.Value=(mode&1)!=0;Plugin.IncludeSpecialExplorationObjectives.Value=(mode&2)!=0;
            Plugin.ResourceStatus=null;Plugin.ResourcePrerequisitesReady=true;
            LevelManager.LevelTransitionActive=false;TintRenderer.HasVisibleViews=true;
            var r=new RuntimeState();GlobalReferences.Instance=new();
            var refs=GlobalReferences.Instance;var map=refs.MapDynamicData;
            var data=refs.DataStore.Data!;CountingList<PersistentDataObject>? savedList=null;
            var pickup=new PersistentDataObject{GUID=L.Key};
            var opState=new Interactable.PersistentData();
            var op=new PersistentDataObject{GUID=L.Interaction,Data=opState};
            data.m_dataEntries.Add(pickup);data.m_dataEntries.Add(op);
            data.m_dataEntries.Add(new(){GUID="2a618eef-8ed5-4d4f-843a-f83fff0491c0:ItemPickup",Data=new ItemPickup.PersistentData{m_itemsRemaining=0}});
            map.m_mapAreaVisitedData[L.AreaId]=new(){m_hasVisited=true};
            var view=new MapArea3D{MapAreaMetadata=new(){name=L.AreaId}};
            var scene=new Scene{name=L.Scene};
            var go=new GameObject{name=src.Name,scene=scene};
            var item=new ItemPickup{gameObject=go,m_persistentData=pickup,m_itemType=new(){AssetGUID=L.Asset}};
            var cmd=new InteractablePickupItemCommand{m_itemPickup=item};
            var host=new Interactable{gameObject=go,m_persistentData=opState,m_persistentDataObject=op,m_interactableCommands=new(){cmd,new InteractableDisableSelfCommand()}};
            var id=new PersistentDataIdentifier{m_guid=L.Guid};
            var box=new BoxCollider2D{gameObject=go};
            go.Components[typeof(PersistentDataIdentifier)]=id;go.Components[typeof(Interactable)]=host;
            go.Components[typeof(ItemPickup)]=item;go.Components[typeof(BoxCollider2D)]=box;
            scene.Roots.Add(go);SceneManager.Scenes.Clear();SceneManager.Active=scene;SceneManager.Scenes[L.Scene]=scene;
            var player=new GameObject();var cap=new CapsuleCollider2D();
            cap.gameObject.Components[typeof(CapsuleCollider2D)]=cap;player.transform.touch=new(){gameObject=cap.gameObject};
            var input=new CharacterInputPlayer();var selected=refs.Anchors.Generic.NearbyInteractableAnchor;
            var actor=new CharacterInteractor{m_input=input,m_onNearbyInteractableAnchor=selected};
            refs.Anchors.Gameplay.PlayerAnchor.Item=player;player.Components[typeof(CharacterInteractor)]=actor;
            player.Components[typeof(CharacterInputPlayer)]=input;
            RoomStatus Room()=>r.Evaluate(view).Status;
            bool Rem()=>r.IsLiveRemaining(L.SourceId);
            void Watch(){Time.unscaledTime+=0.30f;r.Tick();}
            void Bind(){r.RequestBinding();r.Flush();}
            r.Flush();E("guard accepts exact registered 2.0.4 shape",true,L.Matches(src));
            E("positive pickup + enabled collider + active host + separate stairs depleted does not prove a path",RoomStatus.Complete,Room());
            E("positive pickup alone not a live signal",false,Rem());
            selected.Item=host;actor.BestInteractable=host;
            E("selection without actual nearby-list membership",false,Rem());
            actor.m_nearbyInteracatables!.Add(host);
            E("native best + anchor + nearby + same actionable command + contact",true,Rem());
            E("selection joins on existing visible-map tick",RoomStatus.Remaining,Room());
            // Warm red -> break exactly one link -> require active cache invalidation -> restore.
            void Break(string name,Action bad,Action restore, RoomStatus expected=RoomStatus.Original)
            {
                bad();Watch(); E(name+" rejected",false,Rem()); E(name+" no stale red",expected,Room());
                restore(); Watch(); E(name+" restored",RoomStatus.Remaining,Room());
            }
            Break("anchor cleared on menu/disable",()=>selected.Item=null,()=>selected.Item=host,RoomStatus.Complete);
            Break("stale best",()=>actor.BestInteractable=new(),()=>actor.BestInteractable=host);
            Break("wrong player anchor",()=>refs.Anchors.Gameplay.PlayerAnchor.Item=new(),()=>refs.Anchors.Gameplay.PlayerAnchor.Item=player);
            Break("different anchor same apparent selection",()=>actor.m_onNearbyInteractableAnchor=new(){Item=host},()=>actor.m_onNearbyInteractableAnchor=selected);
            Break("nearby duplicate",()=>actor.m_nearbyInteracatables.Add(host),()=>actor.m_nearbyInteracatables.RemoveAt(1));
            Break("lost physical contact even if selected",()=>box.touching=false,()=>box.touching=true,RoomStatus.Complete);
            Break("physics result not valid",()=>box.distance.isValid=false,()=>box.distance.isValid=true);
            Break("old contact after a spatial move",()=>box.distance.distance=1,()=>box.distance.distance=-0.05f,RoomStatus.Complete);
            Break("out of range",()=>box.distance.isOverlapped=false,()=>box.distance.isOverlapped=true,RoomStatus.Complete);
            Break("disabled interaction trigger",()=>cap.enabled=false,()=>cap.enabled=true,RoomStatus.Complete);
            Break("wrong capsule layer",()=>cap.gameObject.layer=25,()=>cap.gameObject.layer=11);
            Break("disabled source collider",()=>box.enabled=false,()=>box.enabled=true,RoomStatus.Complete);
            Break("wrong collider mode",()=>box.isTrigger=false,()=>box.isTrigger=true);
            Break("item id mismatch",()=>id.m_guid="other",()=>id.m_guid=L.Guid);
            Break("other object",()=>go.name="other",()=>go.name=src.Name);
            Break("same name wrong asset",()=>item.m_itemType!.AssetGUID="other",()=>item.m_itemType!.AssetGUID=L.Asset);
            Break("wrong pickup pointer",()=>cmd.m_itemPickup=new(),()=>cmd.m_itemPickup=item);
            Break("wrong command shape",()=>host.m_interactableCommands.Add(cmd),()=>host.m_interactableCommands.RemoveAt(2));
            Break("disable command is not actionable",()=>host.m_interactableCommands[0]=new InteractableDisableSelfCommand(),()=>host.m_interactableCommands[0]=cmd);
            Break("forced interaction",()=>item.m_forcePickup=true,()=>item.m_forcePickup=false);
            Break("dynamic proxy",()=>item.proxy=new(),()=>item.proxy=null);
            Break("CanInteract denied",()=>host.allowed=false,()=>host.allowed=true,RoomStatus.Complete);
            Break("interact disabled",()=>host.m_interactEnabled=false,()=>host.m_interactEnabled=true,RoomStatus.Complete);
            Break("not visible to character",()=>host.m_isVisible=false,()=>host.m_isVisible=true,RoomStatus.Complete);
            Break("host disabled",()=>host.enabled=false,()=>host.enabled=true,RoomStatus.Complete);
            Break("pickup disabled",()=>item.enabled=false,()=>item.enabled=true,RoomStatus.Complete);
            Break("pickup forbidden",()=>item.PickupAllowed=false,()=>item.PickupAllowed=true,RoomStatus.Complete);
            Break("live zero no typed depletion",()=>item.ItemAmount=0,()=>item.ItemAmount=1);
            Break("larger than finite bound",()=>item.ItemAmount=2,()=>item.ItemAmount=1);
            Break("identity mismatch same key",()=>item.m_persistentData=new(){GUID=L.Key},()=>item.m_persistentData=pickup);
            Break("already done",()=>host.m_isDone=true,()=>host.m_isDone=false);
            Break("disabled persistent interaction",()=>opState.m_gameObjectDisabled=true,()=>opState.m_gameObjectDisabled=false);
            Break("persistent steps",()=>opState.m_maxReachedStep=1,()=>opState.m_maxReachedStep=0);
            Break("interaction whose PDO is stale",()=>host.m_persistentDataObject=new(){GUID=L.Interaction},()=>host.m_persistentDataObject=op);
            Break("interaction whose data is stale",()=>host.m_persistentData=new(),()=>host.m_persistentData=opState);
            Break("stale slot with same key and count",()=>data.m_dataEntries[0]=new(){GUID=L.Key},()=>data.m_dataEntries[0]=pickup);
            Break("reused controller input",()=>actor.m_input=new(),()=>actor.m_input=input);
            Break("queued interaction",()=>actor.HasQueuedInteractable=true,()=>actor.HasQueuedInteractable=false,RoomStatus.Complete);
            Break("active interaction",()=>actor.IsInteracting=true,()=>actor.IsInteracting=false,RoomStatus.Complete);
            Break("inactive interactor",()=>actor.enabled=false,()=>actor.enabled=true,RoomStatus.Complete);
            Break("inactive input",()=>input.enabled=false,()=>input.enabled=true,RoomStatus.Complete);
            Break("forced player movement",()=>input.InputOverride=1,()=>input.InputOverride=0,RoomStatus.Complete);
            Break("player auto-move",()=>input.IsMovingToInteract=true,()=>input.IsMovingToInteract=false,RoomStatus.Complete);
            Break("active level transition",()=>LevelManager.LevelTransitionActive=true,()=>LevelManager.LevelTransitionActive=false,RoomStatus.Complete);
            Break("wrong scene handle",()=>SceneManager.Active=new(){name=L.Scene},()=>SceneManager.Active=scene);
            Break("unloaded host",()=>scene.isLoaded=false,()=>scene.isLoaded=true);
            Break("nightmare shared identity",()=>scene.name="Nightmare_Apartment_Woods_Lighthouse",()=>scene.name=L.Scene);
            Break("icon conflict",()=>map.m_mapIconStates[L.Icon]=MapIconState.Cleared,()=>map.m_mapIconStates.Clear());
            Break("unexpected state type",()=>pickup.Data=new Interactable.PersistentData(),()=>pickup.Data=null);
            Break("negative remaining",()=>pickup.Data=new ItemPickup.PersistentData{m_itemsRemaining=-1},()=>pickup.Data=null);
            Break("bad record cast",()=>pickup.Data=new ItemPickup.PersistentData{ThrowOnCast=true},()=>pickup.Data=null);
            Break("same-length new list",()=>{var d=data.m_dataEntries; savedList=d;data.m_dataEntries=new(){pickup,op,d[2]};},()=>{data.m_dataEntries=savedList!;Bind();});
            data.m_dataEntries.Add(new(){GUID=L.Key});Bind();E("duplicate save key",RoomStatus.Original,Room()); data.m_dataEntries.RemoveAt(3);Bind();
            var duplicate=new GameObject{scene=scene,activeInHierarchy=false};duplicate.Components[typeof(ItemPickup)]=new ItemPickup{m_persistentData=pickup,gameObject=duplicate};scene.Roots.Add(duplicate);Bind();
            E("inactive duplicate host",RoomStatus.Original,Room());scene.Roots.Remove(duplicate);Bind();
            SceneManager.Scenes["duplicate"]=new(){name=L.Scene};Bind();E("duplicate scene",RoomStatus.Original,Room());SceneManager.Scenes.Remove("duplicate");Bind();
            SceneManager.Scenes["secondary"]=new(){name="Nightmare_Apartment_Woods_Lighthouse"};Bind();E("both lighthouse aliases loaded",RoomStatus.Original,Room());SceneManager.Scenes.Remove("secondary");Bind();
            SceneManager.ThrowInventory=true;Bind();E("scene inventory failed",RoomStatus.Original,Room());SceneManager.ThrowInventory=false;Bind();
            string file=src.Obligation!.ResourceFiles.Keys.First();Plugin.ResourceStatus=k=>k!=file;r.ResourcesChanged(new[]{file});E("resource proof fails",RoomStatus.Original,Room());Plugin.ResourceStatus=null;r.ResourcesChanged(new[]{file});E("resource restored",RoomStatus.Remaining,Room());
            map.m_mapAreaVisitedData[L.AreaId].m_hasVisited=false;E("unvisited has no reminder",RoomStatus.Original,Room());map.m_mapAreaVisitedData[L.AreaId].m_hasVisited=true;
            pickup.Data=new ItemPickup.PersistentData{m_itemsRemaining=1};r.Observe(item);E("typed positive and certified entry",RoomStatus.Remaining,Room());
            pickup.Data=new ItemPickup.PersistentData{m_itemsRemaining=0};Watch();E("typed zero and distinct concurrently selectable proof conflict",RoomStatus.Original,Room());E("conflict cannot remain live",false,Rem());
            selected.Item=null;Watch();E("typed zero defeats stale amount when selection cleared",RoomStatus.Complete,Room());E("depleted cannot remain live",false,Rem());
            selected.Item=host;item.ItemAmount=0;Watch();E("settled depletion",RoomStatus.Complete,Room());item.ItemAmount=1;
            pickup.Data=null;Watch();E("typed depletion cache not transferable",RoomStatus.Remaining,Room());
            r.Reset();E("actual reset invalidates still-selected host",false,Rem());r.Flush();E("reset rebinds current generation",RoomStatus.Remaining,Room());
            var newSave=new SaveData{Pointer=data.Pointer,m_dataEntries=new(){new(){GUID=L.Key},new(){GUID=L.Interaction,Data=new Interactable.PersistentData()}}};
            refs.DataStore.Data=newSave;r.Reset();r.Flush();E("pointer reuse across slot with stale old host",RoomStatus.Original,Room());refs.DataStore.Data=data;r.Reset();r.Flush();
            r.Observe(new ItemPickup{gameObject=go,m_persistentData=pickup});E("incremental stale/duplicate item notification",RoomStatus.Original,Room());Bind();
            E("clean rebind",RoomStatus.Remaining,Room());

            void Cadence(string phase,bool tracked)
            {
                for(int i=0;i<6;i++)Watch();
                var rev=r.Revision;
                var dirty=TintRenderer.DirtyRequests;
                data.m_dataEntries.EntryReads=0;
                SceneManager.InventoryReads=0;
                var timer=System.Diagnostics.Stopwatch.StartNew();
                var memory=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<1000;i++)Watch();
                long allocated=GC.GetAllocatedBytesForCurrentThread()-memory;
                timer.Stop();
                var reads=data.m_dataEntries.EntryReads;
                E(phase+" slot reads",tracked?2000:0,reads);
                E(phase+" steady revisions",rev,r.Revision);
                E(phase+" no dirty churn",dirty,TintRenderer.DirtyRequests);
                E(phase+" no repeated scene inventory",0,SceneManager.InventoryReads);
                perf.Add(new{mode,phase,ticks=1000,ms=timer.Elapsed.TotalMilliseconds,slotReads=reads,
                    sceneReads=SceneManager.InventoryReads,allocated,revisions=r.Revision-rev,dirtyMarks=TintRenderer.DirtyRequests-dirty});
            }
            TintRenderer.HasVisibleViews=false;Cadence("hidden",false);
            TintRenderer.HasVisibleViews=true;Cadence("visibleSelected",true);
            selected.Item=null;Watch();E("no selection is not a completion",SourceStatus.Dormant,Evaluator.Source(src,r));
            Cadence("visibleIdle",true);
            selected.Item=host;Watch();E("fresh selection restores reminder",RoomStatus.Remaining,Room());
            SceneManager.Active=new(){name="other"};SceneManager.Scenes.Clear();SceneManager.Scenes["other"]=SceneManager.Active;
            r.ConditionsChanged();r.Flush();E("scene change drops contact",RoomStatus.Complete,Room());
            Cadence("outside",false);
            data.m_dataEntries.RemoveRange(0,2);r.Reset();r.Flush();
            E("complete stable unrelated scene snapshot",LighthouseSignal205.VerifiedAbsent,r.ReadLighthouse205());
            E("unloaded no entry, no other record inherited",SourceStatus.Dormant,Evaluator.Source(src,r));
            data.m_dataEntries.Add(op);r.Reset();r.Flush();E("orphan interaction",SourceStatus.Unknown,Evaluator.Source(src,r));
            data.m_dataEntries.Remove(op);r.Reset();r.Flush();
            SceneManager.Scenes["secondary"]=new(){name="Nightmare_Apartment_Woods_Lighthouse"};
            E("absent while alias loaded",SourceStatus.Unknown,Evaluator.Source(src,r));
            SceneManager.Scenes.Remove("secondary");
            LevelManager.LevelTransitionActive=true;E("absent while transitioning",SourceStatus.Unknown,Evaluator.Source(src,r));
            LevelManager.LevelTransitionActive=false;SceneManager.ThrowInventory=true;
            E("absent with unreadable scene inventory",SourceStatus.Unknown,Evaluator.Source(src,r));SceneManager.ThrowInventory=false;
            map.m_mapIconStates[L.Icon]=MapIconState.Cleared;
            E("absent with contradictory marker",SourceStatus.Unknown,Evaluator.Source(src,r));
        }
        Console.WriteLine("Lighthouse205 "+JsonSerializer.Serialize(new{checks=checks.Count,failed=errors.Count,errors,perf,managedDoubles=true,gameRun=false,lines=checks.Select(t=>new{t.name,t.mode,t.expected,t.observed,t.pass})}));
        if(errors.Count!=0)throw new Exception(string.Join("; ",errors));
        foreach(var test in checks)check(test.pass,test.name);
    }
}
