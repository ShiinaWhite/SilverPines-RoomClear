using RoomClear;
using System.Security.Cryptography;
static class State191Tests
{
    public static void Run(string root,Action<object?,object?,string> equal)
    {
        void E(object? a,object? b,string label)=>equal(a,b,"1.9.1 "+label);
        string scratch=Path.Combine(root,"artifacts/release-2.0.3/resource-tests");Directory.CreateDirectory(scratch);
        string file=Path.Combine(scratch,"resource.bin");File.WriteAllText(file,"unchanged resource");
        string hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
        var d=new ResourceDescriptor("resource",file,hash);
        using(var limited=new ResourceVerifier(maximumResources:1))
        {
            bool rejected=false;try{limited.RequestBatch(new[]{d,d with{FilePath=file+".extra"}});}catch(InvalidOperationException){rejected=true;}
            E(true,rejected,"queue has a hard manifest bound");E(true,limited.Completion.IsCompleted,"oversized request launches no partial worker");
        }
        void Done(ResourceVerifier v){E(true,v.Completion.Wait(TimeSpan.FromSeconds(5)),"bounded worker completed");}
        using(var v=new ResourceVerifier())
        {
            var a=v.RequestBatch(new[]{d,d,d with{Name="alias"}});
            E(true,ReferenceEquals(a[0],a[1]),"duplicate request shares ticket");E(true,ReferenceEquals(a[0],a[2]),"shared resource alias shares ticket");
            Done(v);E(false,a[0].Status==ResourceVerificationStatus.Verified,"worker result not visible before owner publication");
            E(1,v.PublishCompleted().Count,"one completed identity published");E(ResourceVerificationStatus.Verified,a[0].Status,"actual SHA verified");
            E(1L,v.FilesRead,"shared file read once");E(new FileInfo(file).Length,v.BytesRead,"actual read bytes counted");
            E(true,ReferenceEquals(a[0],v.RequestBatch(new[]{d})[0]),"verified result reused across caller sessions");E(0,v.PublishCompleted().Count,"idle publish empty");
            var wrong=v.RequestBatch(new[]{d with{ExpectedSHA256=new string('0',64)}})[0];Done(v);v.PublishCompleted();
            E(ResourceVerificationStatus.HashMismatch,wrong.Status,"different expected hash not borrowed");E(ResourceVerificationStatus.Verified,a[0].Status,"other expected identity unaffected");E(2L,v.FilesRead,"different expected hash read independently");
        }
        using(var v=new ResourceVerifier())
        {
            var seed=v.SeedVerified(d);E(ResourceVerificationStatus.Verified,seed.Status,"known startup SHA seed visible");
            E(true,ReferenceEquals(seed,v.RequestBatch(new[]{d})[0]),"startup/runtime result shared");E(0L,v.FilesRead,"seed removes exact duplicate read");
        }
        using(var v=new ResourceVerifier())
        {
            var callers=new ResourceTicket[32];Parallel.For(0,callers.Length,i=>callers[i]=v.RequestBatch(new[]{d})[0]);Done(v);v.PublishCompleted();
            E(true,callers.All(t=>ReferenceEquals(t,callers[0])),"concurrent callers share one identity");E(1L,v.FilesRead,"concurrent dedup reads exactly once");
        }
        File.WriteAllText(file,"changed content");
        using(var v=new ResourceVerifier()){var t=v.RequestBatch(new[]{d})[0];Done(v);v.PublishCompleted();E(ResourceVerificationStatus.HashMismatch,t.Status,"changed file never certifies old digest");}
        using(var v=new ResourceVerifier()){var t=v.RequestBatch(new[]{d with{FilePath=file+".missing"}})[0];Done(v);v.PublishCompleted();E(ResourceVerificationStatus.ReadError,t.Status,"missing file fails closed");}
        using(var locked=new FileStream(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        using(var v=new ResourceVerifier()){var t=v.RequestBatch(new[]{d})[0];Done(v);v.PublishCompleted();E(ResourceVerificationStatus.ReadError,t.Status,"read lock exception fails closed");}
        using(var entered=new ManualResetEventSlim())
        using(var release=new ManualResetEventSlim())
        {
            int workerThread=0,mainThread=Environment.CurrentManagedThreadId;
            using var v=new ResourceVerifier((_,token)=>{workerThread=Environment.CurrentManagedThreadId;entered.Set();release.Wait(token);return ResourceVerificationStatus.Verified;});
            var t=v.RequestBatch(new[]{d})[0];E(true,entered.Wait(TimeSpan.FromSeconds(5)),"worker entered");E(ResourceVerificationStatus.Running,t.Status,"in-flight state explicit");
            E(true,ReferenceEquals(t,v.RequestBatch(new[]{d})[0]),"in-flight duplicate merged");E(false,workerThread==mainThread,"reader executes off owning thread");
            release.Set();Done(v);E(false,t.Status==ResourceVerificationStatus.Verified,"result still pending until owner consumes");v.PublishCompleted();E(ResourceVerificationStatus.Verified,t.Status,"owner consumes result");
        }
        using(var entered=new ManualResetEventSlim())
        {
            var v=new ResourceVerifier((_,token)=>{entered.Set();token.WaitHandle.WaitOne();token.ThrowIfCancellationRequested();return ResourceVerificationStatus.Verified;});
            var t=v.RequestBatch(new[]{d})[0];E(true,entered.Wait(TimeSpan.FromSeconds(5)),"shutdown worker entered");v.Dispose();Done(v);
            E(ResourceVerificationStatus.Canceled,t.Status,"unload cancels outstanding identity");E(0,v.PublishCompleted().Count,"unload publishes no late results");
            E(ResourceVerificationStatus.Canceled,v.RequestBatch(new[]{d with{FilePath=file+".after"}})[0].Status,"no work after dispose");v.Dispose();
        }
        using(var entered=new ManualResetEventSlim())
        using(var release=new ManualResetEventSlim())
        {
            int calls=0;using var v=new ResourceVerifier((_,token)=>{if(Interlocked.Increment(ref calls)==2){entered.Set();release.Wait(token);}return ResourceVerificationStatus.Verified;});
            var tickets=v.RequestBatch(new[]{d,d with{FilePath=file+".second"}});
            E(true,entered.Wait(TimeSpan.FromSeconds(5)),"second batch item running");E(0,v.PublishCompleted().Count,"no per-file color-wave publication");
            E(false,tickets[0].Status==ResourceVerificationStatus.Verified,"first result withheld until batch drains");release.Set();Done(v);E(2,v.PublishCompleted().Count,"batch publishes together");E(2,calls,"finite single worker traversed exact items");
        }
        var c=new Catalog{Areas=new(){new(){Id="a",Bundle="scene",Sources=new(){"s"}},new(){Id="b",Bundle="scene",Sources=new(){"s"}},new(){Id="c",Bundle="other"}},Sources=new(){new(){Id="s",Keys=new(){"shared"},Coffee=new(){BrewKey="brew",CupKey="cup"},Obligation=new(){ResourceFiles=new(){{"scope","h"}}}}},Unlocks=new(){new(){Id="u",AreaRefs=new(){"b"},RefreshAreaRefs=new(){"b","c"},States=new(){new(){Keys=new(){"shared"},SharedVariable="pv"}}}},Objectives=new(){new(){Id="o",AreaRefs=new(){"a"},RefreshAreaRefs=new(){"a","c"},IconGUID="icon",Discovery=new(){Kind="Record",Key="shared"},Completion=new(){Kind="All",Terms=new(){new(){Kind="Variable",Key="pv"}}}}}};
        var index=new DependencyIndex(c);E(3,index.StateAreas["shared"].Count,"shared key covers sources unlock objective and refresh scope");E(3,index.StateAreas["pv"].Count,"variable dependencies cover gate owners");E(2,index.StateAreas["brew"].Count,"coffee brew dependencies");E(2,index.StateAreas["cup"].Count,"coffee final-write dependencies");E(2,index.ResourceAreas["scope"].Count,"global resource proof reverses to all owners");
        var cache=new VisitedCache();cache.Set("a",true,new(RoomStatus.Complete,"a"));cache.Set("b",true,new(RoomStatus.Complete,"b"));cache.Invalidate(new[]{"a"});
        E(false,cache.TryGet("a",true,out _),"precise cache invalidation");E(true,cache.TryGet("b",true,out _),"unaffected cache kept");E(false,cache.TryGet("b",false,out _),"visited-bit transition still invalidates");
        var source=new SourceSpec{Id="pending",Kind="Item",Keys=new(){"done"},Obligation=new(){Version=1,Proof=new(){"test"},Acquisition="Collider2D",OwnershipReliable=true,RewardLifetime="Finite",LifecycleCertain=true}};
        var other=new SourceSpec{Id="remaining",Kind="Item",Keys=new(){"left"},Obligation=source.Obligation};
        var world=new PendingWorld();var sources=new Dictionary<string,SourceSpec>{{source.Id,source},{other.Id,other}};var area=new AreaSpec{Id="area",Audited=true,Sources=new(){source.Id}};
        E(RoomStatus.Original,Evaluator.Room(area,sources,world).Status,"pending resource never blue");area.Sources.Add(other.Id);E(RoomStatus.Remaining,Evaluator.Room(area,sources,world).Status,"reliable Remaining wins over pending evidence");world.Ready=true;area.Sources.Remove(other.Id);E(RoomStatus.Complete,Evaluator.Room(area,sources,world).Status,"verified stable evidence restores original completion");
    }
    sealed class PendingWorld:IWorldState
    {
        public bool Ready;public bool IsSourceEvidenceValid(string id)=>id=="remaining"||Ready;
        public bool IsVisited(string id)=>true;public EntryState? Read(string key)=>new(Remaining:key=="left"?1:0);
        public bool? Variable(string k)=>null;public bool IsCleared(string k)=>false;public bool IsDiscovered(string k)=>false;public bool IsCompleted(string k)=>false;public bool IsLiveRemaining(string k)=>false;
    }
}
