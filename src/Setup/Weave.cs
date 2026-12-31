using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Works on the original libraries of the player's own game. Never redistribute the result.
static class Weave {
    internal const string Assembly="Assembly-UnityScript.dll";
    internal static readonly Dictionary<string,string> Expected=new Dictionary<string,string> {
        {"dnftm.exe","6FB24AA173EBB0D1797D0C5FAC4C1538200679B653FF9561039EB378E51ECAFB"},
        {"dnftm_Data/Managed/"+Assembly,"EACC7EA5AF517044D972822EEA2E1F67AF109369B1CDE3E77F417032EACD5AAA"},
        {"dnftm_Data/Managed/Assembly-CSharp-firstpass.dll","59C6C143E87E4A2CA09D4A5E0BA312473736E6AFA8F520F900C163681C906511"},
        {"dnftm_Data/Managed/Assembly-CSharp.dll","8EAF1C5CAAF5347B9C73F7968E9EB1D1DF31B14F137FB0EB0603A1D584CF5A04"}
    };
    public static void Check(string dir) {
        foreach(var f in Expected) {
            var path=Path.Combine(dir,f.Key);
            using(var h=SHA256.Create())
            using(var s=File.OpenRead(path)) {
                if(BitConverter.ToString(h.ComputeHash(s)).Replace("-","")!=f.Value)
                    throw new InvalidDataException("This version requires the unmodified Windows game build 4480036. Mismatch: "+path);
            }
        }
    }

    static MethodDefinition Target(ModuleDefinition lib,string type,string method,int n) {
        var t=lib.GetType(type);
        var m=t.Methods.Single(x=>x.Name==method && x.Parameters.Count==n);
        return m;
    }
    static MethodReference Link(ModuleDefinition game,ModuleDefinition mod,string name,int n) {
        return game.ImportReference(Target(mod,"DoNotFeedTheAccess.Hooks",name,n));
    }
    static void Patch(ModuleDefinition game,ModuleDefinition mod) {
        var start=Target(game,"ResolutionManager","Start",0);
        var il=start.Body.GetILProcessor();
        il.InsertBefore(start.Body.Instructions[0],il.Create(OpCodes.Call,Link(game,mod,"Boot",0)));
        Console.WriteLine("Linked "+start.FullName);
        int clicks=0, keys=0, edges=0, timers=0, endings=0;
        foreach(var type in game.GetTypes()) foreach(var m in type.Methods) {
            if(!m.HasBody) continue;
            foreach(var ins in m.Body.Instructions) {
                var call=ins.Operand as MethodReference;
                if(call==null)continue;
                if(call.Name=="getUnscaledDelta" && call.DeclaringType.Name=="main" &&
                    (((type.Name=="PhoneController" || type.Name=="DoorConversationController") && m.Name=="waitingResponse") ||
                    (type.Name=="ChatConversation" && m.Name=="Update" && ins.Next!=null && ins.Next.Next!=null &&
                    ins.Next.Next.Operand is FieldReference && ((FieldReference)ins.Next.Next.Operand).Name=="lastSelect"))) {
                    ins.OpCode=OpCodes.Call;
                    ins.Operand=Link(game,mod,"DecisionStep",1);
                    timers++;
                    continue;
                }
                if(ins.OpCode!=OpCodes.Call)continue;
                if(call.DeclaringType.FullName=="UnityEngine.Input") {
                    if(call.Name.StartsWith("GetMouseButton",StringComparison.Ordinal) && m.Name.StartsWith("OnMouse",StringComparison.Ordinal)) {
                        ins.Operand=Link(game,mod,call.Name,1);
                        clicks++;
                    }
                    if(type.Name=="EndController" && m.Name=="Update" && call.Name=="GetMouseButtonDown") {
                        ins.Operand=Link(game,mod,"EpilogueClick",1);
                        endings++;
                    }
                    if(type.Name=="moveScreen" && m.Name=="Update" && call.Name=="get_mousePosition") {
                        ins.Operand=Link(game,mod,"EdgeMouse",0);
                        edges++;
                    }
                    if(type.Name=="ShortcutsController" && call.Name=="GetKeyDown") {
                        ins.Operand=Link(game,mod,"Shortcut",1);
                        keys++;
                    }
                }
#if TEST
                if(call.FullName=="System.String UnityEngine.Application::get_persistentDataPath()")
                    ins.Operand=Link(game,mod,"TestSave",0);
                if(call.DeclaringType.FullName=="UnityEngine.PlayerPrefs")
                    ins.Operand=game.ImportReference(Target(mod,"DoNotFeedTheAccess.TestPrefs",call.Name,call.Parameters.Count));
#endif
            }
        }
        if(timers!=3)throw new InvalidDataException("Unexpected decision time paths "+timers);
        if(endings!=1 || clicks!=160 || keys!=8 || edges!=3) throw new InvalidDataException("Unexpected input path count "+clicks+" "+keys);
        Console.WriteLine("Linked {0} pointer calls and {1} keyboard calls",clicks,keys);
#if TEST
        var award=Target(game,"main","setAchievement",1);
        award.Body.GetILProcessor().InsertBefore(award.Body.Instructions[0],Instruction.Create(OpCodes.Ret));
        Console.WriteLine("Development only: private saves and preferences, no achievement submission.");
#endif
    }

    static void PatchTiles(ModuleDefinition game,ModuleDefinition mod) {
        int arrows=0, buttons=0;
        foreach(var type in game.GetTypes())foreach(var method in type.Methods) {
            if(!method.HasBody)continue;
            foreach(var op in method.Body.Instructions) {
                var call=op.Operand as MethodReference;
                if(call==null || op.OpCode!=OpCodes.Call)continue;
                if(call.DeclaringType.FullName=="UnityEngine.Input") {
                    if(type.Name=="Minigame2048Controller" && method.Name=="Update" && call.Name=="GetKey") {
                        op.Operand=Link(game,mod,"BoardArrow",1);arrows++;
                    } else if(type.Name=="Minigame2048Restart" && method.Name=="OnMouseOver" && call.Name=="GetMouseButtonUp") {
                        op.Operand=Link(game,mod,"GetMouseButtonUp",1);buttons++;
                    }
                }
#if TEST
                if(call.DeclaringType.FullName=="UnityEngine.PlayerPrefs")
                    op.Operand=game.ImportReference(Target(mod,"DoNotFeedTheAccess.TestPrefs",call.Name,call.Parameters.Count));
#endif
            }
        }
        if(arrows!=4 || buttons!=1)throw new InvalidDataException("Unexpected minigame inputs");
    }

    // The originals are kept outside the Managed folder. The libraries they
    // refer to are looked up in the folder given here.
    internal static void Write(string source,Stream destination,string plugin,string libraries) {
        using(var resolver=new DefaultAssemblyResolver()) {
            resolver.AddSearchDirectory(libraries);
            resolver.AddSearchDirectory(Path.GetDirectoryName(plugin));
            var opts=new ReaderParameters {AssemblyResolver=resolver};
            using(var mod=ModuleDefinition.ReadModule(plugin,opts))
            using(var game=ModuleDefinition.ReadModule(source,opts)) {
                // In this build the UnityScript module name has no .dll suffix.
                // The caller has already checked the exact file fingerprints.
                string library=Path.GetFileName(source);
                if(library=="Assembly-CSharp.dll")PatchTiles(game,mod);
                else if(library==Assembly)Patch(game,mod);
                else throw new InvalidDataException("Unexpected script library "+game.Name);
                game.Write(destination);
            }
        }
    }
#if TEST
    internal static void Apply(string source,string destination,string plugin) {
        using(var output=new FileStream(destination,FileMode.CreateNew,FileAccess.ReadWrite))
            Write(source,output,plugin,Path.GetDirectoryName(source));
    }
    public static void Main(string[] args) {
        Check(args[0]);
        Apply(Path.Combine(args[0],"dnftm_Data/Managed/"+Assembly),args[1],args[2]);
        Apply(Path.Combine(args[0],"dnftm_Data/Managed/Assembly-CSharp.dll"),args[1]+".tiles",args[2]);
    }
#endif
}
