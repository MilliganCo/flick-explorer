using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Diagnostics;
namespace ExplorerFlick;
sealed class Overlay : Window {
    readonly Canvas canvas=new(){IsHitTestVisible=false}; readonly Rect target;
    readonly Point start;
    readonly int count; readonly ImageSource? icon; readonly Vector release; readonly Point? landing;
    public Overlay(Point point,Rect dst,int count, ImageSource? icon=null, Vector speed=default,Point? landingAt=null) {
        start=point;target=dst;this.count=count;this.icon=icon;release=speed;landing=landingAt;
        Width=400;Height=300;Left=0;Top=0;WindowStyle=WindowStyle.None;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        ResizeMode=ResizeMode.NoResize;Content=canvas;
        SourceInitialized+=(_,_)=>{
            var h=new WindowInteropHelper(this).Handle;
            Win.StyleOverlay(h);
        };
        Loaded+=(_,_)=>Draw();
    }
    void Draw() {
        var h=new WindowInteropHelper(this).Handle;
        var near=Rect.Union(new Rect(start,new Size(1,1)),target);near.Inflate(35,80);
        var desktop=new Rect(Win.GetSystemMetrics(76),Win.GetSystemMetrics(77),Win.GetSystemMetrics(78),Win.GetSystemMetrics(79));
        near.Intersect(desktop); if(near.IsEmpty||near.Width<1||near.Height<1){Close();return;}
        int l=(int)Math.Floor(near.Left),t=(int)Math.Floor(near.Top);
        if(!Win.SetWindowPos(h,new nint(-1),l,t,(int)Math.Ceiling(near.Width),(int)Math.Ceiling(near.Height),0x0010|0x0040)){Close();return;}
        var a=canvas.PointFromScreen(start);
        var tl=canvas.PointFromScreen(target.TopLeft);var br=canvas.PointFromScreen(target.BottomRight);
        var b=landing is Point lnd ? canvas.PointFromScreen(lnd) : new Point((tl.X+br.X)/2,tl.Y+Math.Min(64,(br.Y-tl.Y)/3));
        var delta=b-a; var dist=delta.Length;
        var dir=dist>1?delta/dist:new Vector(1,0);
        var kick=release.Length>.1?release/release.Length:dir;
        if(Vector.Multiply(kick,dir)<.25)kick=dir;
        var c1=a+kick*(dist*.36)+new Vector(0,-Math.Min(24,dist*.10));
        var c2=b-dir*(dist*.20)+new Vector(0,-Math.Min(20,dist*.08));
        static SolidColorBrush B(byte a,byte r,byte g,byte b)=>new(Color.FromArgb(a,r,g,b));
        var border=new Border{CornerRadius=new CornerRadius(9),BorderBrush=B(215,115,181,255),BorderThickness=new Thickness(2),Background=B(19,86,151,255),Opacity=.45,Width=Math.Max(1,br.X-tl.X-4),Height=Math.Max(1,br.Y-tl.Y-4)};
        Canvas.SetLeft(border,tl.X+2);Canvas.SetTop(border,tl.Y+2);canvas.Children.Add(border);
        var badge=FileVisual.Badge(icon,count);
        var transform=new ScaleTransform(1,1);badge.RenderTransform=transform;badge.RenderTransformOrigin=new Point(.5,.5);
        canvas.Children.Add(badge);
        var flyMs=Math.Clamp(85+dist*.38,110,235);
        var sw=Stopwatch.StartNew();
        EventHandler? tick=null;
        tick=(_,_)=>{
            double q=Math.Clamp(sw.Elapsed.TotalMilliseconds/flyMs,0,1);
            var p=At(1-Math.Pow(1-q,2));
            Canvas.SetLeft(badge,p.X-28);Canvas.SetTop(badge,p.Y-26);
            var into=Math.Clamp((q-.64)/.36,0,1);
            transform.ScaleX=transform.ScaleY=1-.46*into;badge.Opacity=1-into;
            border.Opacity=q<1?.43+.45*q:.88*Math.Clamp(1-(sw.Elapsed.TotalMilliseconds-flyMs)/240,0,1);
            if(sw.Elapsed.TotalMilliseconds>=flyMs+240){CompositionTarget.Rendering-=tick;Close();}
        };
        Canvas.SetLeft(badge,a.X-28);Canvas.SetTop(badge,a.Y-26);
        Closed+=(_,_)=>CompositionTarget.Rendering-=tick;
        CompositionTarget.Rendering+=tick;
        Point At(double u){
            var v=1-u;
            return new(v*v*v*a.X+3*v*v*u*c1.X+3*v*u*u*c2.X+u*u*u*b.X,
                       v*v*v*a.Y+3*v*v*u*c1.Y+3*v*u*u*c2.Y+u*u*u*b.Y);
        }
    }
}
