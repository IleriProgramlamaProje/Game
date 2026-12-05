using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.InteropServices;

internal static class Program
{
    private static readonly string Root = AppContext.BaseDirectory;
    private static readonly string Logs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BUYRUK-Demo", "logs", Guid.NewGuid().ToString("N"));
    private static readonly object Gate = new();
    private static void Log(string text)
    {
        try { lock (Gate) File.AppendAllText(Path.Combine(Logs,"baslatici.log"), DateTimeOffset.Now+" "+text+Environment.NewLine); }
        catch { /* Günlük yazılamaması yedek desteli oyunu engellemez. */ }
    }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint flags);

    private static ProcessStartInfo Info(string relative)
    {
        var p = new ProcessStartInfo(Path.Combine(Root,relative)) { WorkingDirectory=Root, UseShellExecute=false, CreateNoWindow=true };
        string python=Path.Combine(Root,"runtime/python"), dotnet=Path.Combine(Root,"runtime/dotnet");
        p.Environment["PYTHONHOME"]=python;
        p.Environment["PYTHONPATH"]="";
        p.Environment["PYTHONNOUSERSITE"]="1";
        p.Environment["PYTHONDONTWRITEBYTECODE"]="1";
        p.Environment["DOTNET_ROOT"]=dotnet;
        p.Environment["DOTNET_ROOT_X64"]=dotnet;
        p.Environment["PATH"]=python+";"+Path.Combine(python,"DLLs")+";"+dotnet+";"+Environment.GetFolderPath(Environment.SpecialFolder.System);
        p.Environment["PROJE_DOCS_DIR"]=Path.Combine(Root,"docs/Docs");
        p.Environment["BUYRUK_CHECKPOINT"]=Path.Combine(Root,"exports/BUYRUK/30m-v3-karsilastirma/egitim/en_iyi.pt");
        p.Environment["BUYRUK_CHECKPOINT_SHA256"]="677405c545358df827338cc517353d332dd6a648bfbaf92325442a872bf06369";
        p.Environment["BUYRUK_TOKENIZER"]=Path.Combine(Root,"AI-github/data/uretilen/egitim/duz/tokenizer.json");
        return p;
    }
    private static bool PortDolu()
    {
        try { using var c=new TcpClient(); return c.ConnectAsync("127.0.0.1",8000).Wait(500) && c.Connected; }
        catch { return false; }
    }
    private static Process? SunucuAc()
    {
        if(PortDolu()) { Log("8000 kullanımda; yabancı sunucuya bağlanılmayacak, yedek deste."); return null; }
        try
        {
            var info=Info("runtime/python/python.exe");
            foreach(var arg in new[]{"-B","-X","utf8","AI-github/ai/kart_uretici/sunucu.py","--log",Path.Combine(Logs,"http.jsonl")}) info.ArgumentList.Add(arg);
            info.RedirectStandardOutput=true; info.RedirectStandardError=true;
            var p=new Process { StartInfo=info };
            p.OutputDataReceived+=(_,e)=>{if(e.Data!=null) Log("Python: "+e.Data);};
            p.ErrorDataReceived+=(_,e)=>{if(e.Data!=null) Log("Python hata: "+e.Data);};
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            Log("Model sunucusu başlatıldı."); return p;
        }
        catch(Exception e) { Log("Sunucu başlatılamadı; yedek deste. "+e.GetType().Name); return null; }
    }
    [STAThread]
    private static int Main(string[] args)
    {
        try { Directory.CreateDirectory(Logs); } catch { }
        using var mutex=new Mutex(false,"Local\\BUYRUK-Windows-Playable");
        bool owned=false;
        try { owned=mutex.WaitOne(0); } catch(AbandonedMutexException) { owned=true; }
        if(!owned) { MessageBoxW(IntPtr.Zero,"BUYRUK zaten açık.","BUYRUK",0x40); return 0; }
        Process? server=null;
        try
        {
            server=SunucuAc();
            var info=Info("runtime/game/BUYRUK.Game.exe");
            if(server==null) info.Environment["BUYRUK_MODEL_KAPALI"]="1";
            // Yalnız otomatik başlangıç kabulüne yönelik Godot seçenekleri.
            if(args.Contains("--smoke")) foreach(var a in new[]{"--headless","--quit-after","30"}) info.ArgumentList.Add(a);
            info.ArgumentList.Add("--log-file"); info.ArgumentList.Add(Path.Combine(Logs,"godot.log"));
            using var game=Process.Start(info) ?? throw new IOException("Oyun başlatılamadı.");
            Log("Dışa aktarılmış oyun başlatıldı."); game.WaitForExit(); Log("Oyun kapandı: "+game.ExitCode);
            return game.ExitCode;
        }
        catch(Exception e)
        {
            Log("Başlatma hatası: "+e);
            MessageBoxW(IntPtr.Zero,"Oyun açılamadı. ZIP'in tamamını çıkardığınızdan emin olun. Günlükler: "+Logs,"BUYRUK",0x10);
            return 1;
        }
        finally
        {
            if(server!=null)
            {
                try { if(!server.HasExited) { server.Kill(entireProcessTree:true); server.WaitForExit(5000); } } catch(Exception e) { Log("Sunucu kapatma: "+e.GetType().Name); }
                server.Dispose();
            }
            Log("Başlatıcı kapandı."); mutex.ReleaseMutex();
        }
    }
}
