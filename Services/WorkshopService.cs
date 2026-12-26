using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using WellPaper.Helpers;
using WellPaper.Models;

namespace WellPaper.Services
{
    public sealed class WorkshopService
    {
        public const string DefaultCatalogUrl = "https://raw.githubusercontent.com/wellyeahhh/WellPaper-Workshop/main/catalog.json";

        private static readonly HttpClient Http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(4)
        };

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public async Task<(List<WorkshopItem> Items, bool IsOnline)> LoadCatalogAsync(
            string? catalogUrl = null,
            CancellationToken ct = default)
        {
            string url = string.IsNullOrWhiteSpace(catalogUrl) ? DefaultCatalogUrl : catalogUrl;
            List<WorkshopItem>? remoteItems = null;
            bool isOnline = false;

            try
            {
                using HttpResponseMessage response = await Http.GetAsync(url, ct);
                if (response.IsSuccessStatusCode)
                {
                    string json = await response.Content.ReadAsStringAsync(ct);
                    List<WorkshopItem>? parsed = JsonSerializer.Deserialize<List<WorkshopItem>>(json, JsonOptions);
                    if (parsed != null && parsed.Count > 0)
                    {
                        remoteItems = parsed;
                        isOnline = true;
                    }
                }
            }
            catch
            {
                // Seamless fallback to curated built-in catalog when offline or repo is unavailable.
            }

            List<WorkshopItem> items = remoteItems ?? CreateFallbackCatalog();

            foreach (WorkshopItem item in items)
            {
                if (!string.IsNullOrWhiteSpace(item.PreviewUrl)
                    && Uri.TryCreate(item.PreviewUrl, UriKind.Absolute, out Uri? previewUri)
                    && (previewUri.Scheme == Uri.UriSchemeHttp || previewUri.Scheme == Uri.UriSchemeHttps))
                {
                    item.Thumbnail = await TryDownloadPreviewAsync(previewUri, ct);
                }

                item.Thumbnail ??= BuiltInPreviewGenerator.GetPreviewById(item.Id);
            }

            return (items, isOnline);
        }

        private static async Task<BitmapSource?> TryDownloadPreviewAsync(Uri previewUri, CancellationToken ct)
        {
            try
            {
                byte[] data = await Http.GetByteArrayAsync(previewUri, ct);
                using var ms = new MemoryStream(data);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 400;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        public async Task<(string FilePath, string? ThumbnailPath)> DownloadAndInstallAsync(
            WorkshopItem item,
            string workshopDirectory,
            string thumbnailsDirectory,
            IProgress<double> progress,
            CancellationToken ct = default)
        {
            Directory.CreateDirectory(workshopDirectory);
            string ext = string.IsNullOrWhiteSpace(item.FileExtension) ? ".html" : item.FileExtension;
            if (!ext.StartsWith('.'))
            {
                ext = "." + ext;
            }

            string destPath = Path.Combine(workshopDirectory, $"{item.Id}{ext}");
            bool downloadedRemote = false;

            if (!string.IsNullOrWhiteSpace(item.DownloadUrl)
                && Uri.TryCreate(item.DownloadUrl, UriKind.Absolute, out Uri? downloadUri)
                && (downloadUri.Scheme == Uri.UriSchemeHttp || downloadUri.Scheme == Uri.UriSchemeHttps))
            {
                try
                {
                    using HttpResponseMessage response = await Http.GetAsync(downloadUri, HttpCompletionOption.ResponseHeadersRead, ct);
                    response.EnsureSuccessStatusCode();
                    long? totalBytes = response.Content.Headers.ContentLength;

                    string tempPath = destPath + ".tmp";
                    await using (Stream remoteStream = await response.Content.ReadAsStreamAsync(ct))
                    await using (var localStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        var buffer = new byte[16384];
                        long totalRead = 0;
                        int read;
                        while ((read = await remoteStream.ReadAsync(buffer, ct)) > 0)
                        {
                            await localStream.WriteAsync(buffer.AsMemory(0, read), ct);
                            totalRead += read;
                            if (totalBytes.HasValue && totalBytes.Value > 0)
                            {
                                progress.Report(Math.Clamp((double)totalRead / totalBytes.Value * 100.0, 0, 100));
                            }
                        }
                    }

                    File.Move(tempPath, destPath, overwrite: true);
                    downloadedRemote = true;
                }
                catch
                {
                    // Fall back to generating built-in pack HTML if remote download is unreachable.
                }
            }

            if (!downloadedRemote)
            {
                // Smooth visual progress on the download button while installing local Workshop scene.
                for (int step = 1; step <= 10; step++)
                {
                    ct.ThrowIfCancellationRequested();
                    await Task.Delay(50, ct);
                    progress.Report(step * 10.0);
                }

                string html = BuildSceneHtml(item.Id);
                await File.WriteAllTextAsync(destPath, html, ct);
            }

            progress.Report(100);

            string? savedThumb = null;
            if (item.Thumbnail is BitmapSource bitmapSource)
            {
                savedThumb = await ShellThumbnailService.SaveThumbnailAsync(item.Id, bitmapSource, thumbnailsDirectory);
            }

            return (destPath, savedThumb);
        }

        public static List<WorkshopItem> CreateFallbackCatalog()
        {
            return new List<WorkshopItem>
            {
                new WorkshopItem
                {
                    Id = "ws-cyber-tokyo",
                    Name = "Neon Tokyo Rain",
                    Author = "wellyeah",
                    Description = "Неоновый мегаполис под дождём с мерцающими вывесками",
                    Category = "Киберпанк",
                    Tags = new List<string> { "Киберпанк", "Дождь", "Неон" },
                    FileSizeText = "1.4 МБ",
                    FileExtension = ".html",
                    Kind = WallpaperKind.Html
                },
                new WorkshopItem
                {
                    Id = "ws-anime-sunset",
                    Name = "Torii Sunset",
                    Author = "wellyeah",
                    Description = "Аниме-закат с воротами тории, бликами воды и облаками",
                    Category = "Аниме",
                    Tags = new List<string> { "Аниме", "Закат", "Атмосфера" },
                    FileSizeText = "1.1 МБ",
                    FileExtension = ".html",
                    Kind = WallpaperKind.Html
                },
                new WorkshopItem
                {
                    Id = "ws-emerald-forest",
                    Name = "Misty Pine Valley",
                    Author = "wellyeah",
                    Description = "Горный хвойный лес в утреннем изумрудном тумане",
                    Category = "Природа",
                    Tags = new List<string> { "Природа", "Туман", "Спокойствие" },
                    FileSizeText = "0.9 МБ",
                    FileExtension = ".html",
                    Kind = WallpaperKind.Html
                },
                new WorkshopItem
                {
                    Id = "ws-zen-ripples",
                    Name = "Zen Water Ripples",
                    Author = "wellyeah",
                    Description = "Минималистичная тёмная вода с плавными кругами от капель",
                    Category = "Минимализм",
                    Tags = new List<string> { "Минимализм", "Вода", "Дзен" },
                    FileSizeText = "0.6 МБ",
                    FileExtension = ".html",
                    Kind = WallpaperKind.Html
                },
                new WorkshopItem
                {
                    Id = "ws-nebula-drift",
                    Name = "Deep Nebula Drift",
                    Author = "wellyeah",
                    Description = "Медленный дрейф космической туманности и падающих звёзд",
                    Category = "Космос",
                    Tags = new List<string> { "Космос", "Туманность", "Тёмные" },
                    FileSizeText = "1.2 МБ",
                    FileExtension = ".html",
                    Kind = WallpaperKind.Html
                },
                new WorkshopItem
                {
                    Id = "ws-obsidian-glass",
                    Name = "Obsidian Fluid Waves",
                    Author = "wellyeah",
                    Description = "Шёлковые тёмные топографические волны в стиле Fluent",
                    Category = "Абстракция",
                    Tags = new List<string> { "Абстракция", "Минимализм", "Стекло" },
                    FileSizeText = "0.8 МБ",
                    FileExtension = ".html",
                    Kind = WallpaperKind.Html
                }
            };
        }

        private static string BuildSceneHtml(string id)
        {
            return id switch
            {
                "ws-cyber-tokyo" => CyberTokyoHtml,
                "ws-anime-sunset" => AnimeSunsetHtml,
                "ws-emerald-forest" => EmeraldForestHtml,
                "ws-zen-ripples" => ZenRipplesHtml,
                "ws-nebula-drift" => NebulaDriftHtml,
                _ => ObsidianGlassHtml
            };
        }

        private const string CyberTokyoHtml = """
            <!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"/><style>*{margin:0;padding:0}html,body{width:100%;height:100%;overflow:hidden;background:#09061a}canvas{position:fixed;inset:0;width:100%;height:100%}</style></head><body><canvas id="c"></canvas><script>
            (()=>{const c=document.getElementById('c'),x=c.getContext('2d');let w=0,h=0,p=false,raf=null,last=0,fps=60,t=0,b=[],r=[];
            function init(){b=[];for(let i=0;i<26;i++){const bw=38+Math.random()*64;b.push({x:i*(w/24)-10,bw,bh:h*(0.24+Math.random()*0.44),col:i%2?'#00e5ff':'#ff2a85',ph:Math.random()*6})}r=[];for(let i=0;i<140;i++)r.push({x:Math.random()*w,y:Math.random()*h,l:14+Math.random()*26,v:420+Math.random()*360})}
            function rz(){const d=Math.min(devicePixelRatio||1,2);w=innerWidth;h=innerHeight;c.width=w*d;c.height=h*d;x.setTransform(d,0,0,d,0,0);init();if(p)dr()}
            function dr(){const g=x.createLinearGradient(0,0,0,h);g.addColorStop(0,'#09051a');g.addColorStop(0.65,'#190d3a');g.addColorStop(1,'#0a0414');x.fillStyle=g;x.fillRect(0,0,w,h);
            for(const k of b){x.fillStyle='#0a0918';x.fillRect(k.x,h-k.bh,k.bw,k.bh);x.strokeStyle='rgba(96,205,255,0.14)';x.strokeRect(k.x,h-k.bh,k.bw,k.bh);const a=0.55+0.4*Math.sin(t*2+k.ph);x.globalAlpha=a;x.fillStyle=k.col;x.fillRect(k.x+8,h-k.bh+22,6,36);x.globalAlpha=1}
            x.strokeStyle='rgba(170,224,255,0.28)';x.lineWidth=1.2;for(const d of r){x.beginPath();x.moveTo(d.x,d.y);x.lineTo(d.x-8,d.y+d.l);x.stroke()}}
            function fr(n){if(p){raf=null;return}if(!last)last=n;if(n-last>=1000/fps-1){const dt=Math.min((n-last)/1000,0.06);last=n;t+=dt;for(const d of r){d.y+=d.v*dt;d.x-=d.v*0.18*dt;if(d.y>h+30){d.y=-30;d.x=Math.random()*(w+120)}}dr()}raf=requestAnimationFrame(fr)}
            window.setPaused=v=>{p=!!v;if(p){if(raf)cancelAnimationFrame(raf);raf=null;last=0}else if(!raf){last=0;raf=requestAnimationFrame(fr)}};window.setMaxFps=v=>fps=v<=30?30:60;addEventListener('resize',rz);rz();raf=requestAnimationFrame(fr)})();
            </script></body></html>
            """;

        private const string AnimeSunsetHtml = """
            <!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"/><style>*{margin:0;padding:0}html,body{width:100%;height:100%;overflow:hidden;background:#1c0c34}canvas{position:fixed;inset:0;width:100%;height:100%}</style></head><body><canvas id="c"></canvas><script>
            (()=>{const c=document.getElementById('c'),x=c.getContext('2d');let w=0,h=0,p=false,raf=null,last=0,fps=60,t=0;
            function rz(){const d=Math.min(devicePixelRatio||1,2);w=innerWidth;h=innerHeight;c.width=w*d;c.height=h*d;x.setTransform(d,0,0,d,0,0);if(p)dr()}
            function dr(){const hy=h*0.66,cx=w*0.5;const s=x.createLinearGradient(0,0,0,hy);s.addColorStop(0,'#230e42');s.addColorStop(0.5,'#7e2d68');s.addColorStop(1,'#ff8a65');x.fillStyle=s;x.fillRect(0,0,w,hy);
            const sr=Math.min(w,h)*0.11;const sg=x.createRadialGradient(cx,hy-sr*0.2,sr*0.2,cx,hy-sr*0.2,sr*3.2);sg.addColorStop(0,'rgba(255,220,145,0.65)');sg.addColorStop(1,'rgba(255,110,90,0)');x.fillStyle=sg;x.fillRect(0,0,w,h);
            x.fillStyle='#ffeaa7';x.beginPath();x.arc(cx,hy-sr*0.2,sr,0,Math.PI*2);x.fill();
            const g=x.createLinearGradient(0,hy,0,h);g.addColorStop(0,'#46194e');g.addColorStop(1,'#140822');x.fillStyle=g;x.fillRect(0,hy,w,h-hy);
            for(let i=0;i<18;i++){const ry=hy+14+i*14,rw=(1-i/22)*sr*2.4+Math.sin(t*1.5+i)*18;x.fillStyle=`rgba(255,195,130,${(0.38*(1-i/20)).toFixed(3)})`;x.fillRect(cx-rw/2,ry,rw,3)}
            x.fillStyle='#d92644';const gw=Math.min(w,h)*0.34,gh=gw*0.7;x.fillRect(cx-gw/2,hy-gh,gw,14);x.fillRect(cx-gw*0.42,hy-gh+26,gw*0.84,10);x.fillRect(cx-gw*0.34,hy-gh+10,14,gh-10);x.fillRect(cx+gw*0.34-14,hy-gh+10,14,gh-10)}
            function fr(n){if(p){raf=null;return}if(!last)last=n;if(n-last>=1000/fps-1){t+=Math.min((n-last)/1000,0.06);last=n;dr()}raf=requestAnimationFrame(fr)}
            window.setPaused=v=>{p=!!v;if(p){if(raf)cancelAnimationFrame(raf);raf=null;last=0}else if(!raf){last=0;raf=requestAnimationFrame(fr)}};window.setMaxFps=v=>fps=v<=30?30:60;addEventListener('resize',rz);rz();raf=requestAnimationFrame(fr)})();
            </script></body></html>
            """;

        private const string EmeraldForestHtml = """
            <!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"/><style>*{margin:0;padding:0}html,body{width:100%;height:100%;overflow:hidden;background:#071b1d}canvas{position:fixed;inset:0;width:100%;height:100%}</style></head><body><canvas id="c"></canvas><script>
            (()=>{const c=document.getElementById('c'),x=c.getContext('2d');let w=0,h=0,p=false,raf=null,last=0,fps=60,t=0;
            function rz(){const d=Math.min(devicePixelRatio||1,2);w=innerWidth;h=innerHeight;c.width=w*d;c.height=h*d;x.setTransform(d,0,0,d,0,0);if(p)dr()}
            function ridge(yBase,amp,freq,sp,col){x.fillStyle=col;x.beginPath();x.moveTo(0,h);for(let i=0;i<=w;i+=24){const y=yBase+Math.sin(i*freq+t*sp)*amp+Math.cos(i*freq*2.1-t*sp*0.6)*amp*0.35;x.lineTo(i,y)}x.lineTo(w,h);x.closePath();x.fill()}
            function dr(){const g=x.createLinearGradient(0,0,0,h);g.addColorStop(0,'#06181a');g.addColorStop(0.55,'#0e322e');g.addColorStop(1,'#051112');x.fillStyle=g;x.fillRect(0,0,w,h);
            const mg=x.createRadialGradient(w*0.5,h*0.35,0,w*0.5,h*0.35,w*0.45);mg.addColorStop(0,'rgba(110,231,183,0.22)');mg.addColorStop(1,'rgba(110,231,183,0)');x.fillStyle=mg;x.fillRect(0,0,w,h);
            ridge(h*0.58,28,0.004,0.05,'#0c2a28');ridge(h*0.68,34,0.005,0.09,'#08201f');ridge(h*0.8,24,0.006,0.14,'#041213');
            const f=x.createLinearGradient(0,h*0.6,0,h);f.addColorStop(0,'rgba(167,243,208,0)');f.addColorStop(0.5,'rgba(167,243,208,0.09)');f.addColorStop(1,'rgba(167,243,208,0)');x.fillStyle=f;x.fillRect(0,h*0.6,w,h*0.4)}
            function fr(n){if(p){raf=null;return}if(!last)last=n;if(n-last>=1000/fps-1){t+=Math.min((n-last)/1000,0.06);last=n;dr()}raf=requestAnimationFrame(fr)}
            window.setPaused=v=>{p=!!v;if(p){if(raf)cancelAnimationFrame(raf);raf=null;last=0}else if(!raf){last=0;raf=requestAnimationFrame(fr)}};window.setMaxFps=v=>fps=v<=30?30:60;addEventListener('resize',rz);rz();raf=requestAnimationFrame(fr)})();
            </script></body></html>
            """;

        private const string ZenRipplesHtml = """
            <!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"/><style>*{margin:0;padding:0}html,body{width:100%;height:100%;overflow:hidden;background:#090d14}canvas{position:fixed;inset:0;width:100%;height:100%}</style></head><body><canvas id="c"></canvas><script>
            (()=>{const c=document.getElementById('c'),x=c.getContext('2d');let w=0,h=0,p=false,raf=null,last=0,fps=60,t=0,rs=[];
            function spawn(){rs.push({x:w*(0.15+Math.random()*0.7),y:h*(0.2+Math.random()*0.6),r:4,max:110+Math.random()*140})}
            function rz(){const d=Math.min(devicePixelRatio||1,2);w=innerWidth;h=innerHeight;c.width=w*d;c.height=h*d;x.setTransform(d,0,0,d,0,0);if(rs.length===0)for(let i=0;i<5;i++){spawn();rs[i].r=i*34}if(p)dr()}
            function dr(){const g=x.createRadialGradient(w/2,h/2,0,w/2,h/2,Math.max(w,h)*0.7);g.addColorStop(0,'#111928');g.addColorStop(1,'#06080e');x.fillStyle=g;x.fillRect(0,0,w,h);
            for(const k of rs){const a=Math.max(0,(1-k.r/k.max)*0.55);x.strokeStyle=`rgba(120,215,255,${a.toFixed(3)})`;x.lineWidth=1.6;x.beginPath();x.ellipse(k.x,k.y,k.r,k.r*0.58,0,0,Math.PI*2);x.stroke()}}
            function fr(n){if(p){raf=null;return}if(!last)last=n;if(n-last>=1000/fps-1){const dt=Math.min((n-last)/1000,0.06);last=n;t+=dt;if(t>1.1){t=0;spawn()}for(let i=rs.length-1;i>=0;i--){rs[i].r+=42*dt;if(rs[i].r>=rs[i].max)rs.splice(i,1)}dr()}raf=requestAnimationFrame(fr)}
            window.setPaused=v=>{p=!!v;if(p){if(raf)cancelAnimationFrame(raf);raf=null;last=0}else if(!raf){last=0;raf=requestAnimationFrame(fr)}};window.setMaxFps=v=>fps=v<=30?30:60;addEventListener('resize',rz);rz();raf=requestAnimationFrame(fr)})();
            </script></body></html>
            """;

        private const string NebulaDriftHtml = """
            <!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"/><style>*{margin:0;padding:0}html,body{width:100%;height:100%;overflow:hidden;background:#050411}canvas{position:fixed;inset:0;width:100%;height:100%}</style></head><body><canvas id="c"></canvas><script>
            (()=>{const c=document.getElementById('c'),x=c.getContext('2d');let w=0,h=0,p=false,raf=null,last=0,fps=60,t=0,st=[];
            function rz(){const d=Math.min(devicePixelRatio||1,2);w=innerWidth;h=innerHeight;c.width=w*d;c.height=h*d;x.setTransform(d,0,0,d,0,0);if(!st.length)for(let i=0;i<180;i++)st.push({x:Math.random(),y:Math.random(),r:0.6+Math.random()*1.5,ph:Math.random()*6});if(p)dr()}
            function orb(ox,oy,rad,col){const g=x.createRadialGradient(ox,oy,0,ox,oy,rad);g.addColorStop(0,col);g.addColorStop(1,'rgba(0,0,0,0)');x.fillStyle=g;x.fillRect(0,0,w,h)}
            function dr(){x.fillStyle='#050411';x.fillRect(0,0,w,h);
            orb(w*(0.3+Math.sin(t*0.14)*0.12),h*(0.4+Math.cos(t*0.1)*0.1),w*0.44,'rgba(124,58,237,0.34)');
            orb(w*(0.7-Math.cos(t*0.12)*0.12),h*(0.6+Math.sin(t*0.11)*0.1),w*0.42,'rgba(6,182,212,0.28)');
            orb(w*0.5,h*(0.5+Math.sin(t*0.16)*0.08),w*0.32,'rgba(236,72,153,0.18)');
            for(const s of st){const a=0.3+0.7*(0.5+0.5*Math.sin(t*1.2+s.ph));x.fillStyle=`rgba(235,244,255,${a.toFixed(3)})`;x.beginPath();x.arc(s.x*w,s.y*h,s.r,0,Math.PI*2);x.fill()}}
            function fr(n){if(p){raf=null;return}if(!last)last=n;if(n-last>=1000/fps-1){t+=Math.min((n-last)/1000,0.06);last=n;dr()}raf=requestAnimationFrame(fr)}
            window.setPaused=v=>{p=!!v;if(p){if(raf)cancelAnimationFrame(raf);raf=null;last=0}else if(!raf){last=0;raf=requestAnimationFrame(fr)}};window.setMaxFps=v=>fps=v<=30?30:60;addEventListener('resize',rz);rz();raf=requestAnimationFrame(fr)})();
            </script></body></html>
            """;

        private const string ObsidianGlassHtml = """
            <!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"/><style>*{margin:0;padding:0}html,body{width:100%;height:100%;overflow:hidden;background:#0a0b10}canvas{position:fixed;inset:0;width:100%;height:100%}</style></head><body><canvas id="c"></canvas><script>
            (()=>{const c=document.getElementById('c'),x=c.getContext('2d');let w=0,h=0,p=false,raf=null,last=0,fps=60,t=0;
            function rz(){const d=Math.min(devicePixelRatio||1,2);w=innerWidth;h=innerHeight;c.width=w*d;c.height=h*d;x.setTransform(d,0,0,d,0,0);if(p)dr()}
            function dr(){const g=x.createLinearGradient(0,0,w,h);g.addColorStop(0,'#12141b');g.addColorStop(1,'#07080c');x.fillStyle=g;x.fillRect(0,0,w,h);
            for(let i=0;i<11;i++){const by=h*(0.16+i*0.072);x.beginPath();for(let px=0;px<=w+20;px+=22){const py=by+Math.sin(px*0.004+t*0.35+i*0.55)*44+Math.cos(px*0.009-t*0.2+i)*18;if(px===0)x.moveTo(px,py);else x.lineTo(px,py)}x.strokeStyle=`rgba(186,204,232,${(0.06+(i%3)*0.05).toFixed(3)})`;x.lineWidth=1.4;x.stroke()}}
            function fr(n){if(p){raf=null;return}if(!last)last=n;if(n-last>=1000/fps-1){t+=Math.min((n-last)/1000,0.06);last=n;dr()}raf=requestAnimationFrame(fr)}
            window.setPaused=v=>{p=!!v;if(p){if(raf)cancelAnimationFrame(raf);raf=null;last=0}else if(!raf){last=0;raf=requestAnimationFrame(fr)}};window.setMaxFps=v=>fps=v<=30?30:60;addEventListener('resize',rz);rz();raf=requestAnimationFrame(fr)})();
            </script></body></html>
            """;
    }
}
