"""Exercise actual room activities, landings, independent schedules and toy hits."""
from pathlib import Path
import math
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'linux'))
from room_scene import RoomScene

root=Path(__file__).resolve().parent.parent
scene=RoomScene(root/'assets/room-scene.csv',[0,1],42)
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
assert all(toy.hits>2 for toy in scene.toys),'toys never received paw contact'
# A tap really starts motion; free motion decays instead of drifting forever.
toy=scene.toys[0];toy.x=0.5;toy.y=0.8;toy.vx=0.01;toy.vy=0
for _ in range(200):toy.step()
assert toy.x!=0.5 and abs(toy.vx)<0.0001
print('PASS: room scale, furniture routes, jump landings, independent schedules and rolling toys')
