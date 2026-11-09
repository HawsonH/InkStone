using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml.Linq;
using InkStone.Persistence.Contracts;
using InkStone.Persistence.Runtime;

var results = new List<XElement>();
void Check(bool value) { if (!value) throw new Exception("Assertion failed"); }
void Run(string name, Action<MemoryStorage, TwoGenerationSaveStore> test)
{
    var element = new XElement("test-case", new XAttribute("name", name));
    try { var memory = new MemoryStorage(); test(memory, new TwoGenerationSaveStore(memory)); element.SetAttributeValue("result", "Passed"); }
    catch (Exception exception) { element.SetAttributeValue("result", "Failed"); element.Add(new XElement("failure", exception.ToString())); }
    results.Add(element);
}
void Save(TwoGenerationSaveStore store, string value, CancellationToken token = default) => store.WriteAsync("autosave", Encoding.UTF8.GetBytes(value), token).GetAwaiter().GetResult();
string Read(TwoGenerationSaveStore store) => Encoding.UTF8.GetString(store.ReadCandidatesAsync("autosave", default).GetAwaiter().GetResult()[0].Data);
void MustFail(Action action) { try { action(); } catch { return; } throw new Exception("Expected failure"); }
const string Key = "inkstone.wechat.save.v1.autosave";

Run("Empty store does not import a desktop save", (memory, store) => Check(store.ReadCandidatesAsync("autosave", default).Result.Count == 0));
Run("Document bytes round-trip unchanged", (memory, store) => { Save(store, "{\"石头\":123}"); Check(Read(store) == "{\"石头\":123}"); });
Run("Successful writes retain previous committed generation", (memory, store) => { Save(store, "first"); Save(store, "second"); var c = store.ReadCandidatesAsync("autosave", default).Result; Check(c.Count == 2 && c[0].Kind == StoredSaveKind.Primary && Encoding.UTF8.GetString(c[1].Data) == "first"); });
Run("Interrupted generation write retains current document", (memory, store) => { Save(store, "old"); memory.FailureSuffix = ".g1"; MustFail(() => Save(store, "new")); Check(Read(store) == "old"); });
Run("Interrupted marker write ignores staged generation", (memory, store) => { Save(store, "old"); memory.FailureSuffix = ".commit"; MustFail(() => Save(store, "new")); Check(Read(store) == "old"); });
Run("Canceled staging never becomes a successful save", (memory, store) => { Save(store, "old"); using var cancel = new CancellationTokenSource(); memory.AfterWrite = key => { if (key.EndsWith(".g1")) cancel.Cancel(); }; MustFail(() => Save(store, "new", cancel.Token)); Check(Read(store) == "old"); });
Run("Corrupted primary falls back to committed backup", (memory, store) => { Save(store, "first"); Save(store, "second"); memory.Values[Key + ".g1"] = "damaged"; Check(Read(store) == "first"); });
Run("Recovery write protects the surviving backup", (memory, store) => { Save(store, "first"); Save(store, "second"); memory.Values[Key + ".g1"] = "damaged"; Save(store, "third"); Check(Read(store) == "third"); });
Run("Corrupted marker fails closed", (memory, store) => { Save(store, "first"); memory.Values[Key + ".commit"] = "broken"; MustFail(() => Read(store)); MustFail(() => Save(store, "unsafe")); });
Run("Two damaged generations refuse overwrite", (memory, store) => { Save(store, "first"); Save(store, "second"); memory.Values[Key + ".g0"] = "broken"; memory.Values[Key + ".g1"] = "broken"; MustFail(() => Read(store)); MustFail(() => Save(store, "unsafe")); });
Run("Read-back failure does not advance commit", (memory, store) => { Save(store, "old"); memory.AfterWrite = key => { if (key.EndsWith(".g1")) memory.Values[key] = "truncated"; }; MustFail(() => Save(store, "new")); Check(Read(store) == "old"); });
Run("Oversize document preserves existing generation", (memory, store) => { Save(store, "old"); MustFail(() => store.WriteAsync("autosave", new byte[512 * 1024 + 1], default)); Check(Read(store) == "old"); });
Run("Invalid slot cannot escape namespace", (memory, store) => MustFail(() => store.WriteAsync("../autosave", new byte[] { 1 }, default)));
Run("Cancellation before write leaves storage empty", (memory, store) => { using var c = new CancellationTokenSource(); c.Cancel(); MustFail(() => Save(store, "new", c.Token)); Check(memory.Values.Count == 0); });

var failed = results.Count(result => (string)result.Attribute("result") == "Failed");
var report = new XElement("test-run", new XAttribute("name", "Standalone local-store harness (NOT Unity EditMode/PlayMode)"), new XAttribute("total", results.Count), new XAttribute("passed", results.Count - failed), new XAttribute("failed", failed), new XAttribute("result", failed == 0 ? "Passed" : "Failed"), results);
var reportPath = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
report.Save(reportPath);
Console.WriteLine(report);
Environment.ExitCode = failed == 0 ? 0 : 1;

sealed class MemoryStorage : ILocalSaveKeyValue
{
    public Dictionary<string, string> Values = new Dictionary<string, string>();
    public string FailureSuffix;
    public Action<string> AfterWrite;
    public string Read(string key) => Values.TryGetValue(key, out var value) ? value : null;
    public void Write(string key, string value)
    {
        if (FailureSuffix != null && key.EndsWith(FailureSuffix)) throw new IOException("Injected platform write failure");
        Values[key] = value;
        AfterWrite?.Invoke(key);
    }
}
