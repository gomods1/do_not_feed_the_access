using System;
using System.IO;
using System.Threading;
using System.Globalization;
using System.Runtime.InteropServices;
namespace DoNotFeedTheAccess {
    internal static class Cues {
        const string Dll="CueMix.dll";
        const CallingConvention Call=CallingConvention.Cdecl;
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern IntPtr LoadLibrary(string path);
        // Old Unity's Mono resolves imports through Plugins. Bind to the
        // exact file in the mod folder and keep the module open until exit.
        [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true)]
        static extern IntPtr GetProcAddress(IntPtr lib,string symbol);
        [UnmanagedFunctionPointer(Call)] delegate int Load(int id,byte[] wav,int size);
        [UnmanagedFunctionPointer(Call)] delegate int Emit(int id,float pan,float gain,float step,float cutoff);
        [UnmanagedFunctionPointer(Call)] delegate int Result();
        [UnmanagedFunctionPointer(Call)] delegate void Command();
        static Load CueLoad;
        static Emit CuePlay;
        static Result CueOpen,CueStatus;
        static Command CueStop,CueClose;
        static T Bind<T>(IntPtr lib,string name) where T:class {
            var ptr=GetProcAddress(lib,name);
            if(ptr==IntPtr.Zero)throw new EntryPointNotFoundException(name);
            return Marshal.GetDelegateForFunctionPointer(ptr,typeof(T)) as T;
        }
        internal static readonly string[] Names={"relay","paper","pulse"};
        static readonly float[] gain=new float[3],pitch=new float[3],filter=new float[3],cooldown=new float[3],next=new float[3];
        static readonly ManualResetEvent done=new ManualResetEvent(false);
        static volatile bool available, reload;
        static Thread service;
        static float Parse(string value,float lo,float hi) {
            float n=float.Parse(value,CultureInfo.InvariantCulture);
            if(float.IsNaN(n) || n<lo || n>hi)throw new FormatException("Invalid audio setting");
            return n;
        }
        static void ReadFiles() {
            int mask=0;
            string root=Path.Combine(Log.Dir,"cues");
            foreach(string line in File.ReadAllLines(Path.Combine(root,"cues.tsv"))) {
                if(line=="" || line[0]=='#')continue;
                string[] settings=line.Split('\t');
                int id=Array.IndexOf(Names,settings[0]);
                if(id<0 || settings.Length!=6 || settings[1]!=Names[id]+".wav")throw new FormatException("Unexpected audio row");
                byte[] wav=File.ReadAllBytes(Path.Combine(root,settings[1]));
                int result=CueLoad(id,wav,wav.Length);
                if(result!=0)throw new IOException("Couldn't load "+settings[1]+", code "+result);
                gain[id]=Parse(settings[2],0,.7f);pitch[id]=Parse(settings[3],.65f,1.55f);
                filter[id]=Parse(settings[4],500,20000);cooldown[id]=Parse(settings[5],0,10);
                mask|=1<<id;
            }
            if(mask!=7)throw new IOException("Missing cue");
        }
        internal static void Start() {
            service=new Thread(Run);
            service.IsBackground=true;
            service.Start();
        }
        static void Run() {
            try {
                var lib=LoadLibrary(Path.Combine(Log.Dir,Dll));
                if(lib==IntPtr.Zero)
                    throw new IOException("Unable to open "+Dll+", Win32 error "+Marshal.GetLastWin32Error());
                CueLoad=Bind<Load>(lib,"CueLoad");
                CuePlay=Bind<Emit>(lib,"CuePlay");
                CueOpen=Bind<Result>(lib,"CueOpen");
                CueStatus=Bind<Result>(lib,"CueStatus");
                CueStop=Bind<Command>(lib,"CueStop");
                CueClose=Bind<Command>(lib,"CueClose");
                bool retry=false;
                do {
                    try {
                        reload=false;
                        ReadFiles();
                        int error=CueOpen();
                        if(error!=0)throw new IOException("Device status "+error);
                        Log.Info("Stereo cues ready");
                        available=true;retry=false;
                        while(!done.WaitOne(450,false) && CueStatus()==1 && !reload){}
                        if(!done.WaitOne(0,false))Log.Info("Reopening audio device");
                    } catch(Exception e) {
                        if(!retry)Log.Info("Cue service "+e.Message);
                        retry=true;
                    } finally {
                        available=false;
                        CueClose();
                    }
                } while(!done.WaitOne(retry?5000:150,false));
            } catch(Exception e){Log.Info("Audio cues unavailable "+e);}
        }
        internal static bool Ready { get {return available;} }
        internal static bool Cooling(int id,float time) {return available && next[id]>time;}
        internal static void Clear(){if(available)CueStop();}
        internal static void Stop() {
            done.Set();
            if(service!=null)service.Join(500);
        }
#if TEST
        internal static void Reload(){reload=true;}
#endif
        internal static bool Play(int id,float x,float y,float level,float time,bool practice) {
            if(!available || level<=0 || (!practice && next[id]>time))return false;
            float pan=Math.Max(-1,Math.Min(1,2*x-1));
            float step=pitch[id]*(float)Math.Pow(2,(Math.Max(0,Math.Min(1,y))-.5)*.8);
            if(CuePlay(id,pan,gain[id]*level,step,filter[id])!=1)return false;
            if(!practice)next[id]=time+cooldown[id];
#if TEST
            Log.Info("Cue "+Names[id]+" "+pan.ToString("0.0000",CultureInfo.InvariantCulture)+" "+step.ToString("0.0000",CultureInfo.InvariantCulture));
#endif
            return true;
        }
    }
}
