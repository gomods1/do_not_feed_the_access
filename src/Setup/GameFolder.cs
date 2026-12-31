#if !TEST
using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using Mono.Cecil;

// Adds the mod to the player's own game folder. Two of the game's libraries
// are changed there. Their originals stay in DoNotFeedTheAccess\Original, so an
// update starts from them and removing the mod puts them back.
internal sealed class GameFolder {
    const string Managed=@"dnftm_Data\Managed\";
    const string Plugin="DoNotFeedTheAccess.dll";
    const string Verify=" In Steam, open the game's Properties, Installed Files, and verify the files. Then install the mod again.";
    static readonly string[] Changed={Weave.Assembly,"Assembly-CSharp.dll"};
    enum State {Original,Ours,Unknown}

    readonly string game;
    internal GameFolder(string folder) {
        if(string.IsNullOrWhiteSpace(folder))throw new ArgumentException("A game folder is required.");
        game=Path.GetFullPath(folder).TrimEnd('\\','/');
        if(!File.Exists(In("dnftm.exe")) || !File.Exists(In(Managed+Weave.Assembly)))
            throw new DirectoryNotFoundException("This is not the folder of the game, dnftm.exe or its data is missing. "+game);
    }
    string In(string name) {return Path.Combine(game,name);}
    string Kept(string library) {return In(@"DoNotFeedTheAccess\Original\"+library);}

    static string Hex(byte[] value) {return BitConverter.ToString(value).Replace("-","");}
    static string Digest(string path) {
        using(var hash=SHA256.Create())
        using(var file=File.OpenRead(path))return Hex(hash.ComputeHash(file));
    }
    static string Stock(string library) {return Weave.Expected["dnftm_Data/Managed/"+library];}
    // Any version of the mod links the library to DoNotFeedTheAccess.
    static bool Linked(string path) {
        try {
            using(var library=ModuleDefinition.ReadModule(path))
                return library.AssemblyReferences.Any(r=>r.Name=="DoNotFeedTheAccess");
        } catch(BadImageFormatException) {return false;}
    }
    State Look(string library) {
        string path=In(Managed+library);
        if(!File.Exists(path))return State.Unknown;
        if(Digest(path)==Stock(library))return State.Original;
        return Linked(path)?State.Ours:State.Unknown;
    }
    bool HasOriginal(string library) {
        return File.Exists(Kept(library)) && Digest(Kept(library))==Stock(library);
    }

    void Closed() {
        foreach(var p in Process.GetProcessesByName("dnftm"))using(p) {
            string path;
            try {path=p.MainModule.FileName;}
            catch(Exception) {path=In("dnftm.exe");}
            if(string.Equals(path,In("dnftm.exe"),StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The game is running. Close it and try again.");
        }
    }
    void CheckGame() {
        foreach(var f in Weave.Expected) {
            string name=f.Key.Replace('/','\\'),library=Path.GetFileName(name);
            if(Changed.Contains(library)) {
                var state=Look(library);
                if(state==State.Unknown)
                    throw new InvalidDataException("This version of the mod needs the Windows game build 4480036. Different file "+name+"."+Verify);
                if(state==State.Ours && !HasOriginal(library))
                    throw new InvalidDataException("The game already has the mod, but the original "+library+" is missing."+Verify);
            } else if(!File.Exists(In(name)) || Digest(In(name))!=f.Value)
                throw new InvalidDataException("This version of the mod needs the Windows game build 4480036. Different file "+name+"."+Verify);
        }
    }
    // The list of the mod's files is built into this program.
    int CheckMod() {
        int count=0;
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
        using(var reader=new StreamReader(stream)) {
            string line;
            while((line=reader.ReadLine())!=null) {
                var f=line.Split(new[]{"  "},3,StringSplitOptions.None);
                string name=f[2]==Plugin?Managed+Plugin:f[2];
                var file=new FileInfo(In(name));
                if(!file.Exists || file.Length!=long.Parse(f[1],CultureInfo.InvariantCulture) || Digest(file.FullName)!=f[0])
                    throw new InvalidDataException("A file of the mod is missing or damaged. Unpack the mod again. "+name);
                count++;
            }
        }
        return count;
    }
    // Never leave a half-written library behind.
    static void Put(byte[] bytes,string path) {
        string next=path+".new";
        File.WriteAllBytes(next,bytes);
        if(!File.ReadAllBytes(next).SequenceEqual(bytes))throw new IOException("Could not write "+path);
        if(File.Exists(path))File.Replace(next,path,null);
        else File.Move(next,path);
    }

    internal void Install() {
        Closed();
        CheckGame();
        int files=CheckMod();
        var ready=new Dictionary<string,byte[]>();
        foreach(string library in Changed) {
            if(Look(library)==State.Original && !HasOriginal(library)) {
                Directory.CreateDirectory(Path.GetDirectoryName(Kept(library)));
                Put(File.ReadAllBytes(In(Managed+library)),Kept(library));
            }
            if(!HasOriginal(library))throw new IOException("Could not keep the original "+library+". The game was not changed.");
            using(var output=new MemoryStream()) {
                Weave.Write(Kept(library),output,In(Managed+Plugin),In(Managed));
                ready[library]=output.ToArray();
            }
        }
        try {
            foreach(string library in Changed)Put(ready[library],In(Managed+library));
            foreach(string library in Changed)
                if(Look(library)!=State.Ours)throw new IOException("Could not change "+library+".");
        } catch(Exception) {
            PutBack();
            throw;
        }
        Console.WriteLine("Do Not Feed the Access is installed. {0} files checked. The original game files are kept in {1}",files,In(@"DoNotFeedTheAccess\Original"));
    }
    void PutBack() {
        foreach(string library in Changed)
            if(Look(library)!=State.Original && HasOriginal(library))Put(File.ReadAllBytes(Kept(library)),In(Managed+library));
    }
    internal void Remove() {
        Closed();
        var states=Changed.ToDictionary(x=>x,x=>Look(x));
        foreach(string library in Changed)
            if(states[library]==State.Ours && !HasOriginal(library))
                throw new InvalidDataException("The original "+library+" is missing. Nothing was removed. In Steam, open the game's Properties, Installed Files, and verify the files. Then remove the mod again.");
        // After a game update a library can be newer than the kept original. Leave it alone.
        foreach(string library in Changed)
            if(states[library]==State.Ours)Put(File.ReadAllBytes(Kept(library)),In(Managed+library));
        File.Delete(In(Managed+Plugin));
        Console.WriteLine("The original game files are back. You can delete the folder {0}",In("DoNotFeedTheAccess"));
    }
    internal void Status() {
        foreach(string library in Changed)
            Console.WriteLine("{0} {1}",library,Look(library).ToString().ToLowerInvariant());
        CheckGame();
        if(Changed.All(x=>Look(x)==State.Ours))Console.WriteLine("Do Not Feed the Access is installed. {0} files checked.",CheckMod());
        else Console.WriteLine("Supported game. Do Not Feed the Access is not active.");
    }
}
#endif
