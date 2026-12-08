"""Behavior regressions: independent rhythms and gradual rest/wake transitions."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent.parent/'linux'))
from petroam import CatBehavior
import runpy
runpy.run_path(str(Path(__file__).with_name('check_room_scene.py')))

first,second=CatBehavior(1301),CatBehavior(6793)
different=0
for _ in range(15000):
    first.advance();second.advance();first.activity();second.activity()
    different+=first.state!=second.state
assert different>4000,(different,'activities became synchronized')
assert abs(first.animation_clock-second.animation_clock)>100
assert first.walk_speed!=second.walk_speed

sleepy=CatBehavior(42);sleepy.state=3;sleepy.until=1200
for _ in range(1000):
    sleepy.advance();sleepy.activity()
    assert sleepy.state==3,'nap was interrupted early'

settling=CatBehavior(42)
for _ in range(20):
    settling.state=1;settling.until=0;settling.activity()
    if settling.state!=1:break
assert settling.state!=1 and settling.settle==18
assert settling.effective_state==1
for _ in range(8):settling.advance();settling.activity()
assert settling.effective_state==0,'missing seated transition'
for _ in range(10):settling.advance();settling.activity()
assert settling.effective_state==settling.state
grooming=CatBehavior(42);grooming.state=2;grooming.until=1000
seen=set()
for _ in range(900):
    grooming.advance();seen.add(grooming.groom_row())
assert {0,7,14,15}<=seen,('missing grooming phase or pause',seen)
for seed in range(12):
    wash=CatBehavior(seed);wash.clock=2000
    assert wash.groom_row()==7,'new grooming session skipped licking the paw'
    previous=7
    for _ in range(900):
        wash.advance();row=wash.groom_row()
        if row and row!=previous:
            if row==14:assert previous==7,'head wash did not follow paw licking'
            previous=row
    wash.clock+=100
    assert wash.groom_row()==7,'resumed grooming skipped licking the paw'
assert all(grooming.duration(2)>=450 for _ in range(20)),'grooming sessions too short'
walker=CatBehavior(42);walker.next_walk_pause=10
for _ in range(100):
    walker.advance()
    if walker.walk_pauses():
        break
assert walker.walk_pause_until-walker.clock>=7,'missing natural walk pauses'
print('PASS: independent activity/animation/speeds, uninterrupted naps, walk-to-sit-to-rest transitions')
print('PASS: extended face/paw/head/body grooming with short pauses')
