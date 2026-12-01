using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using VrcPlayModeBuildSpeedups;
namespace UnityEngine {
 public class Object {
  public bool destroyed; public static void DestroyImmediate(Object o) { o.destroyed=true; }
  // Unity treats a destroyed object as null; production code relies on that.
  static bool IsNull(Object o)=>ReferenceEquals(o,null)||o.destroyed;
  public static bool operator==(Object a,Object b)=>IsNull(a)&&IsNull(b)||(!IsNull(a)&&!IsNull(b)&&ReferenceEquals(a,b));
  public static bool operator!=(Object a,Object b)=>!(a==b);
  public override bool Equals(object o)=>o is Object x&&ReferenceEquals(this,x);
  public override int GetHashCode()=>System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
 }
 public class MonoBehaviour : Object { public string name="fixture"; }
 public class Animator : MonoBehaviour { public Object runtimeAnimatorController = new Object(); }
 public class GameObject : Object {
  public string name="avatar"; public List<MonoBehaviour> components=new List<MonoBehaviour>();
  public T[] GetComponentsInChildren<T>(bool ignored) where T:MonoBehaviour => components.OfType<T>().Where(c=>!c.destroyed).ToArray();
  public T GetComponent<T>() where T:MonoBehaviour => components.OfType<T>().FirstOrDefault(c=>!c.destroyed);
  public MonoBehaviour GetComponent(Type type)=>components.FirstOrDefault(c=>!c.destroyed&&type.IsInstanceOfType(c));
 }
 public static class Debug { public static List<string> Logs=new List<string>(); public static void Log(string x)=>Logs.Add(x); public static void LogWarning(string x)=>Logs.Add(x); public static void LogError(string x)=>Logs.Add(x); }
 public static class JsonUtility { static System.Text.Json.JsonSerializerOptions options=new(){IncludeFields=true}; public static string ToJson<T>(T x)=>System.Text.Json.JsonSerializer.Serialize(x,options); public static T FromJson<T>(string x){try{return System.Text.Json.JsonSerializer.Deserialize<T>(x,options);}catch(System.Text.Json.JsonException e){throw new ArgumentException(e.Message);}} }
}
namespace UnityEditor {
 public class InitializeOnLoadAttribute:Attribute{}
 public class MenuItem:Attribute { public MenuItem(string path,bool validate=false){} }
 public enum PlayModeStateChange { ExitingEditMode, EnteredPlayMode, EnteredEditMode }
 public static class EditorApplication { public static bool isPlayingOrWillChangePlaymode=true; public static Action<PlayModeStateChange> playModeStateChanged; }
 public static class EditorPrefs { public static Dictionary<string,bool> Values=new(); public static bool GetBool(string key,bool fallback)=>Values.GetValueOrDefault(key,fallback); public static void SetBool(string key,bool value)=>Values[key]=value; }
 public static class SessionState { public static Dictionary<string,string> Values=new(); public static string GetString(string key,string fallback)=>Values.GetValueOrDefault(key,fallback); public static void SetString(string key,string value)=>Values[key]=value; }
 public static class Menu { public static void SetChecked(string path,bool value){} }
}
namespace VRC.SDKBase.Editor.BuildPipeline { public interface IVRCSDKPreprocessAvatarCallback { int callbackOrder {get;} bool OnPreprocessAvatar(UnityEngine.GameObject avatar); } }
namespace Anatawa12.AvatarOptimizer { public class RemoveMeshByBlendShape:UnityEngine.MonoBehaviour{} public class TraceAndOptimize:UnityEngine.MonoBehaviour{} }
namespace dev.limitex.avatar.compressor { public class TextureCompressor:UnityEngine.MonoBehaviour{} }
namespace UnknownOptimization { public class Plugin {} }
namespace Prefabulous.Universal { public class TwistBones:UnityEngine.MonoBehaviour{} }
namespace jp.lilxyzw { public class Inventory:UnityEngine.MonoBehaviour{} }
namespace nadena.dev.ndmf.VRChat {
 public class Context { public bool Throw; public bool Successful {get;set;}=true; public int Finishes; public void Finish(){Finishes++;if(Throw)throw new Exception("fixture finish error");} }
 public class ContextHolder:UnityEngine.MonoBehaviour { public object context=new Context(); }
}
public class OverloadedFinishContext { public bool Successful {get;set;}=true; public int Finishes; public void Finish(){Finishes++;} public void Finish(bool x){} }
public class ArgFinishContext { public bool Successful {get;set;}=true; public void Finish(bool x){} }
public class NonBoolSuccessContext { public int Successful {get;set;}=1; public void Finish(){} }
static class ReviewTests {
  static nadena.dev.ndmf.VRChat.Context Ctx(nadena.dev.ndmf.VRChat.ContextHolder h)=>(nadena.dev.ndmf.VRChat.Context)h.context;
  static int Logged(string text)=>UnityEngine.Debug.Logs.Count(l=>l.Contains(text));
 static int count; static void Check(bool ok,string label){if(!ok)throw new Exception(label);count++;Console.WriteLine("PASS "+label);}
 static UnityEngine.GameObject Avatar(params UnityEngine.MonoBehaviour[] components){var a=new UnityEngine.GameObject();a.components.AddRange(components);return a;}
 static void Main(){
  var warningCount=UnityEngine.Debug.Logs.Count;
  SkipNdmfOptimizingInPlayMode.WarnForUnverifiedPlugins(new[]{typeof(UnknownOptimization.Plugin),typeof(UnknownOptimization.Plugin),typeof(Prefabulous.Universal.TwistBones)});
  SkipNdmfOptimizingInPlayMode.WarnForUnverifiedPlugins(new[]{typeof(UnknownOptimization.Plugin)});
  Check(UnityEngine.Debug.Logs.Count==warningCount+1&&UnityEngine.Debug.Logs.Last().Contains("Unverified NDMF plugin"),"unknown exported plugin warns once without blocking known plugins or configuring resolver");
  var removal=new Anatawa12.AvatarOptimizer.RemoveMeshByBlendShape();var optimize=new Anatawa12.AvatarOptimizer.TraceAndOptimize();
  new SkipOptimizersInPlayMode().OnPreprocessAvatar(Avatar(removal,optimize));
  Check(!removal.destroyed&&optimize.destroyed,"mesh removal retained independently of shape overrides, inversion and weights");
  var holder=new nadena.dev.ndmf.VRChat.ContextHolder();var twist=new Prefabulous.Universal.TwistBones();var a=Avatar(holder,twist);
  new CaptureNdmfOptimizingBlocker().OnPreprocessAvatar(a);twist.destroyed=true;
  new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(a);
  Check(Ctx(holder).Finishes==0&&!holder.destroyed,"early blocker survives component deletion in Transforming");
  var inventory=new jp.lilxyzw.Inventory();holder=new nadena.dev.ndmf.VRChat.ContextHolder();a=Avatar(holder,inventory);
  new CaptureNdmfOptimizingBlocker().OnPreprocessAvatar(a);inventory.destroyed=true;new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(a);
  Check(Ctx(holder).Finishes==0,"lilycal removal cannot evade early blocker");
  holder=new nadena.dev.ndmf.VRChat.ContextHolder();a=Avatar(holder);new CaptureNdmfOptimizingBlocker().OnPreprocessAvatar(a);
  var discoveryWarnings=Logged("Plugin discovery unavailable");
  Check(new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(a)&&holder.destroyed&&Ctx(holder).Finishes==1,"unblocked build still finishes once");
  Check(Logged("Plugin discovery unavailable")==discoveryWarnings+1,"missing plugin discovery warns instead of passing silently");
  holder=new nadena.dev.ndmf.VRChat.ContextHolder();Ctx(holder).Throw=true;
  Check(!new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(Avatar(holder))&&!holder.destroyed,"partially failed Finish reports failure and retains holder");
  var strip=new dev.limitex.avatar.compressor.TextureCompressor();removal=new Anatawa12.AvatarOptimizer.RemoveMeshByBlendShape();optimize=new Anatawa12.AvatarOptimizer.TraceAndOptimize();
  var optLogStart=UnityEngine.Debug.Logs.Count;new SkipOptimizersInPlayMode().OnPreprocessAvatar(Avatar(strip,removal,optimize));
  var added=UnityEngine.Debug.Logs.Skip(optLogStart).ToList();
  Check(strip.destroyed&&optimize.destroyed&&!removal.destroyed&&added.Any(l=>l.Contains("AAO stays active because of RemoveMeshByBlendShape"))&&!added.Any(l=>l.Contains("AAO stays active")&&l.Contains("TraceAndOptimize")),"texture compressor stripped; removed optimizer not reported as remaining AAO");
  UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode=false;
  holder=new nadena.dev.ndmf.VRChat.ContextHolder();twist=new Prefabulous.Universal.TwistBones();a=Avatar(holder,twist);new CaptureNdmfOptimizingBlocker().OnPreprocessAvatar(a);twist.destroyed=true;
  UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode=true;new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(a);
  Check(Ctx(holder).Finishes==1,"blocker capture is skipped outside play mode");
  holder=new nadena.dev.ndmf.VRChat.ContextHolder();Ctx(holder).Successful=false;
  Check(!new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(Avatar(holder))&&holder.destroyed,"unsuccessful NDMF build still finishes and reports failure");
  holder=new nadena.dev.ndmf.VRChat.ContextHolder();var overloaded=new OverloadedFinishContext();holder.context=overloaded;
  Check(new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(Avatar(holder))&&overloaded.Finishes==1&&holder.destroyed,"overloaded Finish resolves the parameterless method");
  foreach(var odd in new object[]{new ArgFinishContext(),new NonBoolSuccessContext()}){
   holder=new nadena.dev.ndmf.VRChat.ContextHolder();holder.context=odd;var warned=Logged("NDMF internals changed");
   Check(new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(Avatar(holder))&&!holder.destroyed&&Logged("NDMF internals changed")==warned+1,"unexpected NDMF "+odd.GetType().Name+" falls back to the optimizing phase");
  }
  var before=UnityEngine.Debug.Logs.Count;new SkipNdmfOptimizingInPlayMode().OnPreprocessAvatar(Avatar(new Prefabulous.Universal.TwistBones()));
  Check(UnityEngine.Debug.Logs.Count==before,"inactive NDMF does not emit blocker logs");
  UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode=false;optimize=new Anatawa12.AvatarOptimizer.TraceAndOptimize();new SkipOptimizersInPlayMode().OnPreprocessAvatar(Avatar(optimize));
  Check(!optimize.destroyed,"upload retains optimizer");
  UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode=true;
  PlayModeBuildTimer.Enabled=true;UnityEditor.EditorApplication.playModeStateChanged(UnityEditor.PlayModeStateChange.ExitingEditMode);
  foreach(var mark in PlayModeBuildTimer.Marks) PlayModeBuildTimer.Mark(mark.order);
  foreach(var mark in PlayModeBuildTimer.Marks) PlayModeBuildTimer.Mark(mark.order);
  const string key="VrcPlayModeBuildSpeedups.PlayModeBuildTimer.Session";
  var timing=UnityEngine.JsonUtility.FromJson<PlayModeBuildTimer.TimingState>(UnityEditor.SessionState.GetString(key,""));
  Check(timing.avatars==2&&timing.buildTotal==timing.durations.Sum(),"multiple avatar aggregate agrees with stage sum");
  UnityEditor.EditorApplication.playModeStateChanged=null;
  UnityEditor.EditorApplication.playModeStateChanged += PlayModeBuildTimer.OnPlayModeState;
  UnityEditor.EditorApplication.playModeStateChanged(UnityEditor.PlayModeStateChange.EnteredPlayMode);
  Check(UnityEngine.Debug.Logs.Last().Contains("avatar builds 2, total")&&UnityEditor.SessionState.GetString(key,"x")=="","simulated static reload reads saved timing and clears finished session");
  foreach(var bad in new[]{"{}","not-json"}){
   UnityEditor.SessionState.SetString(key,bad);var entered=Logged("Entered play mode");
   PlayModeBuildTimer.Mark(PlayModeBuildTimer.Marks[0].order);PlayModeBuildTimer.OnPlayModeState(UnityEditor.PlayModeStateChange.EnteredPlayMode);
   Check(Logged("Entered play mode")==entered,"malformed timer state "+bad+" is ignored without throwing");
  }
  UnityEditor.EditorApplication.playModeStateChanged(UnityEditor.PlayModeStateChange.EnteredEditMode);
  Check(UnityEditor.SessionState.GetString(key,"x")=="","returning to edit mode clears timer state");
  Console.WriteLine("PASS "+count+" production speedups checks with Unity/NDMF doubles.");
 }
}
