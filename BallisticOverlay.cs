using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
namespace ExplorerFlick;
sealed class BallisticOverlay : Window {
    readonly Canvas canvas=new(){IsHitTestVisible=false};
    readonly BouncePath shot; readonly Func<Point,nint> targetAt; readonly Func<bool> cancel;
    readonly ImageSource? icon; readonly int count;
    public TaskCompletionSource<nint> Outcome {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public BallisticOverlay(BouncePath shot,ImageSource? icon,int count,Func<Point,nint> targetAt,Func<bool> cancel) {
        this.shot=shot;this.icon=icon;this.count=count;this.targetAt=targetAt;this.cancel=cancel;
        Width=1;Height=1;Left=0;Top=0;WindowStyle=WindowStyle.None;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        ResizeMode=ResizeMode.NoResize;Content=canvas;
        SourceInitialized+=(_,_)=>Win.StyleOverlay(new WindowInteropHelper(this).Handle);
        Loaded+=(_,_)=>Run();
        Closed+=(_,_)=>Outcome.TrySetResult(0);
    }
    void Run() {
        var h=new WindowInteropHelper(this).Handle;
        var b=shot.Bounds;
        if(!Win.SetWindowPos(h,new nint(-1),(int)b.Left,(int)b.Top,(int)b.Width,(int)b.Height,0x50)){Close();return;}
        var badge=FileVisual.Badge(icon,count);var scale=new ScaleTransform();var rotate=new RotateTransform();
        var group=new TransformGroup();group.Children.Add(scale);group.Children.Add(rotate);
        badge.RenderTransformOrigin=new Point(.5,.5);badge.RenderTransform=group;
        var blue=new SolidColorBrush(Color.FromRgb(133,207,255));var orange=new SolidColorBrush(Color.FromRgb(255,188,117));
        var dots=Enumerable.Range(0,11).Select(i=>new Ellipse{Width=9-i*.63,Height=9-i*.63,Fill=blue,Opacity=0}).ToArray();
        foreach(var d in dots)canvas.Children.Add(d);
        var ring=new Ellipse{Stroke=orange,StrokeThickness=3,Opacity=0};
        var sparks=Enumerable.Range(0,7).Select(_=>new Ellipse{Width=4,Height=4,Fill=orange,Opacity=0}).ToArray();
        canvas.Children.Add(ring);foreach(var s in sparks)canvas.Children.Add(s);canvas.Children.Add(badge);
        var sw=Stopwatch.StartNew();double prev=0,impact=0;int samples=1;
        FlightFrame? bump=null;
        (nint id,Point point)? hit=null;
        EventHandler? draw=null;
        void Place(UIElement item,Point px,double dx,double dy){var p=canvas.PointFromScreen(px);Canvas.SetLeft(item,p.X-dx);Canvas.SetTop(item,p.Y-dy);}
        void Burst(Point center,double age,bool land){
            var f=Math.Clamp(age/(land?.31:.28),0,1);
            ring.Width=ring.Height=16+f*(land?112:62);ring.Stroke=land?blue:orange;ring.Opacity=(1-f)*(1-f);
            Place(ring,center,ring.Width/2,ring.Height/2);
            for(int i=0;i<sparks.Length;i++){
                var t=(i+.5)*Math.Tau/sparks.Length;
                var p=center+new Vector(Math.Cos(t),Math.Sin(t))*(10+f*42);
                sparks[i].Fill=ring.Stroke;sparks[i].Opacity=.9*(1-f);Place(sparks[i],p,2,2);
            }
        }
        Place(badge,shot.At(0).Point,28,26);
        draw=(_,_)=>{
            if(cancel()){Close();return;}
            double now=sw.Elapsed.TotalSeconds;
            if(hit==null){
                hit=shot.Sweep(prev,now,targetAt);prev=now;
                if(hit.HasValue)impact=now;
            }
            if(hit is { } landed){
                var age=now-impact;var f=Math.Clamp(age/.31,0,1);
                Place(badge,landed.point,28,26);scale.ScaleX=1+.28*Math.Sin(f*Math.PI);scale.ScaleY=1-.56*f;badge.Opacity=1-f;
                Burst(landed.point,age,true);foreach(var d in dots)d.Opacity*=.74;
                if(f>=1){Outcome.TrySetResult(landed.id);Close();}
                return;
            }
            var frame=shot.At(now);
            while(samples<shot.Frames.Count&&shot.Frames[samples].Time<=now){
                var sample=shot.Frames[samples++];if(sample.Bump!=Edge.None)bump=sample;
            }
            var fade=1-Math.Clamp((now-shot.Length)/.48,0,1);
            if(fade<=0){Close();return;}
            var flex=bump.HasValue?Math.Max(0,1-(now-bump.Value.Time)/.13):0;
            bool wall=bump?.Bump.HasFlag(Edge.Wall)==true;
            scale.ScaleX=1+(wall?-.3:.24)*flex;scale.ScaleY=1+(wall?.24:-.3)*flex;
            rotate.Angle=Math.Clamp(frame.Velocity.X/125,-17,17) * (1-flex);badge.Opacity=fade;
            Place(badge,frame.Point,28,26);
            for(int i=0;i<dots.Length;i++){
                double t=now-(i+1)*.020;var d=dots[i];
                d.Opacity=t>0?(.75-i*.058)*fade*Math.Clamp(frame.Velocity.Length/380,.08,1):0;
                Place(d,shot.At(t).Point,d.Width/2,d.Height/2);
            }
            if(bump is { } contact)Burst(contact.Point,now-contact.Time,false);
        };
        Closed+=(_,_)=>CompositionTarget.Rendering-=draw;
        CompositionTarget.Rendering+=draw;
    }
}
