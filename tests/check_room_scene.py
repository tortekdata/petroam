"""Exercise actual room activities, landings, independent schedules and toy hits."""
from pathlib import Path
import math
import sys
import csv
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'linux'))
from room_scene import RoomScene

root=Path(__file__).resolve().parent.parent
scene=RoomScene(root/'assets/room-scene.csv',[0,1],42)
metrics=[list(map(int,row)) for row in csv.reader((root/'assets/size.csv').read_text().splitlines())]

def body_box(cat):
    row=metrics[cat.row];start=1+cat.identity*4
    width=row[start+2]*row[9]/row[start+3]/192*cat.width
    height=row[9]/192*cat.width*1672/941
    return cat.x-width/2,cat.y-height,cat.x+width/2,cat.y

def check_rest_space(scene):
    a,b=scene.cats
    if a.phase==b.phase=='rest':
        u,v=body_box(a),body_box(b)
        assert not (min(u[2],v[2])>max(u[0],v[0]) and min(u[3],v[3])>max(u[1],v[1])),('overlapping resting cats',a.node,b.node)
for start in range(len(scene.nodes)):
    for end in range(len(scene.nodes)):
        route=scene.path(start,end);previous=start
        for step in route:
            assert step in scene.nodes[previous].links
            previous=step
        assert previous==end
different=0;jumps=0
for _ in range(50000):
    scene.step()
    check_rest_space(scene)
    left,right=scene.cats
    different+=left.phase!=right.phase or left.goal!=right.goal
    for cat in scene.cats:
        assert math.isfinite(cat.x+cat.y+cat.width)
        assert 0.08<cat.x<0.96 and 0.10<cat.y<0.96,(cat.phase,cat.x,cat.y)
        assert 0.08<=cat.width<=0.17,('unscaled or oversized cat',cat.width)
        if cat.jump:jumps+=1
        if cat.phase=='rest':
            node=scene.nodes[cat.node]
            assert abs(cat.x-node.x)<0.001 and abs(cat.y-node.y)<0.001,'cat floating above its landing'
    for toy in scene.toys:
        assert 0.14<=toy.x<=0.91 and 0.66<=toy.y<=0.93
assert different>30000 and jumps>100
assert all({'floor','sofa','tree'}<=cat.visited for cat in scene.cats)
assert all(cat.landings>20 for cat in scene.cats)
assert all(cat.walk_pauses>20 for cat in scene.cats),'feline walking lacked natural pauses'
assert all(toy.hits>2 for toy in scene.toys),'toys never received paw contact'
for seed in (2,19,101):
    regression=RoomScene(root/'assets/room-scene.csv',[0,1],seed)
    for _ in range(30000):regression.step();check_rest_space(regression)
assert 0.398<=scene.nodes[4].y<=0.410 and scene.nodes[4].y==scene.nodes[5].y,'sofa anchor is on its front panel, not the cushion top'
assert 0.415<=scene.nodes[7].y<=0.424 and 0.202<=scene.nodes[8].y<=0.212,'tree feet do not meet the platform tops'
# A tap really starts motion; free motion decays instead of drifting forever.
toy=scene.toys[0];toy.x=0.5;toy.y=0.8;toy.vx=0.01;toy.vy=0
for _ in range(200):toy.step()
assert toy.x!=0.5 and abs(toy.vx)<0.0001
# The floor toy is behind a cat with a larger Y, and ahead of a cat with a smaller Y.
front_cat=scene.cats[0];floor_toy=scene.toys[0]
floor_toy.y=0.80;front_cat.y=0.86
order=scene.depth_order()
assert order.index(('toy',floor_toy))<order.index(('cat',front_cat))
back_cat=scene.cats[1];back_cat.y=0.74
order=scene.depth_order()
assert order.index(('cat',back_cat))<order.index(('toy',floor_toy))
print('PASS: room scale, furniture routes, jump landings, independent schedules and rolling toys')
