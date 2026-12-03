using System.Windows;
namespace ExplorerFlick;
[Flags] enum Edge { None=0, Wall=1, Ceiling=2, Floor=4 }
readonly record struct FlightFrame(double Time,Point Point,Vector Velocity,Edge Bump);
sealed class BouncePath {
    public const double MaxAge=4.2, Tick=1d/240;
    readonly List<FlightFrame> frames=new(1010);
    public IReadOnlyList<FlightFrame> Frames=>frames;
    public double Length=>frames[^1].Time;
    public Rect Bounds {get;}
    public BouncePath(Shot shot,Rect screen) {
        Bounds=screen;
        var radius=Math.Min(24,(Math.Min(screen.Width,screen.Height)-1)/2);
        var bounds=screen; bounds.Inflate(-radius,-radius);
        var p=shot.At(0);
        p=new Point(Math.Clamp(p.X,bounds.Left,bounds.Right),Math.Clamp(p.Y,bounds.Top,bounds.Bottom));
        var v=shot.InitialVelocity;
        frames.Add(new(0,p,v,Edge.None));
        bool grounded=false;
        for(int i=1;i<=(int)(MaxAge/Tick);i++){
            if(!grounded)v.Y+=Shot.Gravity*Tick;
            p+=v*Tick;
            Edge impact=Edge.None;
            if(p.X<bounds.Left||p.X>bounds.Right){
                p.X=Math.Clamp(p.X,bounds.Left,bounds.Right);v.X*=-.73;v.Y*=.94;impact|=Edge.Wall;
            }
            if(p.Y<bounds.Top){
                p.Y=bounds.Top;v.Y*=-.65;v.X*=.93;impact|=Edge.Ceiling;
            }else if(p.Y>=bounds.Bottom&&!grounded){
                p.Y=bounds.Bottom;
                if(v.Y>95){impact|=Edge.Floor;v.Y*=-.59;v.X*=.76;}
                else {grounded=true;v.Y=0;}
            }
            if(grounded)v.X*=Math.Exp(-4.3*Tick);
            frames.Add(new(i*Tick,p,v,impact));
            if(grounded&&Math.Abs(v.X)<28)break;
        }
    }
    public FlightFrame At(double t){
        if(t<=0)return frames[0];if(t>=Length)return frames[^1];
        var i=(int)(t/Tick);
        var a=frames[i];var b=frames[i+1];var f=(t-a.Time)/Tick;
        return a with {Point=a.Point+(b.Point-a.Point)*f};
    }
    public (T id,Point point)? Sweep<T>(double since,double until,Func<Point,T> at) where T:struct{
        var a=Math.Max(9,(int)Math.Ceiling(since/Tick));
        var b=Math.Min(frames.Count-1,(int)Math.Floor(until/Tick));
        for(int i=a;i<=b;i++){
            var p=frames[i].Point;var target=at(p);
            if(!EqualityComparer<T>.Default.Equals(target,default))return (target,p);
        }
        return null;
    }
}
