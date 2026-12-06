"""Catch empty frames, unwanted cells, and cropping of Balder's body/ears."""
from pathlib import Path
from PIL import Image

root=Path(__file__).resolve().parent.parent
counts=[6,8,8,4,5,8,6,6,6,8,8,4,4,4]
for name in ('nero','balder'):
    atlas=Image.open(root/'assets'/f'{name}.png').convert('RGBA')
    assert atlas.size==(1536,2912), (name,atlas.size)
    for row,count in enumerate(counts):
        for column in range(8):
            cell=atlas.crop((column*192,row*208,(column+1)*192,(row+1)*208))
            alpha=cell.getchannel('A')
            bounds=alpha.point(lambda a:255 if a>=100 else 0).getbbox()
            if column<count:
                assert bounds, (name,row,column,'empty pose')
                if name=='balder':
                    left,top,right,bottom=bounds
                    assert left>=2 and top>=2 and right<=190 and bottom<=206,(name,row,column,'clipping',bounds)
            else:
                assert alpha.getextrema()[1]==0,(name,row,column,'unused cell contains pixels')
print('PASS: 170 complete frames; Balder has margins around every pose; unused cells transparent')
