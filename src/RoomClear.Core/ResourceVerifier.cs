using System.Collections.Concurrent;
using System.Buffers;
using System.Security.Cryptography;

namespace RoomClear;

public enum ResourceVerificationStatus { Pending, Running, Verified, HashMismatch, ReadError, Canceled }

// Immutable file identity; neither the worker nor its results contain game objects.
public sealed record ResourceDescriptor(string Name, string FilePath, string ExpectedSHA256);

public readonly record struct ResourceFailure(string Stage, string Reason, string? ActualSHA256=null)
{
    public static string Category(Exception ex) => ex switch
    {
        FileNotFoundException => "file-missing",
        DirectoryNotFoundException => "directory-missing",
        UnauthorizedAccessException or System.Security.SecurityException => "access-denied",
        IOException { HResult: unchecked((int)0x80070020) or unchecked((int)0x80070021) } => "sharing-or-lock-conflict",
        IOException => "io-error",
        InvalidDataException => "invalid-data",
        ObjectDisposedException => "disposed",
        InvalidOperationException => "invalid-operation",
        NullReferenceException => "null-reference",
        ArgumentException => "argument",
        MissingMethodException => "missing-method",
        NotSupportedException => "unsupported",
        TimeoutException => "timeout",
        IndexOutOfRangeException => "index",
        _ => "unexpected"
    };
}

public sealed class ResourceTicket
{
    internal readonly string Identity;
    internal volatile ResourceVerificationStatus Published = ResourceVerificationStatus.Pending;
    internal volatile bool Running;
    public ResourceFailure? Failure { get; internal set; }
    public ResourceDescriptor Descriptor { get; }
    public ResourceVerificationStatus Status => Published == ResourceVerificationStatus.Pending && Running ? ResourceVerificationStatus.Running : Published;
    internal ResourceTicket(ResourceDescriptor descriptor, string identity) { Descriptor=descriptor; Identity=identity; }
}

// Single finite worker. Final results become visible only when the owning thread
// consumes a whole drained batch, preventing incremental per-file color waves.
public sealed class ResourceVerifier : IDisposable
{
    private readonly object gate=new();
    private readonly Dictionary<string,ResourceTicket> tickets=new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<ResourceTicket> pending=new();
    private readonly ConcurrentQueue<List<(ResourceTicket Ticket,ResourceVerificationStatus Status,ResourceFailure? Failure)>> completed=new();
    private readonly CancellationTokenSource stop=new();
    private readonly Func<ResourceDescriptor,CancellationToken,ResourceVerificationStatus>? verify;
    private readonly int maximumResources;
    private bool workerRunning,disposed;
    private Task completion=Task.CompletedTask;
    private long files,bytes;
    public long FilesRead=>Interlocked.Read(ref files);
    public long BytesRead=>Interlocked.Read(ref bytes);
    public Task Completion { get { lock(gate)return completion; } }

    public ResourceVerifier(Func<ResourceDescriptor,CancellationToken,ResourceVerificationStatus>? reader=null,int maximumResources=1024)
    {if(maximumResources<1)throw new ArgumentOutOfRangeException(nameof(maximumResources));verify=reader;this.maximumResources=maximumResources;}
    private static string Identity(ResourceDescriptor d)=>Path.GetFullPath(d.FilePath)+"\0"+d.ExpectedSHA256;

    public IReadOnlyList<ResourceTicket> RequestBatch(IEnumerable<ResourceDescriptor> descriptors)
    {
        var result=new List<ResourceTicket>();
        var batch=descriptors.Select(d=>(Descriptor:d,Identity:Identity(d))).ToArray();
        lock(gate)
        {
            int additional=batch.Select(x=>x.Identity).Distinct(StringComparer.OrdinalIgnoreCase).Count(id=>!tickets.ContainsKey(id));
            if(tickets.Count+additional>maximumResources)throw new InvalidOperationException("Resource verification manifest exceeds its bound");
            foreach(var (descriptor,identity) in batch)
            {
                if(!tickets.TryGetValue(identity,out var ticket))
                {
                    ticket=new ResourceTicket(descriptor,identity);tickets.Add(identity,ticket);
                    if(disposed)ticket.Published=ResourceVerificationStatus.Canceled;else pending.Enqueue(ticket);
                }
                result.Add(ticket);
            }
            if(!disposed && !workerRunning && pending.Count>0) {workerRunning=true;completion=Task.Run(Work);}
        }
        return result;
    }
    // Only seed hashes actually computed for exactly this file + expected digest.
    public ResourceTicket SeedVerified(ResourceDescriptor descriptor)
    {
        lock(gate)
        {
            string identity=Identity(descriptor);
            if(tickets.TryGetValue(identity,out var existing))return existing;
            if(tickets.Count>=maximumResources)throw new InvalidOperationException("Resource verification manifest exceeds its bound");
            var ticket=new ResourceTicket(descriptor,identity){Published=disposed?ResourceVerificationStatus.Canceled:ResourceVerificationStatus.Verified};
            tickets.Add(identity,ticket);return ticket;
        }
    }
    private void Work()
    {
        var batch=new List<(ResourceTicket,ResourceVerificationStatus,ResourceFailure?)>();
        while(true)
        {
            ResourceTicket ticket;
            lock(gate)
            {
                if(disposed || pending.Count==0)
                {
                    if(!disposed && batch.Count>0)completed.Enqueue(batch);
                    workerRunning=false;return;
                }
                ticket=pending.Dequeue();ticket.Running=true;
            }
            ResourceVerificationStatus status;
            ResourceFailure? failure=null;
            string stage="open";
            try
            {
                stop.Token.ThrowIfCancellationRequested();
                status=verify==null ? ReadFile(ticket.Descriptor,stop.Token,ref stage,out failure)
                                    : verify(ticket.Descriptor,stop.Token);
            }
            catch(OperationCanceledException){status=ResourceVerificationStatus.Canceled;failure=null;}
            catch(Exception ex){status=ResourceVerificationStatus.ReadError;failure=new(stage,ResourceFailure.Category(ex));}
            if(status is ResourceVerificationStatus.Pending or ResourceVerificationStatus.Running)status=ResourceVerificationStatus.ReadError;
            batch.Add((ticket,status,failure));
        }
    }
    private ResourceVerificationStatus ReadFile(ResourceDescriptor descriptor,CancellationToken token,ref string stage,out ResourceFailure? failure)
    {
        failure=null;
        token.ThrowIfCancellationRequested();
        using var stream=new FileStream(descriptor.FilePath,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.SequentialScan);
        stage="read";
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Interlocked.Increment(ref files);
        var buffer=ArrayPool<byte>.Shared.Rent(65536);int count;
        try
        {
            while((count=stream.Read(buffer,0,buffer.Length))>0)
            {
                token.ThrowIfCancellationRequested();hash.AppendData(buffer,0,count);Interlocked.Add(ref bytes,count);
            }
        }
        finally {ArrayPool<byte>.Shared.Return(buffer);}
        token.ThrowIfCancellationRequested();
        var actual=Convert.ToHexString(hash.GetHashAndReset());
        if(actual.Equals(descriptor.ExpectedSHA256,StringComparison.OrdinalIgnoreCase))return ResourceVerificationStatus.Verified;
        failure=new("compare","sha256-mismatch",actual);
        return ResourceVerificationStatus.HashMismatch;
    }
    public IReadOnlyList<ResourceTicket> PublishCompleted()
    {
        if(completed.IsEmpty)return Array.Empty<ResourceTicket>();
        var changed=new List<ResourceTicket>();
        lock(gate)
        {
            while(completed.TryDequeue(out var batch))
                if(!disposed)foreach(var (ticket,status,failure) in batch)
                {
                    if(tickets.TryGetValue(ticket.Identity,out var current) && ReferenceEquals(current,ticket))
                    {ticket.Failure=failure;ticket.Published=status;ticket.Running=false;changed.Add(ticket);}
                }
        }
        return changed;
    }
    public void Dispose()
    {
        Task finishing;
        lock(gate)
        {
            if(disposed)return;disposed=true;pending.Clear();
            foreach(var ticket in tickets.Values) {ticket.Published=ResourceVerificationStatus.Canceled;ticket.Running=false;}
            finishing=completion;
        }
        stop.Cancel();
        _=finishing.ContinueWith(_=>stop.Dispose(),CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
    }
}
