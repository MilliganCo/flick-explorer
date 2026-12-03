using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace ExplorerFlick;
sealed class SlingAim : Window {
    readonly Canvas canvas=new(){IsHitTestVisible=false};
    readonly Point anchor;
    readonly Rect bounds;
    Point? previous;
    readonly Func<Point> read;
    readonly FrameworkElement badge;
    readonly Border? moveTag;
    readonly DispatcherTimer timer=new(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(15)};
    readonly Line top=new(){Stroke=new SolidColorBrush(Color.FromRgb(106,172,255)),StrokeThickness=3,StrokeStartLineCap=PenLineCap.Round};
    readonly Line lower=new(){Stroke=new SolidColorBrush(Color.FromRgb(141,199,255)),StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round};
    readonly Ellipse marker=new(){Width=15,Height=15,Stroke=new SolidColorBrush(Color.FromRgb(153,205,255)),StrokeThickness=2,Fill=new SolidColorBrush(Color.FromArgb(175,24,43,63))};
    readonly Ellipse[] dots=Enumerable.Range(0,29).Select(i=>new Ellipse{
        Width=i%3==0?6:4,Height=i%3==0?6:4,Fill=new SolidColorBrush(Color.FromRgb(180,220,255)),Opacity=.85-i*.018
    }).ToArray();
    public SlingAim(Point anchor,Func<Point> read,ImageSource? icon,int count,bool move=false){
        this.anchor=anchor; bounds=Win.MonitorBounds(anchor);this.read=read;badge=FileVisual.Badge(icon,count);
        Width=1;Height=1;Left=0;Top=0;WindowStyle=WindowStyle.None;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        ResizeMode=ResizeMode.NoResize;Content=canvas;
        foreach(var d in dots)canvas.Children.Add(d);
        canvas.Children.Add(top);canvas.Children.Add(lower);canvas.Children.Add(marker);canvas.Children.Add(badge);
        if(move){
            moveTag=new Border{Background=new SolidColorBrush(Color.FromRgb(117,72,13)),CornerRadius=new CornerRadius(6),
                Padding=new Thickness(8,4,8,4),Child=new TextBlock{Text="ПЕРЕМЕЩЕНИЕ",Foreground=Brushes.White,FontWeight=FontWeights.SemiBold}};
            canvas.Children.Add(moveTag);
        }
        SourceInitialized+=(_,_)=>Win.StyleOverlay(new WindowInteropHelper(this).Handle);
        Loaded+=(_,_)=>{
            var h=new WindowInteropHelper(this).Handle;
            if(!Win.SetWindowPos(h,new nint(-1),(int)bounds.Left,(int)bounds.Top,(int)bounds.Width,(int)bounds.Height,0x50)){Close();return;}
            Refresh();timer.Start();
        };
        timer.Tick+=(_,_)=>Refresh();
        Closed+=(_,_)=>timer.Stop();
    }
    void Refresh(){
        var cursor=read();if(previous==cursor)return;previous=cursor;
        var shot=Shot.FromPull(anchor,cursor);var flight=shot.HasValue?new BouncePath(shot.Value,bounds):null;
        var pouch=Shot.Pouch(anchor,cursor);
        var a=canvas.PointFromScreen(anchor);var b=canvas.PointFromScreen(pouch);
        var delta=b-a;var d=delta.Length;
        var side=d<1?new Vector(0,8):new Vector(-delta.Y,delta.X)* (8/d);
        bool stretched=d>=2;
        top.Visibility=lower.Visibility=stretched?Visibility.Visible:Visibility.Hidden;
        Set(top,a+side,b);Set(lower,a-side,b);
        Place(marker,a,7.5,7.5);Place(badge,b,28,26);
        if(moveTag!=null)Place(moveTag,new Point(b.X,b.Y+59),52,0);
        for(int i=0;i<dots.Length;i++){
            var dot=dots[i];double seconds=(i+1)*.047;
            dot.Visibility=flight==null||seconds>flight.Length?Visibility.Hidden:Visibility.Visible;
            if(flight!=null&&seconds<=flight.Length)Place(dot,canvas.PointFromScreen(flight.At(seconds).Point),dot.Width/2,dot.Height/2);
        }
    }
    static void Set(Line line,Point a,Point b){line.X1=a.X;line.Y1=a.Y;line.X2=b.X;line.Y2=b.Y;}
    static void Place(UIElement e,Point p,double dx,double dy){Canvas.SetLeft(e,p.X-dx);Canvas.SetTop(e,p.Y-dy);}
}
