// Isolated SQL regression runner. Never constructs API or generation services.
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Data;
using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Helpers;
using TouchTypingTrainerBackend.Repositories;
using TouchTypingTrainerBackend.Services;
const string original = "TypingTutorial", copy = "TypingTutorial_ProfileDiag_20261113";
string Connection(string db) => new SqlConnectionStringBuilder { DataSource=@"(localdb)\mssqllocaldb", InitialCatalog=db, IntegratedSecurity=true, TrustServerCertificate=true }.ConnectionString;
async Task<string> Scalar(string db,string sql) { await using var c=new SqlConnection(Connection(db)); await c.OpenAsync(); await using var cmd=new SqlCommand(sql,c); return Convert.ToString(await cmd.ExecuteScalarAsync())??""; }
string Hash(string s)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
async Task<Dictionary<string,string>> Fingerprints(string db) {
 var result=new Dictionary<string,string>();
 await using var c=new SqlConnection(Connection(db)); await c.OpenAsync();
 var tables=new List<string>();
 await using(var cmd=new SqlCommand("SELECT QUOTENAME(SCHEMA_NAME(schema_id))+'.'+QUOTENAME(name) FROM sys.tables ORDER BY object_id",c))
 await using(var r=await cmd.ExecuteReaderAsync()){while(await r.ReadAsync())tables.Add(r.GetString(0));}
 foreach(var t in tables) result[t]=Hash(await Scalar(db,$"SELECT (SELECT * FROM {t} FOR JSON PATH, INCLUDE_NULL_VALUES)"));
 return result;
}
// Explicit opt-in; all write connections are hard-coded to the isolated copy.
if(args.Length!=1 || args[0] is not ("--baseline" or "--fixed")) throw new Exception("Use --baseline or --fixed");
bool fixedRun=args[0]=="--fixed";
void Check(bool condition,string message) { if(!condition) throw new Exception(message); }
const string moduleSql="SELECT s.name SchemaName,o.name,m.definition FROM sys.sql_modules m JOIN sys.objects o ON o.object_id=m.object_id JOIN sys.schemas s ON s.schema_id=o.schema_id ORDER BY s.name,o.name FOR JSON PATH";
string stateFile=Path.Combine(AppContext.BaseDirectory,"baseline-state.json");
var before=await Fingerprints(original);
var originalModules=Hash(await Scalar(original,moduleSql));
await using var target=new SqlConnection(Connection(copy)); await target.OpenAsync();
await using(var cmd=new SqlCommand("SELECT DB_NAME(),CONVERT(nvarchar(128),@@SERVERNAME),DB_ID('TypingTutorial_ProfileDiag_20261113')",target))
await using(var reader=await cmd.ExecuteReaderAsync()) {
 Check(await reader.ReadAsync() && reader.GetString(0)==copy && !reader.IsDBNull(2),"Wrong/missing isolated database");
 Check(reader.GetString(1).StartsWith(@"DESKTOP-VTVP54A\LOCALDB#",StringComparison.OrdinalIgnoreCase),"Unexpected server");
 Console.WriteLine($"Verified deployment target {reader.GetString(0)} on {reader.GetString(1)}");
}
if(!fixedRun) File.WriteAllText(stateFile,JsonSerializer.Serialize(new {Data=before,Modules=originalModules}));
else {
 using var baseline=JsonDocument.Parse(File.ReadAllText(stateFile));
 var data=baseline.RootElement.GetProperty("Data").Deserialize<Dictionary<string,string>>()!;
 Check(data.Count==before.Count && data.All(p=>before.GetValueOrDefault(p.Key)==p.Value),"Original changed since baseline");
 Check(baseline.RootElement.GetProperty("Modules").GetString()==originalModules,"Original modules changed since baseline");
 var source=File.ReadAllText(Path.GetFullPath("../TouchTypingTrainerDb/Sprocs/adaptive/ReplaceRegularSkillProfile.sql"));
 foreach(var batch in Regex.Split(source,@"^\s*GO\s*$",RegexOptions.Multiline|RegexOptions.IgnoreCase).Where(b=>!string.IsNullOrWhiteSpace(b))) {
  await using var cmd=new SqlCommand(batch,target); await cmd.ExecuteNonQueryAsync();
 }
 Console.WriteLine("Deployed guarded conversions to isolated database only.");
}
var copyBefore=await Fingerprints(copy);
var user=await Scalar(copy,"SELECT TOP(1) r.UserFID FROM dbo.TypingSessionContext s JOIN dbo.UserResult r ON r.UserResult_UID=s.UserResultId WHERE s.Id IN(13,14) GROUP BY r.UserFID HAVING COUNT(*)=2");
Check(!string.IsNullOrWhiteSpace(user),"Session scope mismatch");
await using var helper=new SprocHelper(Connection(copy));
var telemetry=new TypingTelemetryRepository(helper);
var statistics=new SkillStatisticsRepository(helper);
var page=await telemetry.GetRegularTypingTelemetryBatchAsync(user,1);
Check(page.Sessions.Count==2 && page.Sessions.Sum(s=>s.Events.Count)==1398,"Unexpected telemetry");
foreach(var session in page.Sessions) {
 Check(session.Session.Id is 13 or 14 && session.Events.Count==699,"Unexpected session");
 Check(session.Events.Count(e=>e.ExpectedCharacter=="\u043e" && e.ActualCharacter=="\u0430")==1,"Missing intentional error");
}
var profile=new SkillProfileBuilder().Build(new[]{new ErrorAnalyzer().Analyze(page)});
var actual=JsonSerializer.Serialize(profile);
var small=JsonSerializer.Serialize(new AggregatedSkillProfile(1,1,new[]{new SourceSkillProfile(0,1,
 new[]{new AggregatedCharacterSkill("a",1,0,1)},Array.Empty<AggregatedCombinationSkill>(),Array.Empty<AggregatedCharacterConfusion>())}));
var expected=int.Parse(await Scalar(copy,"SELECT ISNULL((SELECT TOP(1) Id FROM dbo.SkillProfileSnapshot WHERE UserId=(SELECT r.UserFID FROM dbo.UserResult r JOIN dbo.TypingSessionContext s ON s.UserResultId=r.UserResult_UID WHERE s.Id=13) AND LayoutId=1 ORDER BY CreatedAt DESC,Id DESC),0)"));
async Task<(int Number,string Message)> Call(string json,int snapshot,bool transaction=true) {
 await using var c=new SqlConnection(Connection(copy));await c.OpenAsync();
 if(transaction) {await using var begin=new SqlCommand("BEGIN TRANSACTION",c);await begin.ExecuteNonQueryAsync();}
 try {
  await using var cmd=new SqlCommand("dbo.ReplaceRegularSkillProfile",c){CommandType=CommandType.StoredProcedure};
  cmd.Parameters.Add(new SqlParameter("@UserId",SqlDbType.NVarChar,450){Value=user});
  cmd.Parameters.AddWithValue("@LayoutId",1);cmd.Parameters.AddWithValue("@AlgorithmVersion","1");
  cmd.Parameters.Add(new SqlParameter("@ProfileJson",SqlDbType.NVarChar,-1){Value=json});cmd.Parameters.AddWithValue("@ExpectedSnapshotId",snapshot);
  await using var r=await cmd.ExecuteReaderAsync();Check(await r.ReadAsync() && r.GetInt32(r.GetOrdinal("SnapshotId"))>0,"Missing persistence result");
  _=r.GetDateTime(r.GetOrdinal("PersistedAt"));return (0,"OK");
 } catch(SqlException e) { return(e.Number,e.Message); }
 finally {await using var rollback=new SqlCommand("IF @@TRANCOUNT>0 ROLLBACK TRANSACTION",c);await rollback.ExecuteNonQueryAsync();}
}
var cases=new List<(string Name,string Json,bool Valid,bool Large)> {
 ("small valid",small,true,false),
 ("empty valid","{\"LayoutId\":null,\"ContributingSessionCount\":0,\"Sources\":[]}",true,false),
 ("actual large arrays and objects",actual,true,true),
 ("valid object with large whitespace",small.Replace("\"ResultType\"",new string(' ',5000)+"\"ResultType\""),true,true),
 ("malformed JSON","{",false,false),("root array","[]",false,false),
 ("missing property",small.Replace("\"ContributingSessionCount\":1,", ""),false,false),
 ("duplicate property",small.Insert(1,"\"LayoutId\":1,"),false,false),
 ("unknown property",small.Insert(1,"\"Extra\":0,"),false,false),
 ("wrong array type",small.Replace("\"Combinations\":[]","\"Combinations\":{}"),false,false),
 ("scalar array element",small.Replace("\"Sources\":[{","\"Sources\":[0,{"),false,false),
 ("numeric string",small.Replace("\"TotalAttempts\":1","\"TotalAttempts\":\"1\""),false,false),
 ("negative counter",small.Replace("\"TotalAttempts\":1","\"TotalAttempts\":-1"),false,false),
 ("fractional counter",small.Replace("\"TotalAttempts\":1","\"TotalAttempts\":1.5"),false,false),
 ("integer overflow",small.Replace("\"TotalAttempts\":1","\"TotalAttempts\":2147483648"),false,false),
 ("float overflow",small.Replace("\"ErrorRate\":0","\"ErrorRate\":1e400"),false,false),
 ("rate mismatch",small.Replace("\"ErrorRate\":0","\"ErrorRate\":0.5"),false,false),
 ("invalid source",small.Replace("\"ResultType\":0","\"ResultType\":3"),false,false),
 ("layout mismatch",small.Replace("\"LayoutId\":1","\"LayoutId\":2"),false,false),
 ("invalid large object",small.Replace("\"TotalAttempts\":1","\"TotalAttempts\":{\"x\":\""+new string('x',5000)+"\"}"),false,true),
 ("invalid large string",small.Replace("\"ErrorRate\":0","\"ErrorRate\":\""+new string('x',5000)+"\""),false,true)
};
foreach(var length in new[]{3999,4000,4001,8001}) {
 // A zero rate with a long fractional tail is valid up to the conversion bound.
 cases.Add(($"rate numeric length {length}",small.Replace("\"ErrorRate\":0","\"ErrorRate\":0."+new string('0',length-2)),length<=4000,length>4000));
 cases.Add(($"integer numeric length {length}",small.Replace("\"TotalAttempts\":1","\"TotalAttempts\":1"+new string('0',length-1)),false,length>4000));
}
var results=new Dictionary<string,int>();
foreach(var test in cases) {
 var result=await Call(test.Json,expected);results[test.Name]=result.Number;
 if(fixedRun) Check(result.Number==(test.Valid?0:50000),$"Unexpected result for {test.Name}: {result}");
 else Check(result.Number==(test.Valid?0:50000) || test.Json.Length>4000 && result.Number==8152,$"Unexpected baseline for {test.Name}: {result}");
 Console.WriteLine($"PASS {test.Name}: {(fixedRun?"fixed":"original")} SQL={result.Number}");
}
if(!fixedRun)File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"baseline-results.json"),JsonSerializer.Serialize(results));
else {
 var baseline=JsonSerializer.Deserialize<Dictionary<string,int>>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"baseline-results.json")))!;
 Console.WriteLine("Behavior comparisons="+results.Count+"; changed outcomes="+string.Join(", ",results.Where(p=>baseline[p.Key]!=p.Value).Select(p=>$"{p.Key} {baseline[p.Key]}->{p.Value}")));
}
// Existing SQL suite covers source isolation, stale tokens, strict JSON rules,
// ambient transactions, and rollback after an injected write failure.
var suite=File.ReadAllText(Path.GetFullPath("../TouchTypingTrainerDb/Validation/ReplaceRegularSkillProfile.sql"));
int sqlPasses=0;target.InfoMessage+=(_,e)=>{foreach(SqlError error in e.Errors)if(error.Message.StartsWith("PASS scenario"))sqlPasses++;};
await using(var cmd=new SqlCommand(suite,target){CommandTimeout=120})await cmd.ExecuteNonQueryAsync();
Check(sqlPasses==46,"Existing SQL suite did not complete");Console.WriteLine("Existing SQL scenarios passed="+sqlPasses);
var afterTests=await Fingerprints(copy);Check(copyBefore.All(p=>afterTests.GetValueOrDefault(p.Key)==p.Value),"Test fixtures changed copy data");
if(fixedRun) {
 // Hold the exact production application lock on a second connection.
 await using(var owner=new SqlConnection(Connection(copy))) {
  await owner.OpenAsync();
  await using(var cmd=new SqlCommand("BEGIN TRANSACTION; DECLARE @r int,@resource nvarchar(255)=N'RegularSkillProfile:'+CONVERT(varchar(64),HASHBYTES('SHA2_256',@user+N':1'),2); EXEC @r=sys.sp_getapplock @Resource=@resource,@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=0; SELECT @r;",owner)) {
   cmd.Parameters.Add(new SqlParameter("@user",SqlDbType.NVarChar,450){Value=user});Check(Convert.ToInt32(await cmd.ExecuteScalarAsync())>=0,"Could not hold fixture lock");
  }
  var blocked=await Call(small,expected,false);
  Check(blocked.Number==50000 && blocked.Message.Contains("Could not acquire profile replacement lock"),"Lock protection failed");
  await using var rollback=new SqlCommand("ROLLBACK TRANSACTION",owner);await rollback.ExecuteNonQueryAsync();
 }
 Console.WriteLine("PASS competing application lock rejected replacement");
 var rebuilder=new RegularSkillProfileRebuilder(telemetry,statistics,new ErrorAnalyzer(),new SkillProfileBuilder());
 var result=await rebuilder.RebuildAsync(user,1,"1");
 Check(result.Status==RegularSkillProfileRebuildStatus.Persisted && result.SnapshotId>0,"Rebuild did not persist");
 var snapshots=await statistics.GetSkillProfileSnapshotsAsync(user,1);var snapshot=snapshots.First();
 Check(snapshot.Id==result.SnapshotId && snapshot.AlgorithmVersion=="1" && snapshot.ProfileData==actual && snapshot.CreatedAt==result.PersistedAt,"Snapshot contract mismatch");
 var decoded=JsonSerializer.Deserialize<AggregatedSkillProfile>(snapshot.ProfileData)!;
 Check(JsonSerializer.Serialize(decoded)==actual,"Snapshot JSON roundtrip failed");
 var chars=(await statistics.GetUserCharacterSkillsAsync(user,1)).Where(x=>x.SourceType is 1 or 2).ToList();
 var combos=(await statistics.GetUserCombinationSkillsAsync(user,1)).Where(x=>x.SourceType is 1 or 2).ToList();
 var confusions=(await statistics.GetUserCharacterConfusionsAsync(user,1)).Where(x=>x.SourceType is 1 or 2).ToList();
 Check(chars.Count==profile.Sources.Sum(s=>s.Characters.Count) && combos.Count==profile.Sources.Sum(s=>s.Combinations.Count) && confusions.Count==profile.Sources.Sum(s=>s.Confusions.Count),"Projection counts mismatch");
 foreach(var source in profile.Sources) {
  byte type=(byte)(source.ResultType+1);
  foreach(var x in source.Characters)Check(chars.Any(y=>y.SourceType==type && y.Character==x.Character && y.TotalAttempts==x.TotalAttempts && y.ErrorCount==x.ErrorCount && y.AverageLatencyMs==null && y.DifficultyScore==null),"Character counters mismatch");
  foreach(var x in source.Combinations)Check(combos.Any(y=>y.SourceType==type && y.Combination==x.Bigram && y.TotalAttempts==x.TotalOccurrences && y.ErrorCount==x.ErrorOccurrences && y.AverageLatencyMs==null && y.DifficultyScore==null),"Combination counters mismatch");
  foreach(var x in source.Confusions)Check(confusions.Any(y=>y.SourceType==type && y.ExpectedCharacter==x.ExpectedCharacter && y.ActualCharacter==x.ActualCharacter && y.Count==x.Count),"Confusion counters mismatch");
 }
 Check(confusions.Where(x=>x.ExpectedCharacter=="\u043e" && x.ActualCharacter=="\u0430").Sum(x=>x.Count)==2,"Intentional confusion count mismatch");
 var stale=await Call(actual,expected);Check(stale.Number==50000 && stale.Message.Contains("Stale ExpectedSnapshotId"),"Stale token protection failed");
 Console.WriteLine($"Rebuild committed SnapshotId={result.SnapshotId} version={snapshot.AlgorithmVersion} sessions={decoded.ContributingSessionCount}; regular projections characters={chars.Count}, combinations={combos.Count}, confusions={confusions.Count}; intentional confusion total=2");
}
var after=await Fingerprints(original);
Check(before.Count==after.Count && before.All(p=>after.GetValueOrDefault(p.Key)==p.Value),"Original table data changed");
Check(originalModules==Hash(await Scalar(original,moduleSql)),"Original modules changed");
foreach(var db in new[]{original,copy}) {
 foreach(var id in new[]{13,14})Check(await Scalar(db,$"SELECT COUNT(*) FROM dbo.TypingEvent WHERE TypingSessionContextId={id}")=="699","Telemetry changed");
 Check(await Scalar(db,"SELECT COUNT(*) FROM dbo.UserResult WHERE UserResult_UID IN(16,17)")=="2","Results missing");
 Check(await Scalar(db,"SELECT COUNT(*) FROM dbo.AdaptiveExerciseBatch")=="0","Adaptive batches present");
}
Console.WriteLine("PASS original all-table data and modules unchanged; both databases retain telemetry/results; adaptive batches=0; no generation services constructed.");
