using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

class RoomNode {
 public int Id;public float X,Y,Width;public string Kind;public int[] Links;
 public RoomNode(string line){string[] p=line.Split(',');Id=int.Parse(p[0]);X=Parse(p[1]);Y=Parse(p[2]);Width=Parse(p[3]);Kind=p[4];Links=p[5].Split(';').Select(int.Parse).ToArray();}
 static float Parse(string value){return float.Parse(value,CultureInfo.InvariantCulture);}
}
class RoomToy {
 public float X,Y,Vx,Vy,Angle;public int Hits;
 public RoomToy(float x,float y){X=x;Y=y;}
 public void Step(){X+=Vx;Y+=Vy;Angle+=Vx*80;Vx*=0.972f;Vy*=0.972f;if(X<0.14f||X>0.91f){X=Math.Max(0.14f,Math.Min(0.91f,X));Vx*=-0.7f;}if(Y<0.66f||Y>0.93f){Y=Math.Max(0.66f,Math.Min(0.93f,Y));Vy*=-0.7f;}}
}
class RoomResident {
 public int Identity,Node,Goal,Row,Frame,Clock,Until,RestRow=11,Toy=-1,NextHit,Landings,PreviousRow,PreviousFrame,GaitClock,NextWalkPause,WalkPauseUntil,WalkPauses;
 public float X,Y,Width,Fade=1,JumpX,JumpY,JumpWidth;public int JumpTick;
 public string Phase="rest";public bool Jumping;public Random Random;public List<int> Route=new List<int>();public HashSet<string> Visited=new HashSet<string>();
 public RoomResident(int identity,RoomNode node,int seed){Identity=identity;Node=Goal=node.Id;X=node.X;Y=node.Y;Width=node.Width;Random=new Random(seed);Until=Random.Next(30,120);NextWalkPause=Random.Next(180,500);Visited.Add(node.Kind);}
}
class RoomDrawItem {
 public string Kind;public RoomResident Cat;public RoomToy Toy;public int ToyIndex;public float Y;
}
class RoomScene {
 public RoomNode[] Nodes;public List<RoomResident> Cats=new List<RoomResident>();public RoomToy[] Toys={new RoomToy(0.36f,0.76f),new RoomToy(0.70f,0.74f)};public int Clock;
 public RoomScene(string path,int[] identities,int seed){Nodes=File.ReadAllLines(path).Where(line=>line.Length>0&&!line.StartsWith("#")).Select(line=>new RoomNode(line)).ToArray();for(int i=0;i<Nodes.Length;i++)if(Nodes[i].Id!=i||Nodes[i].Links.Any(n=>n<0||n>=Nodes.Length))throw new Exception("Invalid room landmarks");Random random=new Random(seed);for(int i=0;i<identities.Length;i++)Cats.Add(new RoomResident(identities[i],Nodes[i%2==0?0:2],random.Next()));}
 public List<RoomDrawItem> DepthOrder(){List<RoomDrawItem> items=new List<RoomDrawItem>();foreach(RoomResident cat in Cats)items.Add(new RoomDrawItem{Kind="cat",Cat=cat,Y=cat.Y});for(int i=0;i<Toys.Length;i++)items.Add(new RoomDrawItem{Kind="toy",Toy=Toys[i],ToyIndex=i,Y=Toys[i].Y});items.Sort(delegate(RoomDrawItem a,RoomDrawItem b){return a.Y.CompareTo(b.Y);});return items;}
 public List<int> Path(int start,int end){Queue<List<int>> queue=new Queue<List<int>>();queue.Enqueue(new List<int>{start});HashSet<int> seen=new HashSet<int>{start};while(queue.Count>0){List<int> route=queue.Dequeue();int node=route[route.Count-1];if(node==end){route.RemoveAt(0);return route;}foreach(int next in Nodes[node].Links)if(seen.Add(next)){List<int> extended=new List<int>(route);extended.Add(next);queue.Enqueue(extended);}}throw new Exception("Unreachable room landmark");}
 public void Plan(RoomResident cat,int goal,int toy){cat.Goal=goal;cat.Route=Path(cat.Node,goal);cat.Toy=toy;cat.Jumping=false;cat.Phase="travel";}
 public bool Available(RoomResident cat,RoomNode node){return !Cats.Any(other=>other!=cat&&(other.Goal==node.Id||(Math.Abs(node.X-other.X)<(node.Width+other.Width)*0.48f&&Math.Abs(node.Y-other.Y)<0.16f)));}
 void ReturnFromToy(RoomResident cat){RoomNode[] floor=Nodes.Where(n=>n.Kind=="floor").ToArray();cat.Node=floor.OrderBy(n=>(n.X-cat.X)*(n.X-cat.X)+(n.Y-cat.Y)*(n.Y-cat.Y)).First().Id;RoomNode[] free=floor.Where(n=>Available(cat,n)).ToArray();if(free.Length==0){cat.Until=cat.Clock+25;return;}int goal=free.OrderBy(n=>(n.X-cat.X)*(n.X-cat.X)+(n.Y-cat.Y)*(n.Y-cat.Y)).First().Id;Plan(cat,goal,-1);if(Math.Abs(cat.X-Nodes[cat.Node].X)+Math.Abs(cat.Y-Nodes[cat.Node].Y)>0.005f)cat.Route.Insert(0,cat.Node);}
 void Choose(RoomResident cat){int[] choices=Nodes.Where(n=>Available(cat,n)).Select(n=>n.Id).ToArray();if(cat.Random.NextDouble()<0.38){int[] toys=Enumerable.Range(0,Toys.Length).Where(i=>!Cats.Any(other=>other!=cat&&other.Toy==i)).ToArray();if(toys.Length>0){int toy=toys[cat.Random.Next(toys.Length)];Plan(cat,Toys[toy].X<0.6?1:2,toy);return;}}if(choices.Length>0)Plan(cat,choices[cat.Random.Next(choices.Length)],-1);else cat.Until=cat.Clock+25;}
 static bool Move(RoomResident cat,float x,float y,float speed){if(cat.Clock>=cat.NextWalkPause){cat.WalkPauseUntil=cat.Clock+cat.Random.Next(8,22);cat.NextWalkPause=cat.Clock+cat.Random.Next(180,500);}if(cat.Clock<cat.WalkPauseUntil){cat.Row=0;cat.Frame=0;cat.WalkPauses++;return false;}float dx=x-cat.X,dy=y-cat.Y;double distance=Math.Sqrt(dx*dx+dy*dy);if(distance<=speed){cat.X=x;cat.Y=y;return true;}cat.GaitClock++;float gait=0.90f+0.12f*(float)Math.Sin(cat.GaitClock*0.31);cat.X+=(float)(dx/distance*speed*gait);cat.Y+=(float)(dy/distance*speed*gait);cat.Row=dx>=0?1:2;cat.Frame=(cat.GaitClock/3)%8;return false;}
 public void Step(){Clock++;foreach(RoomToy toy in Toys)toy.Step();foreach(RoomResident cat in Cats){int oldRow=cat.Row,oldFrame=cat.Frame;cat.Clock++;
  if(cat.Phase=="rest"){cat.Row=cat.RestRow;cat.Frame=(cat.Clock/12)%4;if(cat.Clock>=cat.Until)Choose(cat);}
  else if(cat.Phase=="travel"){
   if(cat.Route.Count==0){if(cat.Toy<0&&!Available(cat,Nodes[cat.Node])){Choose(cat);continue;}cat.Phase=cat.Toy>=0?"toy":"rest";cat.RestRow=new[]{11,12,13}[cat.Random.Next(3)];cat.Until=cat.Clock+(cat.Toy>=0?cat.Random.Next(220,650):cat.Random.Next(350,1400));cat.Visited.Add(Nodes[cat.Node].Kind);}
   else{RoomNode target=Nodes[cat.Route[0]],source=Nodes[cat.Node];bool reached;
    if((source.Kind!="floor"||target.Kind!="floor")&&Math.Abs(source.Y-target.Y)>0.04){if(!cat.Jumping){cat.Jumping=true;cat.JumpTick=0;cat.JumpX=cat.X;cat.JumpY=cat.Y;cat.JumpWidth=cat.Width;}cat.JumpTick++;float u=Math.Min(1,cat.JumpTick/24f),smooth=u*u*(3-2*u);cat.X=cat.JumpX+(target.X-cat.JumpX)*smooth;cat.Y=cat.JumpY+(target.Y-cat.JumpY)*smooth-0.09f*(float)Math.Sin(Math.PI*u);cat.Width=cat.JumpWidth+(target.Width-cat.JumpWidth)*smooth;cat.Row=target.X>=cat.JumpX?1:2;cat.Frame=(cat.Clock/3)%8;reached=cat.JumpTick>=24;}
    else{reached=Move(cat,target.X,target.Y,0.0032f+cat.Identity*0.0003f);cat.Width+=(target.Width-cat.Width)*0.07f;}
    if(reached){cat.Node=cat.Route[0];cat.Route.RemoveAt(0);cat.X=target.X;cat.Y=target.Y;cat.Width=target.Width;cat.Jumping=false;cat.Landings++;cat.Visited.Add(target.Kind);}
   }
  }else if(cat.Phase=="toy"){
   RoomToy toy=Toys[cat.Toy];cat.Width+=(0.145f+(toy.Y-0.66f)*0.07f-cat.Width)*0.08f;double distance=Math.Sqrt((toy.X-cat.X)*(toy.X-cat.X)+(toy.Y-cat.Y)*(toy.Y-cat.Y));
   if(distance>0.065)Move(cat,toy.X,toy.Y,0.0048f);else{cat.Row=4;cat.Frame=(cat.Clock/4)%5;if(cat.Clock>=cat.NextHit){double angle=cat.Random.NextDouble()*Math.PI*2-Math.PI;toy.Vx=(float)Math.Cos(angle)*0.012f;toy.Vy=(float)Math.Sin(angle)*0.005f;toy.Hits++;cat.NextHit=cat.Clock+cat.Random.Next(25,60);}}
   if(cat.Clock>=cat.Until)ReturnFromToy(cat);
  }
  if(cat.Row!=oldRow){cat.PreviousRow=oldRow;cat.PreviousFrame=oldFrame;cat.Fade=0;}cat.Fade=Math.Min(1,cat.Fade+0.10f);
 }}
}
