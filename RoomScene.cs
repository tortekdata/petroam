using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;

// Existing atlas rows 9/10 contain head turns; each cat owns a separate gaze clock.
class CatGaze {
 readonly Random random;public int Direction,Started,Until,Next,NextFocus;
 public CatGaze(int seed){random=new Random(seed);Next=random.Next(40,100);NextFocus=random.Next(10,60);}
 public static int Toward(float dx,float dy){if(Math.Abs(dx)>Math.Abs(dy)*0.8f)return dx<0?1:2;return dy<0?3:4;}
 void Turn(int clock,int direction){if(Direction!=direction){Direction=direction;Started=clock;}Until=clock+random.Next(35,90);Next=Until+random.Next(40,110);}
 public bool Pose(int clock,float dx,float dy,bool focus,int identity,out int row,out int frame){if(Direction!=0&&clock>=Until)Direction=0;if(focus&&clock>=NextFocus){Turn(clock,Toward(dx,dy));NextFocus=clock+random.Next(25,60);}else if(!focus&&clock>=Next)Turn(clock,random.Next(1,5));row=0;frame=0;if(Direction==0)return false;bool entering=clock-Started<10;if(Direction==1){row=10;frame=entering?2:4;}else if(Direction==2){row=9;frame=entering?2:identity==1?6:4;}else if(Direction==3){row=9;frame=entering?1:0;}else{row=10;frame=0;}return true;}
}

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
class RoomFly {
 public readonly Random Random;public bool Active;public int Identity=-1,NextVisit,Age,Duration,Side;public float X,Y;
 public RoomFly(int seed){Random=new Random(seed);NextVisit=Random.Next(4500,13500);}
 public void Start(int clock,int identity){Active=true;Identity=identity;Age=0;Duration=Random.Next(300,550);Side=Random.Next(2)==0?-1:1;X=Side<0?-0.03f:1.03f;Y=0.28f;}
 public void Step(int clock){if(!Active)return;Age++;if(Age>=Duration){Active=false;Identity=-1;NextVisit=clock+Random.Next(4500,13500);return;}float center=0.50f+0.27f*(float)Math.Sin(Age*0.043);Y=0.40f+0.16f*(float)Math.Sin(Age*0.09+0.6*Math.Sin(Age*0.03));float edge=Side<0?-0.03f:1.03f;X=Age<30?edge+(center-edge)*(Age/30f):Duration-Age<35?center+(edge-center)*(1-(Duration-Age)/35f):center;}
}
class RoomResident {
 public int Identity,Node,Goal,Row,Frame,Clock,Until,RestRow=11,Toy=-1,NextHit,Landings,PreviousRow,PreviousFrame,GaitClock,NextWalkPause,WalkPauseUntil,WalkPauses;
 public float X,Y,Width,Fade=1,JumpX,JumpY,JumpWidth,Hop;public int JumpTick;
 public string Phase="rest";public bool Jumping;public Random Random;public List<int> Route=new List<int>();public HashSet<string> Visited=new HashSet<string>();
 public readonly CatGaze Gaze;
 public RoomResident(int identity,RoomNode node,int seed){Identity=identity;Node=Goal=node.Id;X=node.X;Y=node.Y;Width=node.Width;Random=new Random(seed);Gaze=new CatGaze(seed^0x71abc);Until=Random.Next(30,120);NextWalkPause=Random.Next(180,500);Visited.Add(node.Kind);}
}
class RoomDrawItem {
 public string Kind;public RoomResident Cat;public RoomToy Toy;public int ToyIndex;public float Y;
}
class RoomScene {
 public RoomNode[] Nodes;public List<RoomResident> Cats=new List<RoomResident>();public RoomToy[] Toys={new RoomToy(0.36f,0.76f),new RoomToy(0.70f,0.74f)};public int Clock;
 public readonly RoomFly Fly;
 readonly Random socialRandom;public int GreetingUntil,NextGreeting,Greetings;bool wasNear;
 public RoomScene(string path,int[] identities,int seed){socialRandom=new Random(seed^0x3c123);Fly=new RoomFly(seed^0x45f19);Nodes=File.ReadAllLines(path).Where(line=>line.Length>0&&!line.StartsWith("#")).Select(line=>new RoomNode(line)).ToArray();for(int i=0;i<Nodes.Length;i++)if(Nodes[i].Id!=i||Nodes[i].Links.Any(n=>n<0||n>=Nodes.Length))throw new Exception("Invalid room landmarks");Random random=new Random(seed);for(int i=0;i<identities.Length;i++)Cats.Add(new RoomResident(identities[i],Nodes[i%2==0?0:2],random.Next()));}
 public List<RoomDrawItem> DepthOrder(){List<RoomDrawItem> items=new List<RoomDrawItem>();foreach(RoomResident cat in Cats)items.Add(new RoomDrawItem{Kind="cat",Cat=cat,Y=cat.Y});for(int i=0;i<Toys.Length;i++)items.Add(new RoomDrawItem{Kind="toy",Toy=Toys[i],ToyIndex=i,Y=Toys[i].Y});items.Sort(delegate(RoomDrawItem a,RoomDrawItem b){return a.Y.CompareTo(b.Y);});return items;}
 public List<int> Path(int start,int end){Queue<List<int>> queue=new Queue<List<int>>();queue.Enqueue(new List<int>{start});HashSet<int> seen=new HashSet<int>{start};while(queue.Count>0){List<int> route=queue.Dequeue();int node=route[route.Count-1];if(node==end){route.RemoveAt(0);return route;}foreach(int next in Nodes[node].Links)if(seen.Add(next)){List<int> extended=new List<int>(route);extended.Add(next);queue.Enqueue(extended);}}throw new Exception("Unreachable room landmark");}
 public void Plan(RoomResident cat,int goal,int toy){cat.Goal=goal;cat.Route=Path(cat.Node,goal);cat.Toy=toy;cat.Jumping=false;cat.Phase="travel";}
 public bool Available(RoomResident cat,RoomNode node){return !Cats.Any(other=>other!=cat&&(other.Goal==node.Id||(Math.Abs(node.X-other.X)<(node.Width+other.Width)*0.48f&&Math.Abs(node.Y-other.Y)<0.16f)));}
 void LookAround(RoomResident cat){if(cat.Row!=0||cat.Jumping||cat.RestRow==13&&cat.Phase=="rest")return;RoomToy toy=Toys.OrderBy(t=>(t.X-cat.X)*(t.X-cat.X)+(t.Y-cat.Y)*(t.Y-cat.Y)).First();RoomResident other=Cats.FirstOrDefault(c=>c!=cat);bool movingToy=Math.Abs(toy.Vx)+Math.Abs(toy.Vy)>0.0005;float dx=toy.X-cat.X,dy=(toy.Y-cat.Y)/(1672f/941)+cat.Width*0.65f;bool focus=movingToy;if(Clock<GreetingUntil&&other!=null){dx=other.X-cat.X;dy=(other.Y-cat.Y)/(1672f/941);focus=true;}else if(Fly.Active&&Fly.Identity==cat.Identity){dx=Fly.X-cat.X;dy=(Fly.Y-cat.Y)/(1672f/941)+cat.Width*0.65f;focus=true;}else if(!movingToy&&other!=null&&other.Phase!="rest"){dx=other.X-cat.X;dy=(other.Y-cat.Y)/(1672f/941);focus=true;}int row,frame;if(cat.Gaze.Pose(cat.Clock,dx,dy,focus,cat.Identity,out row,out frame)){cat.Row=row;cat.Frame=frame;}}
 void ReturnFromToy(RoomResident cat){RoomNode[] floor=Nodes.Where(n=>n.Kind=="floor").ToArray();cat.Node=floor.OrderBy(n=>(n.X-cat.X)*(n.X-cat.X)+(n.Y-cat.Y)*(n.Y-cat.Y)).First().Id;RoomNode[] free=floor.Where(n=>Available(cat,n)).ToArray();if(free.Length==0){cat.Until=cat.Clock+25;return;}int goal=free.OrderBy(n=>(n.X-cat.X)*(n.X-cat.X)+(n.Y-cat.Y)*(n.Y-cat.Y)).First().Id;Plan(cat,goal,-1);if(Math.Abs(cat.X-Nodes[cat.Node].X)+Math.Abs(cat.Y-Nodes[cat.Node].Y)>0.005f)cat.Route.Insert(0,cat.Node);}
 void Choose(RoomResident cat){int[] choices=Nodes.Where(n=>Available(cat,n)).Select(n=>n.Id).ToArray();if(cat.Random.NextDouble()<0.38){int[] toys=Enumerable.Range(0,Toys.Length).Where(i=>!Cats.Any(other=>other!=cat&&other.Toy==i)).ToArray();if(toys.Length>0){int toy=toys[cat.Random.Next(toys.Length)];Plan(cat,Toys[toy].X<0.6?1:2,toy);return;}}if(choices.Length>0)Plan(cat,choices[cat.Random.Next(choices.Length)],-1);else cat.Until=cat.Clock+25;}
 void UpdateFly(bool allowFly){Fly.Step(Clock);if(Fly.Active||Clock<Fly.NextVisit)return;RoomResident[] awake=Cats.Where(c=>c.Phase=="rest"&&c.RestRow!=13).ToArray();if(!allowFly||awake.Length==0){Fly.NextVisit=Clock+Fly.Random.Next(1500,4500);return;}RoomResident cat=awake[Fly.Random.Next(awake.Length)];RoomNode[] floor=Nodes.Where(n=>n.Kind=="floor"&&Available(cat,n)).ToArray();if(floor.Length==0){Fly.NextVisit=Clock+1500;return;}RoomNode goal=floor.OrderBy(n=>(n.X-cat.X)*(n.X-cat.X)+(n.Y-cat.Y)*(n.Y-cat.Y)).First();Fly.Start(Clock,cat.Identity);Plan(cat,goal.Id,-1);}
 void UpdateGreeting(){if(Fly.Active)GreetingUntil=Clock;bool near=Cats.Count==2&&!Fly.Active&&Cats.All(c=>!(c.Phase=="rest"&&c.RestRow==13)&&!c.Jumping&&Nodes[c.Node].Kind=="floor");if(near)near=Math.Abs(Cats[0].X-Cats[1].X)<(Cats[0].Width+Cats[1].Width)*0.60f&&Math.Abs(Cats[0].Y-Cats[1].Y)<0.065f;if(near&&!wasNear&&Clock>=NextGreeting){NextGreeting=Clock+socialRandom.Next(400,1000);if(socialRandom.NextDouble()<0.40){GreetingUntil=Clock+socialRandom.Next(25,65);Greetings++;foreach(RoomResident cat in Cats)cat.Gaze.NextFocus=0;}}wasNear=near;}
 void ChaseFly(RoomResident cat){if(!Fly.Active||Fly.Identity!=cat.Identity){ReturnFromToy(cat);return;}float x=Math.Max(0.14f,Math.Min(0.91f,Fly.X)),y=0.83f+0.04f*(float)Math.Sin(cat.Clock*0.025);foreach(RoomResident other in Cats){if(other==cat||Math.Abs(cat.Y-other.Y)>=0.16f)continue;float gap=(cat.Width+other.Width)*0.52f+0.015f;x=cat.X<=other.X?Math.Min(x,other.X-gap):Math.Max(x,other.X+gap);}x=Math.Max(0.14f,Math.Min(0.91f,x));cat.Width+=(0.15f-cat.Width)*0.08f;if(Math.Sqrt((x-cat.X)*(x-cat.X)+(y-cat.Y)*(y-cat.Y))>0.045)Move(cat,x,y,0.0055f);else{cat.Row=0;cat.Frame=0;}int hopAge=Fly.Age%70;if(Math.Abs(Fly.X-cat.X)<0.09f&&hopAge<16){cat.Hop=0.035f*(float)Math.Sin(Math.PI*hopAge/16);cat.Row=4;cat.Frame=(cat.Clock/4)%5;}}
 static bool Move(RoomResident cat,float x,float y,float speed){if(cat.Clock>=cat.NextWalkPause){cat.WalkPauseUntil=cat.Clock+cat.Random.Next(8,22);cat.NextWalkPause=cat.Clock+cat.Random.Next(180,500);}if(cat.Clock<cat.WalkPauseUntil){cat.Row=0;cat.Frame=0;cat.WalkPauses++;return false;}float dx=x-cat.X,dy=y-cat.Y;double distance=Math.Sqrt(dx*dx+dy*dy);if(distance<=speed){cat.X=x;cat.Y=y;return true;}cat.GaitClock++;float gait=0.90f+0.12f*(float)Math.Sin(cat.GaitClock*0.31);cat.X+=(float)(dx/distance*speed*gait);cat.Y+=(float)(dy/distance*speed*gait);cat.Row=dx>=0?1:2;cat.Frame=(cat.GaitClock/3)%8;return false;}
 public void Step(bool allowFly=true){Clock++;UpdateFly(allowFly);UpdateGreeting();foreach(RoomToy toy in Toys)toy.Step();foreach(RoomResident cat in Cats){int oldRow=cat.Row,oldFrame=cat.Frame;cat.Clock++;cat.Hop=0;
  if(Clock<GreetingUntil){cat.Row=0;cat.Frame=0;cat.Until++;}else if(cat.Phase=="rest"){cat.Row=cat.RestRow;cat.Frame=cat.RestRow==0?0:(cat.Clock/12)%4;if(cat.Clock>=cat.Until)Choose(cat);}
  else if(cat.Phase=="travel"){
   if(cat.Route.Count==0){if(cat.Toy<0&&!Available(cat,Nodes[cat.Node])){Choose(cat);continue;}cat.Phase=Fly.Active&&Fly.Identity==cat.Identity?"fly":cat.Toy>=0?"toy":"rest";cat.RestRow=Nodes[cat.Node].Kind=="tree"?new[]{11,12,13}[cat.Random.Next(3)]:new[]{0,0,11,12,13}[cat.Random.Next(5)];cat.Until=cat.Clock+(cat.Toy>=0?cat.Random.Next(220,650):cat.Random.Next(350,1400));cat.Visited.Add(Nodes[cat.Node].Kind);}
   else{RoomNode target=Nodes[cat.Route[0]],source=Nodes[cat.Node];bool reached;
    if((source.Kind!="floor"||target.Kind!="floor")&&Math.Abs(source.Y-target.Y)>0.04){if(!cat.Jumping){cat.Jumping=true;cat.JumpTick=0;cat.JumpX=cat.X;cat.JumpY=cat.Y;cat.JumpWidth=cat.Width;}cat.JumpTick++;float u=Math.Min(1,cat.JumpTick/24f),smooth=u*u*(3-2*u);cat.X=cat.JumpX+(target.X-cat.JumpX)*smooth;cat.Y=cat.JumpY+(target.Y-cat.JumpY)*smooth-0.09f*(float)Math.Sin(Math.PI*u);cat.Width=cat.JumpWidth+(target.Width-cat.JumpWidth)*smooth;cat.Row=target.X>=cat.JumpX?1:2;cat.Frame=(cat.Clock/3)%8;reached=cat.JumpTick>=24;}
    else{reached=Move(cat,target.X,target.Y,0.0032f+cat.Identity*0.0003f);cat.Width+=(target.Width-cat.Width)*0.07f;}
    if(reached){cat.Node=cat.Route[0];cat.Route.RemoveAt(0);cat.X=target.X;cat.Y=target.Y;cat.Width=target.Width;cat.Jumping=false;cat.Landings++;cat.Visited.Add(target.Kind);}
   }
  }else if(cat.Phase=="fly"){ChaseFly(cat);}else if(cat.Phase=="toy"){
   RoomToy toy=Toys[cat.Toy];cat.Width+=(0.145f+(toy.Y-0.66f)*0.07f-cat.Width)*0.08f;double distance=Math.Sqrt((toy.X-cat.X)*(toy.X-cat.X)+(toy.Y-cat.Y)*(toy.Y-cat.Y));
   if(distance>0.065)Move(cat,toy.X,toy.Y,0.0048f);else{cat.Row=4;cat.Frame=(cat.Clock/4)%5;if(cat.Clock>=cat.NextHit){double angle=cat.Random.NextDouble()*Math.PI*2-Math.PI;toy.Vx=(float)Math.Cos(angle)*0.012f;toy.Vy=(float)Math.Sin(angle)*0.005f;toy.Hits++;cat.NextHit=cat.Clock+cat.Random.Next(25,60);}}
   if(cat.Clock>=cat.Until)ReturnFromToy(cat);
  }
  LookAround(cat);if(cat.Row!=oldRow){cat.PreviousRow=oldRow;cat.PreviousFrame=oldFrame;cat.Fade=0;}cat.Fade=Math.Min(1,cat.Fade+0.10f);
 }}
}
