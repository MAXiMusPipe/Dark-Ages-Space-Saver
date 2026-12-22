using System;
using System.Globalization;
using System.Diagnostics;
using System.Threading;
using Eternal;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Text.RegularExpressions;

[assembly: System.Reflection.AssemblyTitle("Dark Ages Space Saver")]
[assembly: System.Reflection.AssemblyVersion("0.1.0.0")]

namespace DarkAges
{
    sealed class Window : Form
    {
        Scanner current;
        string root;
        CancellationTokenSource stop;
        bool busy, removeIntro;
        [STAThread]
        static void Main()
        {
            using var instance = new Mutex(true, @"Local\DarkAgesSpaceSaver", out bool first);
            if (!first) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Window());
        }

        static string FindGame()
        {
            string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string
                ?? Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string;
            if (string.IsNullOrEmpty(steam)) return null;
            string vdf = Path.Combine(steam,"steamapps","libraryfolders.vdf");
            try {
                var paths = Regex.Matches(File.ReadAllText(vdf),"\"path\"\\s+\"([^\"]+)\"")
                    .Cast<Match>().Select(m => m.Groups[1].Value.Replace(@"\\",@"\")).Concat(new[]{steam});
                return paths.Select(p => Path.GetFullPath(Path.Combine(p,@"steamapps\common\DOOMTheDarkAges")))
                    .FirstOrDefault(p => File.Exists(Path.Combine(p,"DOOMTheDarkAges.exe")));
            } catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        string GB(long bytes)
        {
            var culture = System.Globalization.CultureInfo.GetCultureInfo(ru ? "ru-RU" : "en-US");
            return (bytes / 1073741824.0).ToString("F2",culture) + T(" ГБ"," GB");
        }

        static Color C(int hex)=>Color.FromArgb(255,(hex>>16)&255,(hex>>8)&255,hex&255);
        static readonly Color ink=C(0xf2f2ee),muted=C(0xc5c2b9),card=C(0x212329),bg=C(0x141416),
            edge=C(0x333336),mint=C(0xffcf54);
        float scale;
        int S(int n)=>(int)Math.Round(n*scale);
        string T(string a,string b)=>ru?a:b;
        bool ru=CultureInfo.CurrentCulture.TwoLetterISOLanguageName=="ru" ||
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru";
        int limit=2048;
        readonly ToolTip hints=new ToolTip();
        Label path,caption,tag,tex,texNote,intro,introNote,status,detail,subtitle;
        Meter now,after,gain;
        ActionButton browse,lang,mid,low,video,apply,verify,restore;
        ProgressRail bar;
        Font F(int size,bool bold=false)=> new Font("Segoe UI",S(size),bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        U Put<U>(U el,int x,int y,int w,int h) where U:Control {
            el.SetBounds(S(x),S(y),S(w),S(h));
            Controls.Add(el);el.BringToFront();
            return el;
        }
        Label L(int x,int y,int w,int h,int size,Color color,bool bold=false,bool panel=false){
            var l=new Label{AutoSize=false,AutoEllipsis=true,ForeColor=color,BackColor=panel?card:bg,
                Font=F(size,bold),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
            return Put(l,x,y,w,h);
        }
        ActionButton B(int x,int y,int w,int h,Action click){
            var b=new ActionButton{Zoom=scale,FlatStyle=FlatStyle.Flat,Font=F(14,true),ForeColor=ink,BackColor=edge,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(s,e)=>click();
            return Put(b,x,y,w,h);
        }
        void Box(int x,int y,int w,int h,Color color) {
            Put(new Panel{BackColor=color},x,y,w,h);
        }
        void SelectLimit(int n){limit=limit==n?0:n;RefreshPlan();}
        public Window(){
            Text="Dark Ages Space Saver   /   DOOM: The Dark Ages";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AutoScaleMode=AutoScaleMode.None;
            using(var g=CreateGraphics()) {
                var screen=Screen.FromControl(this).WorkingArea;
                scale=Math.Min(g.DpiX/96f,Math.Min((screen.Width-24)/792f,(screen.Height-56)/620f));
            }
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;BackColor=bg;ClientSize=new Size(S(792),S(620));
            Box(0,0,792,76,Color.Black);
            Put(new PictureBox{Image=Hud.Resource("logo"),BackColor=Color.Black,SizeMode=PictureBoxSizeMode.Zoom},12,2,65,70);
            var title=L(78,9,500,35,25,ink,true);
            title.Text="DARK AGES SPACE SAVER";title.BackColor=Color.Black;
            subtitle=L(79,43,499,22,13,muted);subtitle.BackColor=Color.Black;
            GitHubLink.Add(B,hints,"https://github.com/MAXiMusPipe/Dark-Ages-Space-Saver",()=>ru,Warn);
            lang=B(683,19,85,38,()=>{ru=!ru;RefreshPlan();});lang.Symbol="🌐";
            path=L(24,82,594,36,14,muted);
            browse=B(630,83,138,34,Choose);
            Box(22,126,748,100,Color.Black);
            now=Put(new Meter(scale,"📦"),24,128,247,96);
            after=Put(new Meter(scale,"🗜️"),272,128,247,96);
            gain=Put(new Meter(scale,"💾"),520,128,248,96);
            caption=L(24,234,161,25,12,mint,true);
            Box(172,247,245,1,edge);
            tag=L(423,234,345,25,13,muted);tag.TextAlign=ContentAlignment.MiddleRight;
            var stripe=Color.FromArgb(232,47,35);
            Box(11,282,3,63,stripe);
            Box(11,390,3,45,stripe);
            Box(11,469,3,44,stripe);
            tex=L(24,277,411,30,19,ink,true);
            texNote=L(24,308,411,43,14,muted);
            mid=B(518,267,122,94,()=>SelectLimit(2048));mid.Pixels=2048;
            low=B(646,267,122,94,()=>SelectLimit(1024));low.Pixels=1024;
            Box(24,374,744,1,edge);
            intro=L(24,384,460,29,19,ink,true);
            introNote=L(24,414,487,24,14,muted);
            video=B(646,392,122,40,()=>{removeIntro=!removeIntro;RefreshPlan();});
            Box(24,453,744,1,edge);
            status=L(24,465,744,26,15,ink,true);
            detail=L(24,492,744,23,13,muted);
            bar=Put(new ProgressRail{BackColor=bg},24,519,744,20);
            verify=B(24,550,157,46,async ()=>await Scan(true));verify.Symbol="✅";
            restore=B(190,550,244,46,Restore);
            apply=B(474,550,294,46,async ()=>{if(busy)stop?.Cancel();else await Apply();});
            apply.Primary=true;
            Disposed+=(s,e)=>hints.Dispose();
            FormClosing+=(s,e)=>{if(busy){stop?.Cancel();e.Cancel=true;}};
            root=FindGame();
            RefreshPlan();
            Shown+=async (s,e)=>{if(root!=null) await Scan(false);};
        }
        void Warn(string m)=>MessageBox.Show(this,m,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        bool Confirm(string m)=> MessageBox.Show(this,m,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Information,
            MessageBoxDefaultButton.Button2)==DialogResult.Yes;

        async void Choose()
        {
            using var dialog = new OpenFileDialog {
                Title = T("Выбери DOOMTheDarkAges.exe","Select DOOMTheDarkAges.exe"),
                Filter = "DOOM: The Dark Ages|DOOMTheDarkAges.exe",
                FileName = "DOOMTheDarkAges.exe"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (!Path.GetFileName(dialog.FileName).Equals("DOOMTheDarkAges.exe",StringComparison.OrdinalIgnoreCase)) {
                Warn(T("Выбери DOOMTheDarkAges.exe.","Select DOOMTheDarkAges.exe."));
                return;
            }
            root = Path.GetDirectoryName(dialog.FileName);
            current = null;
            await Scan(false);
        }

        bool HasManifest => root != null && File.Exists(Path.Combine(root,@"..\..\appmanifest_3017860.acf"));

        void Restore()
        {
            if (!Confirm(T("Восстановить исходные файлы игры через Steam?\n\nSteam проверит игру и заново скачает изменённые файлы. Загрузка может занять десятки ГБ и затронуть установленные моды.",
                "Restore the original game files through Steam?\n\nSteam will check the game and download changed files again. This may take tens of GB and overwrite installed mods."))) return;
            try {
                if (Process.GetProcessesByName("DOOMTheDarkAges").Length != 0 ||
                    Process.GetProcessesByName("idTechLauncher").Length != 0)
                    throw new IOException(T("Закрой игру и лаунчер.","Close the game and launcher."));
                Process.Start(new ProcessStartInfo("steam://validate/3017860"){UseShellExecute=true});
                current=null;
                RefreshPlan();
                status.Text=T("Дождись завершения загрузок в Steam и нажми «Проверить».",
                    "Wait for Steam downloads to finish, then click Verify.");
            } catch(Exception e) { Warn(e.Message); }
        }

        void Active(ActionButton button,bool selected)
        {
            button.Selected=selected;
            button.Invalidate();
        }

        int TextureOption => current?.Build==null || limit==0 ? 0 : limit==2048 ? 1 : 2;
        int Option => TextureOption + (removeIntro ? Archive.RemoveIntro : 0);
        long Saved => current==null ? 0 : current.Files.Sum(f=>f.Savings[Option]);
        long Required => current.Files.Where(f=>f.Savings[Option]>0).Max(f=>f.Size-f.Savings[Option])+(64L<<20);

        string Space(long bytes) => bytes>0 && bytes<(1L<<30)
            ? (bytes/1048576d).ToString("F2",CultureInfo.GetCultureInfo(ru?"ru-RU":"en-US"))+T(" МиБ"," MiB")
            : GB(bytes);

        string ChangeSummary()
        {
            string message=T("Применить выбранные изменения?","Apply the selected changes?")+"\n\n";
            if(current.Files.Any(f=>f.Savings[TextureOption]>0))
                message+=T($"• Уменьшить часть текстур до {limit} пикселей. Вблизи детали могут стать менее чёткими.\n",
                    $"• Limit some textures to {limit} pixels. Fine details may look softer up close.\n");
            if(removeIntro)
                message+=T("• Сократить заставку до одного кадра.\n","• Shorten the startup video to one frame.\n");
            message+="\n"+T($"Освободится около {Space(Saved)}.",$"Estimated space saved: {Space(Saved)}.");
            message+="\n\n"+T("Резервные копии не сохраняются. Если игра не запустится, ",
                "No backups are kept. If the game fails to start, ");
            message+=current.Build!=null
                ? T("нажми «Восстановить через Steam». Steam скачает исходные файлы заново и может заменить моды.",
                    "choose Restore via Steam. Steam will download the original files again and may overwrite mods.")
                : T("проверь файлы игры через свою платформу или переустанови игру.",
                    "verify the files through your game platform or reinstall the game.");
            return message;
        }

        void RefreshPlan()
        {
            lang.Text=ru?"EN":"RU";
            lang.AccessibleName="🌐 "+lang.Text;
            bool steam=HasManifest;
            subtitle.Text=T("Уменьши размер DOOM: The Dark Ages на диске","Free up disk space in DOOM: The Dark Ages") +
                (steam ? "    /    STEAM" : "") + "    •    0.1 ALPHA";
            browse.Text=T("Найти игру","Find game");
            path.Text=root??T("Не нашёл DOOM: The Dark Ages в библиотеках Steam.","Couldn't find DOOM: The Dark Ages in your Steam libraries.");
            now.Title=T("ИГРА СЕЙЧАС","GAME SIZE");
            after.Title=T("ПОСЛЕ ИЗМЕНЕНИЙ","AFTER CHANGES");
            gain.Title=T("ОСВОБОДИТСЯ","YOU’LL SAVE");
            foreach(var meter in new[]{now,after,gain}) {
                meter.AccessibleName=meter.Title+" "+meter.Symbol;
                meter.Invalidate();
            }
            caption.Text=T("ЧТО ИЗМЕНИТЬ","OPTIONS");
            tag.Text=steam ? "Steam   /   Build "+(current?.Build ?? "—") : "";
            tex.Text=T("Сжатие текстур","Texture compression");
            texNote.Text=limit==0
                ? T("Выбери разрешение, чтобы уменьшить размер игры.",
                    "Choose a texture size to save disk space.")
                : T($"Часть текстур — до {limit} пикселей.\n",
                    $"Selected textures up to {limit} pixels on the longest side.\n") +
                    (limit==1024
                        ? T("Больше места, но вблизи детали могут размыться.",
                            "Saves the most space. Fine details may look softer.")
                        : T("Сохраняет больше деталей, чем режим 1024 px.",
                            "Preserves more fine detail than 1024 px."));
            intro.Text=T("Заставка при запуске","Startup video");
            long introBytes=current?.Files.Sum(f=>f.Savings[Archive.RemoveIntro]) ?? 0;
            introNote.Text=introBytes>0
                ? T($"Убрать логотипы перед меню и освободить {Space(introBytes)}.",
                    $"Skip the logos before the menu and save {Space(introBytes)}.")
                : current==null ? T("Доступность зависит от версии игры.","Availability depends on your game version.")
                : T("Заставка уже убрана или её версия пока не поддерживается.","The video is already removed or its version is unsupported.");
            mid.Text="2048 px";low.Text="1024 px";
            Active(mid,limit==2048);Active(low,limit==1024);
            verify.Hint=T("Без изменения файлов","Read-only file check");

            hints.SetToolTip(verify,T("Узнать, сколько места можно освободить.","See how much space you can save."));
            foreach(var choice in new[]{mid,low,video})
                hints.SetToolTip(choice,T("Нажми ещё раз, чтобы снять выбор.","Click again to deselect."));
            verify.Text=T("Проверить","Verify");
            restore.Text=T("Восстановить через Steam","Restore via Steam");
            apply.Text=T("Оптимизировать","Optimize");
            video.Text=introBytes>0 ? T("Убрать","Remove") : "—";
            video.Enabled=!busy && introBytes>0;
            Active(video,removeIntro && introBytes>0);
            lang.Enabled=browse.Enabled=!busy;
            mid.Enabled=low.Enabled=restore.Enabled=!busy && steam;
            verify.Enabled=!busy && root!=null;
            if (!steam) {
                Active(mid,false);
                Active(low,false);
                texNote.Text=T("Для обработки текстур нужна установка Steam.","Texture optimization requires a Steam installation.");
            }
            apply.Enabled=!busy && Saved>0;
            now.Text=after.Text=gain.Text="—";
            bar.Fraction=0;
            status.Text=root==null ? T("Нажми «Найти игру» и выбери DOOMTheDarkAges.exe.",
                "Click Find game and select DOOMTheDarkAges.exe.") :
                T("Нажми «Проверить», чтобы узнать, сколько места можно освободить.","Click Verify to see how much space you can save.");
            detail.Text=T("Чтобы вернуть исходные файлы, нажми «Восстановить через Steam».",
                "To get the original files back, choose Restore via Steam.");
            if (!steam) {
                detail.Text=T("Вернуть исходные файлы можно через проверку файлов игры или переустановку.",
                    "Verify the game files or reinstall the game to restore the originals.");
            }
            if(current==null) return;
            now.Text=GB(current.Total);
            after.Text=GB(current.Total-Saved);
            gain.Text=Space(Saved);
            status.Text=Saved>0
                ? T($"На время оптимизации понадобится до {Space(Required)} свободного места.",
                    $"You’ll need up to {Space(Required)} of temporary disk space.")
                : T("Выбери, что хочешь изменить.","Choose what you’d like to change.");
            if(TextureOption!=0 && Saved==0) status.Text=T("В этом режиме больше места освободить не получится.","This setting won’t free up any more space.");
        }

        async Task Scan(bool verifyTables)
        {
            removeIntro=false;
            current=null;
            busy=true;
            RefreshPlan();
            string label=T("Проверяем файлы игры","Checking game files");
            status.Text=label+"   0%";
            var progress=new Progress<(double Fraction, string Name)>(step=>{
                bar.Fraction=step.Fraction;
                status.Text=$"{label}   {(int)(step.Fraction*100)}%";
                detail.Text=step.Name;
            });
            try {
                var result=await Task.Run(()=>new Scanner(root,progress));
                if(result.Build!=null && !result.Known && !result.Cached && !Confirm($"Steam {result.Build}\n" +
                    T("Эта версия игры или её файлы отличаются от проверенной сборки. Проверить, какие изменения доступны?\n\nЭто может занять чуть больше времени. Файлы игры останутся на месте.",
                      "Your game version or files differ from the tested build. Check which options are available?\n\nThis may take a little longer. The check leaves your game files unchanged."))) return;
                await Task.Run(()=>result.Analyze(verifyTables,progress));
                current=result;
            } catch(Exception e) { Warn(e.Message); }
            finally { busy=false; RefreshPlan(); }
            if(current==null) return;
            bar.Fraction=1;
            if(verifyTables)
                detail.Text=T($"Проверка завершена   100%   •   Архивов: {current.Files.Count}. Файлы игры не изменены.",
                    $"Check complete   100%   •   {current.Files.Count} archives. Game files unchanged.");
        }

        async Task Apply()
        {
            if(current==null || Saved==0) return;
            if(!Confirm(ChangeSummary())) return;
            busy=true;
            stop=new CancellationTokenSource();
            RefreshPlan();
            apply.Enabled=true;
            apply.Text=T("Остановить","Stop");
            int count=current.Files.Count(f=>f.Savings[Option]>0);
            int started=0;
            var progress=new Progress<string>(name=>{
                if(!busy || stop==null) return;
                bar.Fraction=(double)started/count;
                status.Text=$"{++started} / {count}    {name}";
            });
            try {
                await Task.Run(()=>current.Apply(Option,((IProgress<string>)progress).Report,stop.Token));
                bar.Fraction=1;
                MessageBox.Show(this,T("Готово. Проверь запуск игры.","Completed. Test game startup."),Text);
            } catch(Exception error) {
                string reason=error is OperationCanceledException ? T("Остановлено.","Stopped.") : error.Message;
                Warn(reason+"\n"+T("Часть изменений могла сохраниться. Нажми «Проверить», чтобы увидеть текущий размер игры.",
                    "Some changes may have been applied. Click Verify to see the current game size."));
            } finally {
                stop.Dispose();
                stop=null;
                busy=false;
                removeIntro=false;
                current=null;
                RefreshPlan();
            }
        }
    }
}
