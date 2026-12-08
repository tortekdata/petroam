"""Room-relative routing, jump arcs, independent activities and toy physics."""
import csv
import math
import random
from collections import deque


class CatGaze:
    """Choose, hold and ease into existing head-turn frames without moving the pet."""
    def __init__(self,seed=None):
        self.random=random.Random(seed);self.direction=0;self.started=self.until=0
        self.next=self.random.randrange(40,100);self.next_focus=self.random.randrange(10,60)

    @staticmethod
    def toward(dx,dy):
        if abs(dx)>abs(dy)*0.8:return 1 if dx<0 else 2
        return 3 if dy<0 else 4

    def turn(self,clock,direction):
        if self.direction!=direction:self.direction=direction;self.started=clock
        self.until=clock+self.random.randrange(35,90);self.next=self.until+self.random.randrange(40,110)

    def pose(self,clock,dx=0,dy=0,focus=False,identity=0):
        if self.direction and clock>=self.until:self.direction=0
        if focus and clock>=self.next_focus:
            self.turn(clock,self.toward(dx,dy));self.next_focus=clock+self.random.randrange(25,60)
        elif not focus and clock>=self.next:self.turn(clock,self.random.randrange(1,5))
        entering=clock-self.started<10
        if self.direction==1:return 10,2 if entering else 4
        if self.direction==2:return 9,2 if entering else (6 if identity==1 else 4)
        if self.direction==3:return 9,1 if entering else 0
        if self.direction==4:return 10,0
        return None


class Node:
    def __init__(self,row):
        self.id=int(row[0]);self.x=float(row[1]);self.y=float(row[2]);self.width=float(row[3])
        self.kind=row[4];self.links=[int(n) for n in row[5].split(';')]


class Toy:
    def __init__(self,x,y):self.x=x;self.y=y;self.vx=self.vy=self.angle=0.0;self.hits=0
    def step(self):
        self.x+=self.vx;self.y+=self.vy;self.angle+=self.vx*80
        self.vx*=0.972;self.vy*=0.972
        if self.x<0.14 or self.x>0.91:self.x=max(0.14,min(0.91,self.x));self.vx*=-0.7
        if self.y<0.66 or self.y>0.93:self.y=max(0.66,min(0.93,self.y));self.vy*=-0.7


class RoomFly:
    def __init__(self,random_source):
        self.random=random_source;self.active=False;self.identity=-1
        self.next_visit=self.random.randrange(4500,13500);self.age=self.duration=0;self.x=self.y=0;self.side=1

    def start(self,clock,identity):
        self.active=True;self.identity=identity;self.age=0;self.duration=self.random.randrange(300,550)
        self.side=self.random.choice((-1,1));self.x=-0.03 if self.side<0 else 1.03;self.y=0.28

    def step(self,clock):
        if not self.active:return
        self.age+=1
        if self.age>=self.duration:
            self.active=False;self.identity=-1;self.next_visit=clock+self.random.randrange(4500,13500);return
        center=0.50+0.27*math.sin(self.age*0.043)
        self.y=0.40+0.16*math.sin(self.age*0.09+0.6*math.sin(self.age*0.03))
        edge=-0.03 if self.side<0 else 1.03
        if self.age<30:self.x=edge+(center-edge)*(self.age/30)
        elif self.duration-self.age<35:self.x=center+(edge-center)*(1-(self.duration-self.age)/35)
        else:self.x=center


class Resident:
    def __init__(self,identity,node,seed):
        self.identity=identity;self.random=random.Random(seed);self.node=node.id;self.goal=node.id
        self.x=node.x;self.y=node.y;self.width=node.width
        self.row=self.frame=self.clock=0;self.route=[];self.phase='rest';self.until=self.random.randrange(30,120)
        self.rest_row=11;self.jump=None;self.toy=-1;self.visited={node.kind};self.landings=0
        self.next_hit=0;self.previous_row=0;self.previous_frame=0;self.fade=1.0
        self.gait_clock=0;self.next_walk_pause=self.random.randrange(180,500);self.walk_pause_until=0
        self.walk_pauses=0
        self.gaze=CatGaze(seed^0x71abc)
        self.hop=0


class RoomScene:
    def __init__(self,path,identities,seed=None):
        with open(path,encoding='utf-8') as stream:
            self.nodes=[Node(row) for row in csv.reader(line for line in stream if not line.startswith('#'))]
        assert all(n.id==i and all(0<=j<len(self.nodes) for j in n.links) for i,n in enumerate(self.nodes))
        self.random=random.Random(seed)
        self.cats=[Resident(identity,self.nodes[(0,2)[i%2]],self.random.randrange(1<<30)) for i,identity in enumerate(identities)]
        self.toys=[Toy(0.36,0.76),Toy(0.70,0.74)]
        self.clock=0
        self.fly=RoomFly(random.Random(None if seed is None else seed^0x45f19))
        self.social_random=random.Random(None if seed is None else seed^0x3c123)
        self.greeting_until=self.next_greeting=self.greetings=0;self.was_near=False

    def path(self,start,end):
        queue=deque([(start,[]) ]);seen={start}
        while queue:
            node,route=queue.popleft()
            if node==end:return route
            for nxt in self.nodes[node].links:
                if nxt not in seen:seen.add(nxt);queue.append((nxt,route+[nxt]))
        raise ValueError('Unreachable room landmark')

    def plan(self,cat,goal,toy=-1):
        cat.goal=goal;cat.route=self.path(cat.node,goal);cat.toy=toy;cat.jump=None;cat.phase='travel'

    def available(self,cat,node):
        # Also reserve occupied surfaces, including the return from toy play.
        for other in self.cats:
            if other is cat:continue
            if other.goal==node.id:return False
            if abs(node.x-other.x)<(node.width+other.width)*0.48 and abs(node.y-other.y)<0.16:return False
        return True

    def return_from_toy(self,cat):
        floor=[n for n in self.nodes if n.kind=='floor']
        cat.node=min(floor,key=lambda n:math.hypot(n.x-cat.x,n.y-cat.y)).id
        free=[n for n in floor if self.available(cat,n)]
        if not free:cat.until=cat.clock+25;return
        goal=min(free,key=lambda n:math.hypot(n.x-cat.x,n.y-cat.y)).id
        self.plan(cat,goal)
        if math.hypot(cat.x-self.nodes[cat.node].x,cat.y-self.nodes[cat.node].y)>0.005:cat.route.insert(0,cat.node)

    def choose(self,cat):
        # Each pet chooses independently; reserve furniture and toys for one pet.
        choices=[n.id for n in self.nodes if self.available(cat,n)]
        if cat.random.random()<0.38:
            available=[i for i in range(len(self.toys)) if not any(c is not cat and c.toy==i for c in self.cats)]
            if available:
                toy=cat.random.choice(available);self.plan(cat,1 if self.toys[toy].x<0.6 else 2,toy);return
        if choices:self.plan(cat,cat.random.choice(choices))
        else:cat.until=cat.clock+25

    def depth_order(self):
        items=[('cat',cat) for cat in self.cats]
        items.extend(('toy',toy) for toy in self.toys)
        return sorted(items,key=lambda item:item[1].y)

    def look_around(self,cat):
        if cat.row!=0 or cat.jump or (cat.phase=='rest' and cat.rest_row==13):return
        toy=min(self.toys,key=lambda t:(t.x-cat.x)**2+(t.y-cat.y)**2)
        other=next((c for c in self.cats if c is not cat),None)
        focus=abs(toy.vx)+abs(toy.vy)>0.0005
        dx=toy.x-cat.x;dy=(toy.y-cat.y)/(1672/941)+cat.width*0.65
        if self.clock<self.greeting_until and other is not None:
            dx=other.x-cat.x;dy=(other.y-cat.y)/(1672/941);focus=True
        elif self.fly.active and self.fly.identity==cat.identity:
            dx=self.fly.x-cat.x;dy=(self.fly.y-cat.y)/(1672/941)+cat.width*0.65;focus=True
        elif not focus and other is not None and other.phase!='rest':dx=other.x-cat.x;dy=(other.y-cat.y)/(1672/941);focus=True
        pose=cat.gaze.pose(cat.clock,dx,dy,focus,cat.identity)
        if pose is not None:cat.row,cat.frame=pose

    @staticmethod
    def move(cat,x,y,speed):
        if cat.clock>=cat.next_walk_pause:
            cat.walk_pause_until=cat.clock+cat.random.randrange(8,22)
            cat.next_walk_pause=cat.clock+cat.random.randrange(180,500)
        if cat.clock<cat.walk_pause_until:
            cat.row=0;cat.frame=0;cat.walk_pauses+=1
            return False
        dx=x-cat.x;dy=y-cat.y;distance=math.hypot(dx,dy)
        if distance<=speed:cat.x=x;cat.y=y;return True
        cat.gait_clock+=1
        gait=0.90+0.12*math.sin(cat.gait_clock*0.31)
        cat.x+=dx/distance*speed*gait;cat.y+=dy/distance*speed*gait
        cat.row=1 if dx>=0 else 2;cat.frame=(cat.gait_clock//3)%8
        return False

    def update_fly(self,allow_fly):
        self.fly.step(self.clock)
        if self.fly.active or self.clock<self.fly.next_visit:return
        awake=[cat for cat in self.cats if cat.phase=='rest' and cat.rest_row!=13]
        if not allow_fly or not awake:
            self.fly.next_visit=self.clock+self.fly.random.randrange(1500,4500);return
        cat=self.fly.random.choice(awake)
        free=[n for n in self.nodes if n.kind=='floor' and self.available(cat,n)]
        if not free:self.fly.next_visit=self.clock+1500;return
        goal=min(free,key=lambda n:(n.x-cat.x)**2+(n.y-cat.y)**2)
        self.fly.start(self.clock,cat.identity);self.plan(cat,goal.id)

    def update_greeting(self):
        if self.fly.active:self.greeting_until=self.clock
        awake=lambda c:not (c.phase=='rest' and c.rest_row==13) and not c.jump and self.nodes[c.node].kind=='floor'
        near=len(self.cats)==2 and not self.fly.active and all(awake(c) for c in self.cats)
        if near:
            a,b=self.cats
            near=abs(a.x-b.x)<(a.width+b.width)*0.60 and abs(a.y-b.y)<0.065
        if near and not self.was_near and self.clock>=self.next_greeting:
            self.next_greeting=self.clock+self.social_random.randrange(400,1000)
            if self.social_random.random()<0.40:
                self.greeting_until=self.clock+self.social_random.randrange(25,65);self.greetings+=1
                for cat in self.cats:cat.gaze.next_focus=0
        self.was_near=near

    def chase_fly(self,cat):
        if not self.fly.active or self.fly.identity!=cat.identity:self.return_from_toy(cat);return
        x=max(0.14,min(0.91,self.fly.x));y=0.83+0.04*math.sin(cat.clock*0.025)
        for other in self.cats:
            if other is cat or abs(cat.y-other.y)>=0.16:continue
            gap=(cat.width+other.width)*0.52+0.015
            x=min(x,other.x-gap) if cat.x<=other.x else max(x,other.x+gap)
        x=max(0.14,min(0.91,x))
        cat.width+=(0.15-cat.width)*0.08
        if math.hypot(x-cat.x,y-cat.y)>0.045:self.move(cat,x,y,0.0055)
        else:cat.row=cat.frame=0
        hop_age=self.fly.age%70
        if abs(self.fly.x-cat.x)<0.09 and hop_age<16:
            cat.hop=0.035*math.sin(math.pi*hop_age/16);cat.row=4;cat.frame=(cat.clock//4)%5

    def step(self,allow_fly=True):
        self.clock+=1
        self.update_fly(allow_fly)
        self.update_greeting()
        for toy in self.toys:toy.step()
        for cat in self.cats:
            old_row,old_frame=cat.row,cat.frame;cat.clock+=1;cat.hop=0
            if self.clock<self.greeting_until:
                cat.row=cat.frame=0;cat.until+=1
            elif cat.phase=='rest':
                cat.row=cat.rest_row;cat.frame=0 if cat.rest_row==0 else (cat.clock//12)%4
                if cat.clock>=cat.until:self.choose(cat)
            elif cat.phase=='travel':
                if not cat.route:
                    if cat.toy<0 and not self.available(cat,self.nodes[cat.node]):
                        self.choose(cat);continue
                    cat.phase='fly' if self.fly.active and self.fly.identity==cat.identity else ('toy' if cat.toy>=0 else 'rest');cat.rest_row=cat.random.choice((11,12,13) if self.nodes[cat.node].kind=='tree' else (0,0,11,12,13))
                    cat.until=cat.clock+cat.random.randrange(220,650) if cat.toy>=0 else cat.clock+cat.random.randrange(350,1400)
                    cat.visited.add(self.nodes[cat.node].kind)
                else:
                    target=self.nodes[cat.route[0]];source=self.nodes[cat.node]
                    elevated=source.kind!='floor' or target.kind!='floor'
                    if elevated and abs(source.y-target.y)>0.04:
                        if cat.jump is None:cat.jump=(cat.x,cat.y,cat.width,0)
                        x,y,width,t=cat.jump;t+=1;cat.jump=(x,y,width,t);u=min(1,t/24);smooth=u*u*(3-2*u)
                        cat.x=x+(target.x-x)*smooth;cat.y=y+(target.y-y)*smooth-0.09*math.sin(math.pi*u)
                        cat.width=width+(target.width-width)*smooth;cat.row=1 if target.x>=x else 2;cat.frame=(cat.clock//3)%8
                        reached=t>=24
                    else:
                        reached=self.move(cat,target.x,target.y,0.0032+cat.identity*0.0003)
                        cat.width+=(target.width-cat.width)*0.07
                    if reached:
                        cat.node=cat.route.pop(0);cat.x=target.x;cat.y=target.y;cat.width=target.width;cat.jump=None
                        cat.landings+=1;cat.visited.add(target.kind)
            elif cat.phase=='fly':self.chase_fly(cat)
            elif cat.phase=='toy':
                toy=self.toys[cat.toy];cat.width+=(0.145+(toy.y-0.66)*0.07-cat.width)*0.08
                # Approach to paw reach; do not roll the toy without contact.
                dx=toy.x-cat.x;dy=toy.y-cat.y;distance=math.hypot(dx,dy)
                if distance>0.065:self.move(cat,toy.x,toy.y,0.0048)
                else:
                    cat.row=4;cat.frame=(cat.clock//4)%5
                    if cat.clock>=cat.next_hit:
                        angle=cat.random.uniform(-math.pi,math.pi)
                        toy.vx=math.cos(angle)*0.012;toy.vy=math.sin(angle)*0.005;toy.hits+=1
                        cat.next_hit=cat.clock+cat.random.randrange(25,60)
                if cat.clock>=cat.until:
                    # Return through a floor landmark before using furniture routes.
                    self.return_from_toy(cat)
            self.look_around(cat)
            if cat.row!=old_row:
                cat.previous_row=old_row;cat.previous_frame=old_frame;cat.fade=0
            cat.fade=min(1,cat.fade+0.10)
