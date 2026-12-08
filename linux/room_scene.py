"""Room-relative routing, jump arcs, independent activities and toy physics."""
import csv
import math
import random
from collections import deque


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


class Resident:
    def __init__(self,identity,node,seed):
        self.identity=identity;self.random=random.Random(seed);self.node=node.id;self.goal=node.id
        self.x=node.x;self.y=node.y;self.width=node.width
        self.row=self.frame=self.clock=0;self.route=[];self.phase='rest';self.until=self.random.randrange(30,120)
        self.rest_row=11;self.jump=None;self.toy=-1;self.visited={node.kind};self.landings=0
        self.next_hit=0;self.previous_row=0;self.previous_frame=0;self.fade=1.0
        self.gait_clock=0;self.next_walk_pause=self.random.randrange(180,500);self.walk_pause_until=0
        self.walk_pauses=0


class RoomScene:
    def __init__(self,path,identities,seed=None):
        with open(path,encoding='utf-8') as stream:
            self.nodes=[Node(row) for row in csv.reader(line for line in stream if not line.startswith('#'))]
        assert all(n.id==i and all(0<=j<len(self.nodes) for j in n.links) for i,n in enumerate(self.nodes))
        self.random=random.Random(seed)
        self.cats=[Resident(identity,self.nodes[(0,2)[i%2]],self.random.randrange(1<<30)) for i,identity in enumerate(identities)]
        self.toys=[Toy(0.36,0.76),Toy(0.70,0.74)]
        self.clock=0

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

    def step(self):
        self.clock+=1
        for toy in self.toys:toy.step()
        for cat in self.cats:
            old_row,old_frame=cat.row,cat.frame;cat.clock+=1
            if cat.phase=='rest':
                cat.row=cat.rest_row;cat.frame=(cat.clock//12)%4
                if cat.clock>=cat.until:self.choose(cat)
            elif cat.phase=='travel':
                if not cat.route:
                    if cat.toy<0 and not self.available(cat,self.nodes[cat.node]):
                        self.choose(cat);continue
                    cat.phase='toy' if cat.toy>=0 else 'rest';cat.rest_row=cat.random.choice((11,12,13))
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
            if cat.row!=old_row:
                cat.previous_row=old_row;cat.previous_frame=old_frame;cat.fade=0
            cat.fade=min(1,cat.fade+0.10)
