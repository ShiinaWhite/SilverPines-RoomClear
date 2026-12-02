using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
var request=JsonSerializer.Deserialize<Request>(File.ReadAllText(args[0]))!;var provider=new Names();
using var interopStream=File.OpenRead(Path.Combine(request.Game,"BepInEx/interop/CarpenterScripts.dll"));using var interop=new PEReader(interopStream);var metadata=interop.GetMetadataReader();
var types=metadata.TypeDefinitions.Select(h=>metadata.GetTypeDefinition(h)).GroupBy(t=>metadata.GetString(t.Name)).ToDictionary(g=>g.Key,g=>g.ToArray());
foreach(var hook in request.Hooks)
{
 var matches=types[hook.Type].SelectMany(t=>t.GetMethods()).Select(h=>metadata.GetMethodDefinition(h)).Where(m=>metadata.GetString(m.Name)==hook.Method && m.DecodeSignature(provider,(object?)null).ParameterTypes.SequenceEqual(hook.Arguments)).ToArray();
 if(matches.Length!=1)throw new Exception($"Ambiguous/missing hook {hook.Type}.{hook.Method}: {matches.Length}");
 hook.Resolved=true;
}
using var pluginStream=File.OpenRead(request.Plugin);using var plugin=new PEReader(pluginStream);var pm=plugin.GetMetadataReader();var dependencies=new List<object>();
foreach(var handle in pm.AssemblyReferences)
{
 var reference=pm.GetAssemblyReference(handle);string name=pm.GetString(reference.Name);bool framework=name is "mscorlib" or "netstandard" || name.StartsWith("System");
 if(!framework&&!File.Exists(Path.Combine(request.Game,"BepInEx/core",name+".dll"))&&!File.Exists(Path.Combine(request.Game,"BepInEx/interop",name+".dll")))throw new Exception("Missing dependency "+name);
 dependencies.Add(new{Name=name,Version=reference.Version.ToString(),Resolved=true});
}
var resource=pm.ManifestResources.Select(h=>pm.GetManifestResource(h)).Single(r=>pm.GetString(r.Name)=="RoomClear.catalog.json.gz");
var blob=plugin.GetSectionData(plugin.PEHeaders.CorHeader!.ResourcesDirectory.RelativeVirtualAddress).GetReader((int)resource.Offset,plugin.PEHeaders.CorHeader.ResourcesDirectory.Size-(int)resource.Offset);int length=blob.ReadInt32();var compressed=blob.ReadBytes(length);
using var zip=new System.IO.Compression.GZipStream(new MemoryStream(compressed),System.IO.Compression.CompressionMode.Decompress);using var output=new MemoryStream();zip.CopyTo(output);
if(!output.ToArray().SequenceEqual(File.ReadAllBytes(request.Catalog)))throw new Exception("Embedded catalog differs from workspace");
var result=new{Version=pm.GetAssemblyDefinition().Version.ToString(),HookCount=request.Hooks.Length,Hooks=request.Hooks,Dependencies=dependencies,EmbeddedCatalog=true,EmbeddedCatalogExact=true,NativeCodeExecuted=false};Console.WriteLine(JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
record Request(string Game,string Plugin,string Catalog,Hook[] Hooks);
class Hook {public string Type{get;set;}="";public string Method{get;set;}="";public string[] Arguments{get;set;}=Array.Empty<string>();public int Arity=>Arguments.Length;public bool Resolved{get;set;}}
class Names:ISignatureTypeProvider<string,object?>
{
 public string GetArrayType(string e,ArrayShape s)=>e+"[]";public string GetByReferenceType(string e)=>e+"&";public string GetFunctionPointerType(MethodSignature<string>s)=>"fn";public string GetGenericInstantiation(string g,ImmutableArray<string>a)=>g+"<"+string.Join(",",a)+">";
 public string GetGenericMethodParameter(object? c,int i)=>"!!"+i;public string GetGenericTypeParameter(object? c,int i)=>"!"+i;public string GetModifiedType(string m,string e,bool r)=>e;public string GetPinnedType(string e)=>e;public string GetPointerType(string e)=>e+"*";public string GetPrimitiveType(PrimitiveTypeCode c)=>c.ToString();public string GetSZArrayType(string e)=>e+"[]";
 public string GetTypeFromDefinition(MetadataReader r,TypeDefinitionHandle h,byte k)=>r.GetString(r.GetTypeDefinition(h).Name);public string GetTypeFromReference(MetadataReader r,TypeReferenceHandle h,byte k)=>r.GetString(r.GetTypeReference(h).Name);public string GetTypeFromSpecification(MetadataReader r,object?c,TypeSpecificationHandle h,byte k)=>r.GetTypeSpecification(h).DecodeSignature(this,c);
}
