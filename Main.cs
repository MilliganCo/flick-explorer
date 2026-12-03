using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace ExplorerFlick;
static class Program {
    [STAThread] static int Main(string[] args){
        if(args.Length==2&&args[0]=="--selftest"){
            try {File.WriteAllText(args[1],Tests.Run());return 0;}
            catch(Exception ex){File.WriteAllText(args[1],"FAIL: "+ex);return 1;}
        }
        if(args.Length==4&&args[0]=="--shell-test")return ShellTest(args);
        using var single=new System.Threading.Mutex(true,@"Local\ExplorerFlick-dot",out bool first);
        if(!first){MessageBox.Show("Flick Explorer is already running.");return 2;}
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        var win=new MainWindow();return app.Run(win);
    }
    static int ShellTest(string[] args){
        try {
            var source=Path.GetFullPath(args[1]);var target=Path.GetFullPath(args[2]);
            var views=ShellView.Read();
            var a=views.Single(x=>string.Equals(x.Directory,source,StringComparison.OrdinalIgnoreCase));
            var b=views.Single(x=>string.Equals(x.Directory,target,StringComparison.OrdinalIgnoreCase));
            var s=ShellView.Read(a.Handle).Single(v=>v.Handle==a.Handle);
            if(s.Files.Length==0)throw new Exception("Empty Explorer selection");
            var pos=new Point(a.Bounds.Left+a.Bounds.Width/2,a.Bounds.Top+a.Bounds.Height/2);
            var end=new Point(b.Bounds.Left+b.Bounds.Width/2,b.Bounds.Top+b.Bounds.Height/2);
            if(Flick.Pick(pos,end,new[]{(b.Handle,b.Bounds)})!=b.Handle)throw new Exception("Target not picked");
            var w=new Overlay(pos,b.Bounds,s.Files.Length);
            var app=new Application{ShutdownMode=ShutdownMode.OnLastWindowClose};
            var watch=Stopwatch.StartNew(); var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
            timer.Tick+=(_,_)=>{timer.Stop();w.Close();};
            timer.Start();app.Run(w);timer.Stop();
            if(watch.ElapsedMilliseconds is <280 or >2800)throw new Exception("Overlay did not animate and close normally");
            File.WriteAllText(args[3],"PASS Explorer selection, distinct target and WPF animation: "+s.Files.Length);
            return 0;
        } catch(Exception ex){File.WriteAllText(args[3],"FAIL: "+ex);return 1;}
    }
}
sealed class MainWindow : Window {
    nint hook=0, source=0;
    Win.Hook? callback;
    Point from, cursor;
    int generation;
    View? armedSource;
    SlingAim? ghost;
    ImageSource? icon;
    bool armed=false,busy=false,captured=false,cancelled=false,moveGesture=false;
    readonly Button button=new(){Content="Enable",Height=38,Width=140};
    readonly TextBlock state=new(){Text="Disabled.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,16,0,0)};
    public MainWindow(){
        Title="Flick Explorer";Width=490;Height=290;ResizeMode=ResizeMode.CanMinimize;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var panel=new StackPanel{Margin=new Thickness(22)};
        panel.Children.Add(new TextBlock{Text="Flick files between windows",FontSize=21,FontWeight=FontWeights.SemiBold});
        panel.Children.Add(new TextBlock{Text="Select files in File Explorer. Hold Alt and the left mouse button to copy, or Alt + Shift and the left mouse button to move. Pull away from the destination and release the mouse button first. Press Esc to cancel. Existing files are never overwritten.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,12)});
        button.HorizontalAlignment=HorizontalAlignment.Left;panel.Children.Add(button);panel.Children.Add(state);Content=panel;
        button.Click+=(_,_)=>Toggle();Closing+=(_,_)=>StopHook();
    }
    void Toggle() {
        if(armed){if(captured)return;StopHook();state.Text="Disabled.";button.Content="Enable";return;}
        callback=OnMouse;
        hook=Win.SetWindowsHookEx(Win.MouseLL,callback,Win.GetModuleHandle(null),0);
        if(hook==0){state.Text="Could not enable the mouse gesture. Windows error: "+Marshal.GetLastWin32Error();return;}
        armed=true;button.Content="Disable";state.Text="Enabled. Switch to File Explorer. Close this window to quit.";
    }
    void StopHook(){armed=false;captured=false;CloseGhost();if(hook!=0){Win.UnhookWindowsHookEx(hook);hook=0;}}
    void CloseGhost(){var item=ghost;ghost=null;item?.Close();}
    Point PhysicalCursor(){
        if(captured&&Win.GetCursorPos(out var p))cursor=new Point(p.X,p.Y);
        if(captured&&!cancelled&&(Win.Pressed(Win.Esc)||!Win.Pressed(Win.Alt)||(moveGesture&&!Win.Pressed(Win.Shift)))){
            cancelled=true;Dispatcher.BeginInvoke(CloseGhost);
        }
        return cursor;
    }
    void BeginGhost(int id,nint handle){
        if(!armed||!captured||cancelled||id!=generation)return;
        try {
            armedSource=ShellView.Read(handle).SingleOrDefault(x=>x.Handle==handle);
            if(armedSource==null||armedSource.Files.Length==0)return;
            icon=FileVisual.Icon(armedSource.Files[0]);
            if(armed&&captured&&!cancelled&&id==generation){ghost=new SlingAim(from,PhysicalCursor,icon,armedSource.Files.Length,moveGesture);ghost.Show();}
        } catch(Exception ex){state.Text="Could not read the selected files: "+ex.GetType().Name;}
    }
    nint OnMouse(int n,nint w,nint l){
        if(n<0||!armed)return Win.CallNextHookEx(hook,n,w,l);
        var msg=(int)w;
        if(captured&&msg==Win.Move){
            var p=Marshal.PtrToStructure<Win.Mouse>(l).Pos;
            if(!cancelled&&(Win.Pressed(Win.Esc)||!Win.Pressed(Win.Alt)||(moveGesture&&!Win.Pressed(Win.Shift)))){cancelled=true;Dispatcher.BeginInvoke(CloseGhost);}
            cursor=new Point(p.X,p.Y);
        }
        if(msg==Win.Up&&captured){
            var p=Marshal.PtrToStructure<Win.Mouse>(l).Pos;
            var a=from;var b=new Point(p.X,p.Y);var h=source;
            cursor=b;
            var move=moveGesture;
            var ok=!cancelled&&Win.Pressed(Win.Alt)&&!Win.Pressed(Win.Esc)&&(!move||Win.Pressed(Win.Shift));
            captured=false;
            if(ok){busy=true;Dispatcher.BeginInvoke(()=>Resolve(h,a,b,move));}
            else Dispatcher.BeginInvoke(CloseGhost);
            return 1;
        }
        if(msg==Win.Down&&!busy&&!captured&&Win.Pressed(Win.Alt)){
            var p=Marshal.PtrToStructure<Win.Mouse>(l).Pos;var h=Win.GetForegroundWindow();
            if(Win.Explorer(h)&&Win.GetAncestor(Win.WindowFromPoint(p),2)==h){
                moveGesture=Win.Pressed(Win.Shift);source=h;from=new Point(p.X,p.Y);cancelled=false;captured=true;
                armedSource=null;icon=null;cursor=from;
                int id=++generation;Dispatcher.BeginInvoke(()=>BeginGhost(id,h));return 1;
            }
        }
        return Win.CallNextHookEx(hook,n,w,l);
    }
    async void Resolve(nint h,Point a,Point b,bool move) {
        try {
            if(!armed||!Win.Explorer(h)||Win.GetForegroundWindow()!=h){state.Text="Gesture canceled.";return;}
            var list=ShellView.Read(h);var now=list.SingleOrDefault(v=>v.Handle==h);
            var selection=armedSource??(move?null:now);
            if(now==null||selection==null||selection.Files.Length==0||!SamePath(now.Directory,selection.Directory)||
                !now.Files.SequenceEqual(selection.Files,StringComparer.OrdinalIgnoreCase)){
                state.Text="Gesture canceled: could not confirm the selection.";return;
            }
            var shot=Shot.FromPull(a,b);
            if(shot==null){state.Text="Pull farther to flick. No files changed.";return;}
            var targets=list.Where(v=>v.Handle!=h&&!SamePath(v.Directory,selection.Directory)).ToDictionary(v=>v.Handle);
            var flight=new BouncePath(shot.Value,Win.MonitorBounds(a));
            var flying=new BallisticOverlay(flight,icon??FileVisual.Icon(selection.Files[0]),selection.Files.Length,
                point=>{
                    var root=Win.RootAt(point);
                    if(!targets.TryGetValue(root,out var was)||!Win.IsWindowVisible(root)||Win.IsIconic(root))return 0;
                    var rect=Win.Bounds(was.Handle);
                    if(rect.IsEmpty)return 0;rect.Inflate(-Math.Min(9,rect.Width/3),-Math.Min(9,rect.Height/3));
                    return rect.Contains(point)?root:0;
                },
                ()=>!armed||Win.GetForegroundWindow()!=h||Win.Pressed(Win.Esc));
            flying.Show();CloseGhost();
            var id=await flying.Outcome.Task;
            if(id==0){state.Text="Missed or canceled. No files changed.";return;}
            var target=targets[id];
            if(!armed||Win.Pressed(Win.Esc)||!ShellView.Read().Any(v=>v.Handle==target.Handle&&SamePath(v.Directory,target.Directory))){
                state.Text="Destination unavailable. No files changed.";return;
            }
            state.Text=move?"Moving...":"Copying...";
            var result=await Task.Run(()=>move?Flick.Move(selection.Files,target.Directory):Flick.Copy(selection.Files,target.Directory));
            state.Text=$"{(move?"Moved":"Copied")}: {result.Copied}. Skipped: {result.Skipped}. Failed: {result.Failed}.";
        } catch(Exception ex){state.Text="Operation stopped: "+ex.GetType().Name;}
        finally{CloseGhost();armedSource=null;icon=null;busy=false;}
    }
    static bool SamePath(string a,string b)=>string.Equals(a,b,StringComparison.OrdinalIgnoreCase);
}
