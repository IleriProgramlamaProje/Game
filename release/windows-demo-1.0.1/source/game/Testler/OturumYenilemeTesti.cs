using Godot;
using Krallik;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public partial class OturumYenilemeTesti : Node
{
    private sealed class Handler : HttpMessageHandler
    {
        public Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> Isle;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken t)=>Isle(r,t);
    }
    private static HttpResponseMessage Yanit(int code, object body)=>new((HttpStatusCode)code)
        { Content=new StringContent(JsonSerializer.Serialize(body),Encoding.UTF8,"application/json") };
    private static HttpResponseMessage Hata(string kod,int code=409)=>Yanit(code,new{hata=new{kod,mesaj="Deneme"}});
    private static void Kontrol(bool ok,string why){if(!ok)throw new Exception(why);}

    public override async void _Ready()
    {
        try
        {
            var roller=Tema.Oku(FileAccess.GetFileAsString("res://Veri/tema.json")).Karakterler.Select(r=>r.Anahtar).ToHashSet();
            string json=FileAccess.GetFileAsString("res://Veri/yedek_deste.json");
            var kart=new YedekDeste(json,roller).KartlariYukle()[0] with{Kaynak="model"};
            var durum=new Gostergeler(); durum.Uygula(new Dictionary<string,int>{{"para",-5}});
            var req=KartIstegi.Olustur(durum,"serbest",kart.Konusan);
            // Diğer 409'lar, bozuk/bilinmeyen hata ve 503 kör yenileme başlatmaz.
            foreach(var code in new[]{"eski_tur","eski_oturum","bilinmeyen","oturum_yok_ama_503"})
            {
                int ac=0;
                var h=new Handler{Isle=(r,t)=>Task.FromResult(r.RequestUri.AbsolutePath.EndsWith("/ac")
                    ? (++ac>0?Yanit(200,new{ok=true}):null)
                    :r.RequestUri.AbsolutePath.EndsWith("/al")?Hata(code,code.EndsWith("503")?503:409):Yanit(202,new{ok=true}))};
                using var s=new HavuzluModelKartKaynagi(new YedekDeste(json,roller),new PythonBaglantisi("http://127.0.0.1:8000/kart",h),roller);
                s.ArkaPlandaHazirla(1,new[]{req});await s.PlanlamaTamamlandi;string once=s.Oturum;
                await s.HazirlaAsync(durum,"serbest",kart.Konusan,CancellationToken.None);
                Kontrol(s.Oturum==once && ac==1 && s.OturumYenilemeSayisi==0,"Yanlış hata yeniledi: "+code);
            }

            int acSayisi=0;string onceki=null;
            var prepBas=new TaskCompletionSource<bool>();var alBas=new TaskCompletionSource<bool>();
            var birak=new TaskCompletionSource<bool>();var acBirak=new TaskCompletionSource<bool>();
            string eskiOturum=null;
            var handler=new Handler{Isle=async(r,t)=>
            {
                using var d=JsonDocument.Parse(await r.Content.ReadAsStringAsync());var root=d.RootElement;
                string token=root.GetProperty("oturum").GetString();
                if(r.RequestUri.AbsolutePath.EndsWith("/ac"))
                {
                    acSayisi++;
                    if(acSayisi==2){onceki=root.GetProperty("onceki").GetString();await acBirak.Task;}
                    return Yanit(200,new{ok=true});
                }
                if(r.RequestUri.AbsolutePath.EndsWith("/kapat"))return Yanit(200,new{ok=true});
                if(token==eskiOturum)
                {
                    if(r.RequestUri.AbsolutePath.EndsWith("/hazirla"))prepBas.TrySetResult(true);else alBas.TrySetResult(true);
                    await birak.Task;return Hata("oturum_yok");
                }
                if(r.RequestUri.AbsolutePath.EndsWith("/hazirla"))return Yanit(202,new{ok=true});
                return Yanit(200,new{oturum=token,tur=root.GetProperty("tur").GetInt64(),uretilen_istek=req,yas_ms=0,kart});
            }};
            using(var s=new HavuzluModelKartKaynagi(new YedekDeste(json,roller),new PythonBaglantisi("http://127.0.0.1:8000/kart",handler),roller))
            {
                s.ArkaPlandaHazirla(1,new[]{req});await s.PlanlamaTamamlandi;
                s.Sonraki();int konum=s.Konum;eskiOturum=s.Oturum;
                s.ArkaPlandaHazirla(1,new[]{req});await prepBas.Task;
                var al=s.HazirlaAsync(durum,"serbest",kart.Konusan,CancellationToken.None);await alBas.Task;
                birak.SetResult(true);await al;
                Kontrol(s.Oturum!=eskiOturum && s.OturumYenilemeSayisi==1,"İki eşzamanlı hata tek yenileme olmalı.");
                s.Sonraki();Kontrol(s.Konum==konum+1 && durum.Degerler["para"]==45,"Yenilenirken yedek/ilerleme korunmalı.");
                acBirak.SetResult(true);await s.PlanlamaTamamlandi;
                Kontrol(acSayisi==2 && onceki==eskiOturum,"Yenileme eski sunucu oturumunu kapatmalı.");
                await s.HazirlaAsync(durum,"serbest",kart.Konusan,CancellationToken.None);
                Kontrol(s.Sonraki().Kaynak=="model" && s.Konum==konum+1,"Yeni oturumda model akışı dönmeli.");
            }
            // Başarılı /ac ardından sürekli kayıp oturum: 30 saniyede yalnız iki yenileme.
            int acDongu=0;
            var tekrar=new Handler{Isle=(r,t)=>Task.FromResult(r.RequestUri.AbsolutePath.EndsWith("/ac")
                ?(++acDongu>0?Yanit(200,new{ok=true}):null):r.RequestUri.AbsolutePath.EndsWith("/kapat")?Yanit(200,new{ok=true}):Hata("oturum_yok"))};
            using(var s=new HavuzluModelKartKaynagi(new YedekDeste(json,roller),new PythonBaglantisi("http://127.0.0.1:8000/kart",tekrar),roller))
            {
                s.ArkaPlandaHazirla(1,new[]{req});await s.PlanlamaTamamlandi;
                for(int i=2;i<=100;i++)s.ArkaPlandaHazirla(i,new[]{req});await s.PlanlamaTamamlandi;
                Kontrol(acDongu==3 && s.OturumYenilemeSayisi==2,"Yenileme döngüsü sınırlanmalı.");
            }
            await GecYanit(json,roller,kart,req,durum);
            GD.Print("OTURUM YENİLEME TESTLERİ BAŞARILI: neden ayrımı, tek yenileme, yedek, ilerleme, sınır, geç yanıt.");
            GetTree().Quit(0);
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }

    private static async Task GecYanit(string json,HashSet<string> roller,Kart kart,KartIstegi req,Gostergeler durum)
    {
        string eski=null;
        var alBas=new TaskCompletionSource<bool>();var birak=new TaskCompletionSource<bool>();
        var h=new Handler{Isle=async(r,t)=>
        {
            using var d=JsonDocument.Parse(await r.Content.ReadAsStringAsync());var root=d.RootElement;string token=root.GetProperty("oturum").GetString();
            string path=r.RequestUri.AbsolutePath;
            if(path.EndsWith("/ac")||path.EndsWith("/kapat"))return Yanit(200,new{ok=true});
            if(path.EndsWith("/hazirla"))return token==eski?Hata("oturum_yok"):Yanit(202,new{ok=true});
            alBas.SetResult(true);await birak.Task; // İptali bilerek dinlemeyen geç 200.
            return Yanit(200,new{oturum=token,tur=1,uretilen_istek=req,yas_ms=0,kart});
        }};
        using var s=new HavuzluModelKartKaynagi(new YedekDeste(json,roller),new PythonBaglantisi("http://127.0.0.1:8000/kart",h),roller);
        s.ArkaPlandaHazirla(1,new[]{req});await s.PlanlamaTamamlandi;eski=s.Oturum;
        var al=s.HazirlaAsync(durum,"serbest",kart.Konusan,CancellationToken.None);await alBas.Task;
        s.ArkaPlandaHazirla(1,new[]{req});await s.PlanlamaTamamlandi;
        birak.SetResult(true);await al;s.Sonraki();
        Kontrol(s.Oturum!=eski && s.Konum==1 && s.SonKabulEdilenIstek==null,"Geç eski 200 kullanılamaz.");
    }
}
