using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;

namespace DoNotFeedTheAccess {
    // All Prism calls stay on the pipe reader's thread.
    sealed class Output : IDisposable {
        const string Dll = "prism.dll";
        [DllImport("kernel32", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern IntPtr LoadLibrary(string path);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr prism_init(IntPtr cfg);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern void prism_shutdown(IntPtr ctx);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr prism_registry_create_best(IntPtr ctx);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern void prism_backend_free(IntPtr backend);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr prism_backend_name(IntPtr backend);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern ulong prism_backend_get_features(IntPtr backend);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern int prism_backend_speak(IntPtr b,byte[] line,[MarshalAs(UnmanagedType.I1)] bool interrupt);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern int prism_backend_output(IntPtr b,byte[] line,[MarshalAs(UnmanagedType.I1)] bool interrupt);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern int prism_backend_braille(IntPtr b, byte[] line);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern int prism_backend_stop(IntPtr b);
        [DllImport(Dll, CallingConvention=CallingConvention.Cdecl)] static extern IntPtr prism_error_string(int err);
        IntPtr context, backend;
        ulong features;
        DateTime retry,probeReader;
        bool fallback;
#if TESTVOICE
        string voice="";
#endif
        public Output() {
            if (LoadLibrary(Path.Combine(Host.Root,Dll))==IntPtr.Zero)
                throw new IOException("Cannot load x64 prism.dll, Win32 error "+Marshal.GetLastWin32Error());
            context=prism_init(IntPtr.Zero);
            if(context==IntPtr.Zero) throw new InvalidOperationException("prism_init failed");
            Connect();
        }
        void Connect() {
            if (backend!=IntPtr.Zero) prism_backend_free(backend);
#if TESTVOICE
            backend=voice==""?prism_registry_create_best(context):PrismTest.Choose(context);
#else
            backend=prism_registry_create_best(context);
#endif
            retry=DateTime.UtcNow.AddSeconds(3);
            if(backend==IntPtr.Zero) { Host.Log("No speech backend"); return; }
            features=prism_backend_get_features(backend);
            string name=Marshal.PtrToStringAnsi(prism_backend_name(backend));
            fallback=name=="SAPI" || name=="OneCore" || name=="No Speech";
            probeReader=DateTime.UtcNow.AddSeconds(8);
            Host.Log("Prism "+name+" features "+features);
        }
        public void Say(string text,bool braille) {
#if TESTVOICE
            string requested=PrismTest.Requested;
            if(voice!=requested) {
                Dispose();
                if(voice!="")PrismTest.Close();
                voice=requested;
                try {context=voice==""?prism_init(IntPtr.Zero):PrismTest.Open(voice);}
                catch(Exception e){Host.Log("Test backend "+e);context=IntPtr.Zero;}
                if(context==IntPtr.Zero)context=prism_init(IntPtr.Zero);
                Connect();
            }
#endif
            if(backend==IntPtr.Zero && DateTime.UtcNow>=retry)Connect();
            if(fallback && DateTime.UtcNow>=probeReader) {
                probeReader=DateTime.UtcNow.AddSeconds(8);
                IntPtr candidate=prism_registry_create_best(context);
                if(candidate!=IntPtr.Zero) {
                    var name=Marshal.PtrToStringAnsi(prism_backend_name(candidate));
                    if(name!="SAPI" && name!="OneCore" && name!="No Speech") {
                        if(backend!=IntPtr.Zero)prism_backend_free(backend);
                        backend=candidate;
                        fallback=false;
                        features=prism_backend_get_features(backend);
                        Host.Log("Switched to Prism "+name);
                    } else prism_backend_free(candidate);
                }
            }
            if(backend==IntPtr.Zero) return;
            byte[] line=Encoding.UTF8.GetBytes(text+"\0");
            int error;
            if (braille && (features & 32)!=0) error=prism_backend_output(backend,line,false);
            else {
                error=prism_backend_speak(backend,line,false);
                if (braille && (features & 16)!=0) prism_backend_braille(backend,line);
            }
            if(error!=0) {
                Host.Log("Prism error "+Marshal.PtrToStringAnsi(prism_error_string(error)));
                if(DateTime.UtcNow>=retry) {
                    Connect();
                    if(backend!=IntPtr.Zero) Say(text,braille);
                }
            }
#if TEST
            else Host.Log("Dispatched "+text);
#endif
        }
        public void Dispose() {
            if(backend!=IntPtr.Zero) {
                // Stopping a shared reader can cut off unrelated NVDA
                // speech. Only stop a synthesizer owned by this process.
                if((features&128)!=0 && (features&(1UL<<56))==0) prism_backend_stop(backend);
                prism_backend_free(backend);
            }
            if(context!=IntPtr.Zero)prism_shutdown(context);
            context=backend=IntPtr.Zero;
        }
    }

    static class Host {
        internal static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
        internal static void Log(string s) {
            try {File.AppendAllText(Path.Combine(Root,"bridge.log"),DateTime.Now.ToString("HH:mm:ss.fff ")+s+Environment.NewLine,Encoding.UTF8);} catch(IOException){}
        }
        [STAThread]
        static int Main(string[] args) {
            try {
                int id;
                if(args.Length!=1 || !int.TryParse(args[0],out id)) return 2;
                using(var game=Process.GetProcessById(id))
                using(var pipe=Console.OpenStandardInput()) {
                    game.EnableRaisingEvents=true;
                    game.Exited += delegate { try {pipe.Dispose();} catch {} };
                    if(game.HasExited) return 0;
                    Log("Started for "+id);
                    using(var output=new Output())
                    using(var reader=new StreamReader(pipe,Encoding.UTF8)) {
                        while(!game.HasExited) {
                            string line=reader.ReadLine();
                            if(line==null || line=="quit") break;
                            if(line.StartsWith("say ",StringComparison.Ordinal) && line.Length>6) output.Say(line.Substring(6),line[4]=='1');
                        }
                    }
                }
                Log("Stopped");
                return 0;
            } catch(ObjectDisposedException) { return 0; }
            catch(Exception e) {Log(e.ToString()); return 1;}
        }
    }
}
