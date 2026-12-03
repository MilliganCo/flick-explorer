using System.Windows;
namespace ExplorerFlick;
readonly struct Shot {
    public const double Lifetime = 1.18;
    public const double Gravity = 1650;
    readonly Point origin;
    readonly Vector velocity;
    public Vector InitialVelocity=>velocity;
    public const double MaxStretch = 175;
    Shot(Point origin,Vector velocity) {this.origin=origin;this.velocity=velocity;}
    public static Point Pouch(Point anchor,Point cursor) {
        var pull=cursor-anchor;
        return pull.Length>MaxStretch?anchor+pull/pull.Length*MaxStretch:cursor;
    }
    public static Shot? FromPull(Point anchor,Point cursor) {
        var pull=anchor-cursor;
        if(!double.IsFinite(pull.X)||!double.IsFinite(pull.Y)||pull.Length<18)return null;
        var pouch=Pouch(anchor,cursor);
        return new Shot(pouch,(anchor-pouch)*16.5);
    }
    public Point At(double seconds)=>origin+velocity*seconds+new Vector(0,.5*Gravity*seconds*seconds);
    public Rect Envelope() {
        var r=new Rect(origin,new Size(1,1));
        r.Union(At(Lifetime));
        if(velocity.Y<0&&-velocity.Y/Gravity<Lifetime)r.Union(At(-velocity.Y/Gravity));
        r.Inflate(78,78);return r;
    }
    public (T id,Point point)? Sweep<T>(double since,double until,Rect desktop,Func<Point,T> visibleHit) where T:struct {
        until=Math.Min(Lifetime,until);
        since=Math.Max(.036,since);
        if(since>until)return null;
        int steps=Math.Max(1,(int)Math.Ceiling((until-since)*250));
        for(int i=0;i<=steps;i++){
            double t=since+(until-since)*i/steps;
            var p=At(t);
            if(!desktop.Contains(p))return null;
            var winner=visibleHit(p);
            if(!EqualityComparer<T>.Default.Equals(winner,default))return (winner,p);
        }
        return null;
    }
}
