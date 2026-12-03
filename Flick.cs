using System.IO;
using System.Windows;
namespace ExplorerFlick;
static class Flick {
    public static T? Pick<T>(Point start, Point end, IEnumerable<(T id,Rect rect)> windows) where T:struct {
        var delta=end-start; if(delta.Length<55) return null;
        var list=windows.ToArray(); var direct=list.Where(x=>x.rect.Contains(end)).Take(2).ToArray();
        if(direct.Length!=0) return direct.Length==1?direct[0].id:null;
        var ray=delta/delta.Length;
        double max=Math.Clamp(delta.Length*2.35,210,800);
        var hits=new List<(T id,double distance)>();
        foreach(var (id,r) in list) {
            double lo=0, hi=max;
            if(Clip(end.X,ray.X,r.Left,r.Right,ref lo,ref hi)&&Clip(end.Y,ray.Y,r.Top,r.Bottom,ref lo,ref hi)) hits.Add((id,lo));
        }
        hits.Sort((x,y)=>x.distance.CompareTo(y.distance));
        if(hits.Count==0 || hits.Count>1 && hits[1].distance-hits[0].distance<18) return null;
        return hits[0].id;
    }
    public static T? PickVisible<T>(Point start,Point end,IEnumerable<(T id,Rect rect)> windows,T visibleAtEnd) where T:struct {
        if((end-start).Length<55)return null;
        var targets=windows.ToArray();
        var under=targets.Where(t=>t.rect.Contains(end)).ToArray();
        if(under.Length!=0) {
            var exact=under.Where(t=>EqualityComparer<T>.Default.Equals(t.id,visibleAtEnd)).ToArray();
            return exact.Length==1?exact[0].id:null;
        }
        return Pick(start,end,targets);
    }
    public static (T id,Point landing)? Choose<T>(Point start,Point end,Vector velocity,IEnumerable<(T id,Rect rect)> windows,Func<Point,T> at) where T:struct {
        var list=windows.ToArray(); if((end-start).Length<55)return null;
        var exact=PickVisible(start,end,list,at(end));
        if(list.Any(t=>t.rect.Contains(end))) {
            if(exact is not T id)return null;
            var r=list.Single(t=>EqualityComparer<T>.Default.Equals(t.id,id)).rect;
            var drift=velocity*28;
            if(drift.Length>35)drift=drift/drift.Length*35;
            return (id,Inset(end+drift,r));
        }
        if(velocity.Length<.58||Vector.Multiply(end-start,velocity)<=0)return null;
        var ray=velocity/velocity.Length;
        double max=Math.Min(470,velocity.Length*210);
        for(double d=12;d<=max;d+=12) {
            var point=end+ray*d;
            var visible=at(point);
            foreach(var (id,r) in list)if(r.Contains(point)&&EqualityComparer<T>.Default.Equals(id,visible))
                return (id,Inset(point+ray*23,r));
        }
        return null;
    }
    static Point Inset(Point p,Rect r) {
        double x=Math.Min(22,r.Width/2),y=Math.Min(25,r.Height/2);
        return new(Math.Clamp(p.X,r.Left+x,r.Right-x),Math.Clamp(p.Y,r.Top+y,r.Bottom-y));
    }
    static bool Clip(double p,double d,double min,double max,ref double lo,ref double hi) {
        if(Math.Abs(d)<1e-8)return p>=min&&p<=max;
        var a=(min-p)/d; var b=(max-p)/d;
        lo=Math.Max(lo,Math.Min(a,b));hi=Math.Min(hi,Math.Max(a,b));return lo<=hi;
    }
    public static bool Plain(string path,bool dir) {
        try {
            if(!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\")||path.Length<3||path[1]!=':') return false;
            path=Path.GetFullPath(path);
            if(!dir && !File.Exists(path)||dir&&!Directory.Exists(path))return false;
            for(string? p=path;p!=null;p=Path.GetDirectoryName(p))
                if((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;
            return true;
        } catch(IOException){return false;} catch(UnauthorizedAccessException){return false;} catch(ArgumentException){return false;}
    }
    public sealed record Result(int Copied,int Skipped,int Failed);
    static bool SameSource(string source,string dir) =>
        string.Equals(Path.GetFullPath(source),Path.GetFullPath(Path.Combine(dir,Path.GetFileName(source))),StringComparison.OrdinalIgnoreCase);

    static string PlaceWithoutOverwrite(string staging,string dir,string name) {
        int dot=name.LastIndexOf('.');
        string stem=dot>0?name[..dot]:name, extension=dot>0?name[dot..]:"";
        for(int n=1;n<=10000;n++) {
            string suffix=n==1?"":$" ({n.ToString(System.Globalization.CultureInfo.InvariantCulture)})";
            int limit=255-extension.Length-suffix.Length;
            if(limit<1)throw new IOException("File name is too long to add a number.");
            int keep=Math.Min(limit,stem.Length);
            if(keep>0&&keep<stem.Length&&char.IsHighSurrogate(stem[keep-1]))keep--;
            if(keep<1)throw new IOException("File name is too long to add a number.");
            string part=stem[..keep].TrimEnd(' ','.');
            if(part.Length==0)part=stem[..keep];
            string dest=Path.Combine(dir,part+suffix+extension);
            if(File.Exists(dest)||Directory.Exists(dest))continue;
            // File.Move without overwrite arbitrates races if another process takes the name after the check.
            try {File.Move(staging,dest,false);return dest;}
            catch(IOException ex) when((ex.HResult & 0xffff) is 80 or 183 || File.Exists(dest) || Directory.Exists(dest)) {}
        }
        throw new IOException("No free numbered file name.");
    }
    public static Result Move(IEnumerable<string> files,string dir) {
        int moved=0,skip=0,failed=0;
        foreach(var source in files.Distinct(StringComparer.OrdinalIgnoreCase)) {
            try {
                if(!Plain(source,false)||!Plain(dir,true)){failed++;continue;}
                if(SameSource(source,dir)){skip++;continue;}
                string dest=PlaceWithoutOverwrite(source,dir,Path.GetFileName(source));
                if(!File.Exists(source)&&File.Exists(dest))moved++;else failed++;
            } catch(IOException){failed++;} catch(UnauthorizedAccessException){failed++;}
        }
        return new(moved,skip,failed);
    }
    public static Result Copy(IEnumerable<string> files,string dir) {
        int copied=0,skip=0,failed=0;
        foreach(var source in files.Distinct(StringComparer.OrdinalIgnoreCase)) {
            string? tmp=null;
            try {
                if(!Plain(source,false)||!Plain(dir,true)){failed++;continue;}
                if(SameSource(source,dir)){skip++;continue;}
                tmp=Path.Combine(dir,".ExplorerFlick-"+Guid.NewGuid().ToString("N")+".tmp");
                File.Copy(source,tmp,false);
                PlaceWithoutOverwrite(tmp,dir,Path.GetFileName(source));tmp=null;copied++;
            } catch(IOException){failed++;} catch(UnauthorizedAccessException){failed++;}
            finally {if(tmp!=null)try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        return new(copied,skip,failed);
    }
}