"""자체 제작 UI 선 아이콘. 외부 아이콘 라이선스에 의존하지 않는다."""
from pathlib import Path
from PIL import Image, ImageDraw
root=Path(__file__).resolve().parents[2]/'Assets/_Project/Resources/AdventureArt'
for name in ['coin','sword','hero','steps','quest','bag','shield']:
    im=Image.new('RGBA',(96,96),(0,0,0,0));d=ImageDraw.Draw(im);white=(255,255,255,255)
    def line(points,width=6):d.line(points,fill=white,width=width,joint='curve')
    if name=='coin':
        d.ellipse((15,15,81,81),outline=white,width=6);line([(48,28),(48,68)]);line([(38,35),(57,35)]);line([(38,60),(57,60)])
    elif name=='sword':
        d.polygon([(26,60),(63,18),(79,17),(78,33),(37,71)],outline=white,width=6);line([(19,52),(45,78)]);line([(31,66),(18,80)])
    elif name=='hero':
        d.ellipse((33,15,63,45),outline=white,width=6);d.arc((17,48,79,112),180,360,fill=white,width=6)
    elif name=='steps':
        d.rounded_rectangle((20,32,39,78),radius=9,outline=white,width=5);d.ellipse((20,13,39,27),fill=white)
        d.rounded_rectangle((57,19,76,65),radius=9,outline=white,width=5);d.ellipse((57,69,76,83),fill=white)
    elif name=='shield':line([(17,22),(48,12),(79,22),(73,58),(48,82),(23,58),(17,22)]);line([(48,28),(48,64)])
    elif name=='bag':
        d.rounded_rectangle((19,29,77,81),radius=10,outline=white,width=6);d.arc((32,12,64,47),180,360,fill=white,width=6);line([(35,52),(61,52)])
    else:
        d.rounded_rectangle((23,14,73,83),radius=6,outline=white,width=6);line([(34,34),(61,34)]);line([(34,49),(61,49)]);line([(34,64),(54,64)])
    im.save(root/f'Icon-{name}.png')
