$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
public static class UIAssetRepair {
  static PointF[] Octagon(float l,float t,float r,float b,float c){return new PointF[]{new PointF(l+c,t),new PointF(r-c,t),new PointF(r,t+c),new PointF(r,b-c),new PointF(r-c,b),new PointF(l+c,b),new PointF(l,b-c),new PointF(l,t+c)};}
  static void Fill(Graphics g,PointF[] p,Color top,Color bottom){
    float t=float.MaxValue,b=float.MinValue;foreach(var q in p){t=Math.Min(t,q.Y);b=Math.Max(b,q.Y);}
    using(var brush=new LinearGradientBrush(new RectangleF(0,t,5000,Math.Max(1,b-t)),top,bottom,90f))g.FillPolygon(brush,p);
  }
  static void Bevel(Graphics g,PointF[] outer,PointF[] inner,Color top,Color right,Color bottom,Color left){
    Color[] colors={top,Mix(top,right,.5),right,Mix(right,bottom,.5),bottom,Mix(bottom,left,.5),left,Mix(left,top,.5)};
    for(int k=0;k<8;k++){int n=(k+1)%8;using(var brush=new SolidBrush(colors[k]))g.FillPolygon(brush,new PointF[]{outer[k],outer[n],inner[n],inner[k]});}
  }
  static void RebuildSurface(Bitmap b,Bitmap original,string name,int l,int t,int r,int bottom){
    float height=bottom-t,width=r-l;
    bool menu=name=="Common_MenuTile",start=name=="Title_StartButton";
    float depth=height*(menu?.055f:start?.065f:.035f),frontBottom=bottom-depth;
    float chamfer=Math.Min(height*.115f,width*.055f),inset=height*(menu?.042f:start?.075f:.065f);
    var outer=Octagon(l,t,r,frontBottom,chamfer);
    using(var g=Graphics.FromImage(b)){
      g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
      var back=Octagon(l,t+depth,r,bottom,chamfer);
      Fill(g,back,menu?Color.FromArgb(105,66,46):start?Color.FromArgb(76,65,23):Color.FromArgb(92,119,12),menu?Color.FromArgb(73,44,30):start?Color.FromArgb(64,40,24):Color.FromArgb(62,88,7));
      if(menu){
        Fill(g,outer,Color.FromArgb(132,89,65),Color.FromArgb(91,54,37));
        var trim=Octagon(l+inset,t+inset,r-inset,frontBottom-inset,Math.Max(6,chamfer-inset*.6f));
        Bevel(g,outer,trim,Color.FromArgb(132,89,65),Color.FromArgb(101,62,43),Color.FromArgb(91,54,37),Color.FromArgb(118,76,52));
        Fill(g,trim,Color.FromArgb(255,247,225),Color.FromArgb(230,195,151));
        float bevel=height*.032f;
        var face=Octagon(l+inset+bevel,t+inset+bevel,r-inset-bevel,frontBottom-inset-bevel,Math.Max(4,chamfer-inset*.6f-bevel*.6f));
        Bevel(g,trim,face,Color.FromArgb(255,247,225),Color.FromArgb(244,216,179),Color.FromArgb(230,195,151),Color.FromArgb(252,231,199));
        Fill(g,face,Color.FromArgb(255,239,212),Color.FromArgb(245,218,181));
      } else {
        Fill(g,outer,start?Color.FromArgb(125,153,30):Color.FromArgb(172,210,53),start?Color.FromArgb(91,119,13):Color.FromArgb(133,172,27));
        var face=Octagon(l+inset,t+inset,r-inset,frontBottom-inset,Math.Max(3,chamfer-inset*.8f));
        Bevel(g,outer,face,start?Color.FromArgb(195,222,105):Color.FromArgb(206,235,117),start?Color.FromArgb(94,124,16):Color.FromArgb(116,151,17),start?Color.FromArgb(71,96,9):Color.FromArgb(80,113,8),start?Color.FromArgb(126,159,33):Color.FromArgb(152,188,37));
        Fill(g,face,start?Color.FromArgb(125,153,30):Color.FromArgb(172,210,53),start?Color.FromArgb(91,119,13):Color.FromArgb(133,172,27));
      }
    }
    if(start){
      int w=original.Width,h=original.Height;var glyphs=new List<Point>();
      for(int y=(int)(h*.23);y<h*.75;y++)for(int x=(int)(w*.25);x<w*.8;x++){var c=original.GetPixel(x,y);if(c.A>=245&&c.R>190&&c.G>175&&c.B>150)glyphs.Add(new Point(x,y));}
      int offset=Math.Max(2,(int)(h*.033));
      foreach(var p in glyphs)if(p.Y+offset<b.Height)b.SetPixel(p.X,p.Y+offset,Color.FromArgb(255,55,72,5));
      foreach(var p in glyphs){var c=original.GetPixel(p.X,p.Y);b.SetPixel(p.X,p.Y,Color.FromArgb(255,c.R,c.G,c.B));}
    }
  }
  static bool[] Interior(Bitmap b) {
    int w=b.Width,h=b.Height; var outside=new bool[w*h]; var q=new Queue<int>();
    Action<int,int> push=(x,y)=>{int k=y*w+x;if(!outside[k] && b.GetPixel(x,y).A<220){outside[k]=true;q.Enqueue(k);}};
    for(int x=0;x<w;x++){push(x,0);push(x,h-1);} for(int y=0;y<h;y++){push(0,y);push(w-1,y);}
    while(q.Count>0){int k=q.Dequeue(),x=k%w,y=k/w;if(x>0)push(x-1,y);if(x<w-1)push(x+1,y);if(y>0)push(x,y-1);if(y<h-1)push(x,y+1);}
    for(int k=0;k<outside.Length;k++)outside[k]=!outside[k];return outside;
  }
  static Color Mix(Color a,Color b,double t){return Color.FromArgb(255,(int)(a.R*(1-t)+b.R*t),(int)(a.G*(1-t)+b.G*t),(int)(a.B*(1-t)+b.B*t));}
  public static void Process(string src,string dst,string name) {
    using(var original=new Bitmap(src)) using(var b=new Bitmap(original.Width,original.Height,PixelFormat.Format32bppArgb)) {
      int w=b.Width,h=b.Height;using(var g=Graphics.FromImage(b)){g.DrawImageUnscaled(original,0,0);}
      bool panel=!(name=="Title_Logo" || name.StartsWith("Icon_") || name=="InGame_ControlHint");
      if(panel){var mask=Interior(original);for(int y=0;y<h;y++)for(int x=0;x<w;x++){if(mask[y*w+x]){var c=b.GetPixel(x,y);b.SetPixel(x,y,Color.FromArgb(255,c.R,c.G,c.B));}}}
      // Remove isolated extraction noise while retaining true icon apertures.
      var seen=new bool[w*h];var q=new Queue<int>();var group=new List<int>();
      for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        int s=y*w+x;if(seen[s]||b.GetPixel(x,y).A<10)continue;seen[s]=true;q.Enqueue(s);group.Clear();
        while(q.Count>0){int k=q.Dequeue();group.Add(k);int xx=k%w,yy=k/w;int[] ns={xx>0?k-1:-1,xx<w-1?k+1:-1,yy>0?k-w:-1,yy<h-1?k+w:-1};foreach(int n in ns)if(n>=0&&!seen[n]&&b.GetPixel(n%w,n/w).A>=10){seen[n]=true;q.Enqueue(n);}}
        if(group.Count<Math.Max(30,w*h/20000))foreach(int k in group)b.SetPixel(k%w,k/w,Color.Transparent);
      }
      // Tight crop with consistent transparent padding.
      int l=w,t=h,r=0,bt=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(b.GetPixel(x,y).A>=10){l=Math.Min(l,x);t=Math.Min(t,y);r=Math.Max(r,x);bt=Math.Max(bt,y);}
      if(name=="Title_StartButton" || name=="Common_MenuTile" || name=="InGame_FuelSegment")RebuildSurface(b,original,name,l,t,r,bt);
      int pad=12;using(var final=new Bitmap(r-l+1+2*pad,bt-t+1+2*pad,PixelFormat.Format32bppArgb)){
        using(var g=Graphics.FromImage(final)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImage(b,new Rectangle(pad,pad,r-l+1,bt-t+1),new Rectangle(l,t,r-l+1,bt-t+1),GraphicsUnit.Pixel);}
        final.Save(dst,ImageFormat.Png);
      }
    }
  }
}
'@
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$destination = Join-Path $projectRoot 'Assets/_Project/_Graphics/UI'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$manifest = Get-Content (Join-Path $PSScriptRoot 'asset-generation-manifest.json') -Raw | ConvertFrom-Json
foreach ($asset in $manifest.assets) {
    if ($args.Count -gt 0 -and $asset.name -notin $args) { continue }
    $target = Join-Path $destination ($asset.name + '.png')
    $source = Join-Path $projectRoot $asset.path
    [UIAssetRepair]::Process($source, $target, $asset.name)
    Write-Output $asset.name
}

