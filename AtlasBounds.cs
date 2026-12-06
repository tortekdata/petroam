using System;
using System.Drawing;
using System.Collections.Generic;
public static class AtlasBounds {
 public static Rectangle MeasureRow(Bitmap b,int row,int count) {
  int minX=192,maxX=-1,minY=208,maxY=-1;
  for(int frame=0;frame<count;frame++)for(int y=0;y<208;y++)for(int x=0;x<192;x++)if(b.GetPixel(frame*192+x,row*208+y).A>=100){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
  if(maxX<0)throw new Exception("Empty animation row");return Rectangle.FromLTRB(minX,minY,maxX+1,maxY+1);
 }
 public static Rectangle[] Find(Bitmap b) {
  int w=b.Width,h=b.Height;bool[] seen=new bool[w*h];int[] queue=new int[w*h];List<Rectangle> result=new List<Rectangle>();
  for(int y=0;y<h;y++)for(int x=0;x<w;x++) {
   int index=y*w+x;if(seen[index])continue;seen[index]=true;if(b.GetPixel(x,y).A<100)continue;
   int start=0,end=1,minX=x,maxX=x,minY=y,maxY=y;queue[0]=index;
   while(start<end) {int p=queue[start++],px=p%w,py=p/w;minX=Math.Min(minX,px);maxX=Math.Max(maxX,px);minY=Math.Min(minY,py);maxY=Math.Max(maxY,py);
    for(int d=0;d<4;d++){int nx=px+(d==0?-1:d==1?1:0),ny=py+(d==2?-1:d==3?1:0);if(nx<0||ny<0||nx>=w||ny>=h)continue;int n=ny*w+nx;if(seen[n])continue;seen[n]=true;if(b.GetPixel(nx,ny).A>=100)queue[end++]=n;}
   }
   if(end>1000) result.Add(Rectangle.FromLTRB(Math.Max(0,minX-4),Math.Max(0,minY-4),Math.Min(w,maxX+5),Math.Min(h,maxY+5)));
  }
  return result.ToArray();
 }
}
