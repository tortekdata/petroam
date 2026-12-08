#!/usr/bin/python3
"""PetRoam desktop companions. Debian package uses system PyQt5."""
import ctypes as C
import json
import math
import os
from pathlib import Path
import random
import sys
import tempfile
import subprocess
from PyQt5.QtCore import Qt, QTimer, QPoint, QLockFile, QRectF, QUrl
from PyQt5.QtGui import QPixmap, QPainter, QIcon, QCursor, QColor, QPen, QPainterPath, QDesktopServices
from room_scene import RoomScene, CatGaze
from PyQt5.QtWidgets import QApplication, QWidget, QSystemTrayIcon, QMenu, QActionGroup, QInputDialog, QMessageBox

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / 'assets'
COUNTS = [6, 8, 8, 4, 5, 8, 6, 6, 6, 8, 8, 4, 4, 4, 4, 4]
SAVER_DELAYS=(1,5,10,15,30)

def saver_minutes(value):
    return value if type(value) is int and value in SAVER_DELAYS else 1

def clean_name(value,fallback):
    if not isinstance(value,str):return fallback
    return ''.join(c for c in value.strip() if c.isprintable())[:24] or fallback

def atomic_save(path,data):
    path.parent.mkdir(parents=True,exist_ok=True)
    temporary=None
    try:
        with tempfile.NamedTemporaryFile(mode='w',encoding='utf-8',dir=path.parent,prefix='.petroam-',suffix='.tmp',delete=False) as stream:
            temporary=Path(stream.name)
            json.dump(data,stream,ensure_ascii=False)
            stream.flush();os.fsync(stream.fileno())
        os.replace(temporary,path)
    finally:
        if temporary is not None and temporary.exists():temporary.unlink()


class CatBehavior:
    def __init__(self, seed=None):
        self.random=random.Random(seed)
        self.gaze=CatGaze(seed)
        self.walk_speed=self.random.uniform(1.25,2.7)
        self.run_speed=self.random.uniform(5,9)
        self.animation_rate=self.random.uniform(0.8,1.2)
        self.animation_clock=self.random.randrange(200)
        self.clock=0;self.state=self.random.choice((0,1,2,2,3,4,5))
        self.until=self.duration(self.state);self.settle=0
        self.motion_speed=0.0
        self.next_react=0;self.play_target=(0,0)
        self.pause_until=0;self.next_pause=self.random.randrange(125,350)
        self.walk_pause_until=0;self.next_walk_pause=self.random.randrange(220,520)
        self.groom_phase=self.random.randrange(3);self.next_groom_phase=self.random.randrange(80,180);self.groom_pause_until=0
        self.last_groom_clock=-100

    def duration(self,state):
        low,high={2:(450,1100),3:(1000,3000),4:(500,1500),5:(400,1200),1:(80,260)}.get(state,(150,450))
        return self.random.randrange(low,high)

    def frame(self,duration,count):return (int(self.animation_clock)//duration)%count

    def advance(self):
        self.clock+=1;self.animation_clock+=self.animation_rate

    def activity(self):
        if self.settle:self.settle-=1
        if self.clock<self.until:return False
        previous=self.state;self.state=self.random.choice((0,1,2,2,3,4,5))
        self.settle=18 if previous==1 and self.state!=1 else 10 if previous>=3 and self.state==1 else 0
        self.until=self.clock+self.duration(self.state)+self.settle
        return True

    @property
    def effective_state(self):return (1 if self.settle>10 and self.state!=1 else 0) if self.settle else self.state

    def watches(self):
        if self.clock>=self.next_pause:
            self.pause_until=self.clock+self.random.randrange(12,45)
            self.next_pause=self.clock+self.random.randrange(150,450)
        return self.clock<self.pause_until

    def walk_pauses(self):
        if self.clock>=self.next_walk_pause:
            self.walk_pause_until=self.clock+self.random.randrange(8,22)
            self.next_walk_pause=self.clock+self.random.randrange(220,520)
        return self.clock<self.walk_pause_until

    def groom_row(self):
        if self.last_groom_clock<0 or self.clock-self.last_groom_clock>1:
            self.groom_phase=0;self.groom_pause_until=self.clock;self.next_groom_phase=self.clock+self.random.randrange(40,70)
        self.last_groom_clock=self.clock
        if self.clock>=self.next_groom_phase:
            self.groom_phase=(self.groom_phase+1)%5
            self.groom_pause_until=self.clock+self.random.randrange(8,16)
            self.next_groom_phase=self.clock+self.random.randrange(60,100)
        return 0 if self.clock<self.groom_pause_until else (7,14,7,14,15)[self.groom_phase]


class X11:
    """Read-only pointer/idle state and an explicitly grabbed Ctrl+Alt+N."""
    class Idle(C.Structure):
        _fields_ = [('window', C.c_ulong), ('state', C.c_int), ('kind', C.c_int),
                    ('til_or_since', C.c_ulong), ('idle', C.c_ulong), ('mask', C.c_ulong)]

    def __init__(self):
        self.display = None
        self.error_callback = None
        if os.environ.get('XDG_SESSION_TYPE') == 'wayland':
            return
        try:
            self.x = C.CDLL('libX11.so.6')
            self.ss = C.CDLL('libXss.so.1')
            self.x.XOpenDisplay.argtypes = [C.c_char_p]
            self.x.XOpenDisplay.restype = C.c_void_p
            self.display = self.x.XOpenDisplay(None)
            if not self.display:
                return
            self.x.XDefaultRootWindow.argtypes = [C.c_void_p]
            self.x.XDefaultRootWindow.restype = C.c_ulong
            self.root = self.x.XDefaultRootWindow(self.display)
            self.ss.XScreenSaverQueryInfo.argtypes = [C.c_void_p, C.c_ulong, C.POINTER(self.Idle)]
            self.x.XKeysymToKeycode.argtypes = [C.c_void_p, C.c_ulong]
            self.x.XKeysymToKeycode.restype = C.c_uint
            self.x.XGrabKey.argtypes = [C.c_void_p, C.c_int, C.c_uint, C.c_ulong, C.c_int, C.c_int, C.c_int]
            self.x.XPending.argtypes = [C.c_void_p]
            self.x.XNextEvent.argtypes = [C.c_void_p, C.c_void_p]
            self.x.XSync.argtypes = [C.c_void_p, C.c_int]
            self.x.XCloseDisplay.argtypes = [C.c_void_p]
            self.x.XQueryPointer.argtypes = [C.c_void_p, C.c_ulong, C.POINTER(C.c_ulong), C.POINTER(C.c_ulong), C.POINTER(C.c_int), C.POINTER(C.c_int), C.POINTER(C.c_int), C.POINTER(C.c_int), C.POINTER(C.c_uint)]
            # A hotkey conflict must not terminate Xlib's client.
            callback = C.CFUNCTYPE(C.c_int, C.c_void_p, C.c_void_p)
            self.error_callback = callback(lambda *_: 0)
            self.x.XSetErrorHandler.argtypes = [callback]
            self.x.XSetErrorHandler(self.error_callback)
            code = self.x.XKeysymToKeycode(self.display, ord('n'))
            for locks in (0, 2, 16, 18):
                self.x.XGrabKey(self.display, code, 4 | 8 | locks, self.root, 0, 1, 1)
            self.x.XSync(self.display, 0)
        except (OSError, AttributeError):
            self.close()

    def idle(self):
        if not self.display:
            return 0
        state = self.Idle()
        return state.idle if self.ss.XScreenSaverQueryInfo(self.display, self.root, C.byref(state)) else 0

    def pointer(self):
        if not self.display:
            return QCursor.pos()
        root, child = C.c_ulong(), C.c_ulong()
        x, y, wx, wy, mask = C.c_int(), C.c_int(), C.c_int(), C.c_int(), C.c_uint()
        if self.x.XQueryPointer(self.display, self.root, C.byref(root), C.byref(child), C.byref(x), C.byref(y), C.byref(wx), C.byref(wy), C.byref(mask)):
            return QPoint(x.value, y.value)
        return QCursor.pos()

    def hotkey(self):
        pressed = False
        if self.display:
            event = (C.c_long * 24)()
            while self.x.XPending(self.display):
                self.x.XNextEvent(self.display, C.byref(event))
                pressed |= C.cast(event, C.POINTER(C.c_int))[0] == 2
        return pressed

    def close(self):
        if self.display:
            self.x.XCloseDisplay(self.display)
            self.display = None


class Saver(QWidget):
    def __init__(self,bounds,room,models,identities):
        super().__init__(None,Qt.Tool|Qt.FramelessWindowHint|Qt.WindowStaysOnTopHint|Qt.WindowDoesNotAcceptFocus)
        self.room=room
        self.cached_room=None;self.models=models;self.scene=RoomScene(ASSETS/'room-scene.csv',identities)
        self.setAttribute(Qt.WA_ShowWithoutActivating)
        self.setGeometry(bounds)

    def paintEvent(self,event):
        painter=QPainter(self);painter.fillRect(self.rect(),QColor(218,202,184))
        painter.setRenderHint(QPainter.SmoothPixmapTransform)
        size=self.room.size().scaled(self.size(),Qt.KeepAspectRatio)
        fitted=QRectF((self.width()-size.width())/2,self.height()-size.height(),size.width(),size.height())
        if self.cached_room is None or self.cached_room.size()!=size:self.cached_room=self.room.scaled(size,Qt.KeepAspectRatio,Qt.SmoothTransformation)
        painter.drawPixmap(fitted,self.cached_room,QRectF(self.cached_room.rect()))
        painter.setRenderHint(QPainter.Antialiasing)
        for kind,item in self.scene.depth_order():
            if kind=='cat':
                cat=item;width=cat.width*fitted.width();x=fitted.left()+cat.x*fitted.width();y=fitted.top()+cat.y*fitted.height()
                painter.setPen(Qt.NoPen);painter.setBrush(QColor(45,30,20,15 if cat.jump or cat.hop>0 else 35))
                painter.drawEllipse(QRectF(x-width*0.3,y-width*0.025,width*0.6,width*0.05))
                dest=QRectF(x-width/2,y-cat.hop*fitted.height()-width*196/192,width,width*208/192)
                if cat.fade<1:
                    painter.setOpacity(1-cat.fade);self.models[cat.identity].draw_pose(painter,cat.previous_row,cat.previous_frame,dest)
                painter.setOpacity(cat.fade);self.models[cat.identity].draw_pose(painter,cat.row,cat.frame,dest);painter.setOpacity(1)
            else:
                toy=item;i=self.scene.toys.index(toy)
                x=fitted.left()+toy.x*fitted.width();y=fitted.top()+toy.y*fitted.height();r=fitted.width()*0.0075
                painter.setPen(Qt.NoPen);painter.setBrush(QColor(40,25,15,45));painter.drawEllipse(QRectF(x-r,y-r*0.15,r*2,r*0.5))
                painter.save();painter.translate(x,y-r*0.55);painter.rotate(toy.angle*57.3)
                if i==0:
                    painter.setBrush(QColor(145,186,112));painter.drawEllipse(QRectF(-r,-r,r*2,r*2))
                    painter.setPen(QPen(QColor(85,126,63),max(1,r*0.1)));painter.drawArc(QRectF(-r*0.65,-r,r*1.1,r*2),60*16,260*16)
                    painter.setPen(Qt.NoPen);painter.setBrush(QColor('honeydew'));painter.drawEllipse(QRectF(-r*0.45,-r*0.55,r*0.4,r*0.3))
                else:
                    path=QPainterPath();path.moveTo(-r,0);path.cubicTo(-r*2,r,-r*2,-r,-r*2.8,0)
                    painter.setPen(QPen(QColor('lightcoral'),max(1,r*0.15)));painter.drawPath(path);painter.setPen(Qt.NoPen)
                    painter.setBrush(QColor('gray'));painter.drawEllipse(QRectF(-r*1.2,-r*0.65,r*2.4,r*1.3))
                    painter.setBrush(QColor('lightpink'));painter.drawEllipse(QRectF(r*0.2,-r,r*0.6,r*0.8))
                    painter.setBrush(QColor('black'));painter.drawEllipse(QRectF(r*0.8,-r*0.2,r*0.15,r*0.15))
                painter.restore()

        if self.scene.fly.active and 0<=self.scene.fly.x<=1:
            radius=max(1,min(2.5,fitted.width()*0.0011));painter.setPen(Qt.NoPen);painter.setBrush(QColor('black'))
            painter.drawEllipse(QRectF(fitted.left()+self.scene.fly.x*fitted.width()-radius,fitted.top()+self.scene.fly.y*fitted.height()-radius,radius*2,radius*2))

    def advance(self,allow_fly=True):self.scene.step(allow_fly);self.update()


class Pet(QWidget):
    def __init__(self, name, atlas, offset):
        super().__init__(None, Qt.Tool | Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint | Qt.WindowTransparentForInput)
        self.setAttribute(Qt.WA_TranslucentBackground)
        self.setAttribute(Qt.WA_ShowWithoutActivating)
        self.setWindowTitle(name)
        self.name, self.atlas = name, atlas
        self.cell_width=192
        self.pose_rects=None
        self.behavior=CatBehavior()
        self.trail=[]
        self.dragging=False;self.interactive=False;self.manual_floor=None
        self.drag_started=lambda:None
        self.drag_finished=lambda:None
        self.drawn_row=None;self.drawn_frame=0;self.fade=1.0
        self.row = self.frame = 0
        self.depth = self.target_depth = 1.0
        self.next_blink,self.blink_start=0,-10
        area = QApplication.primaryScreen().availableGeometry()
        self.xpos, self.ypos, self.target = area.left() + 100 + offset, area.bottom() - 190, area.left() + 250 + offset
        self.resize_pet(144)

    def resize_pet(self, width):
        self.resize(width, round(width * 208 / 192) + 18)

    def body_bounds(self):
        x,y,w,h=self.body_rects[self.row]
        return QRectF(self.xpos+x*self.width()/192,self.ypos+y*(self.height()-18)/208,w*self.width()/192,h*(self.height()-18)/208)

    def allow_drag(self,allow):
        if self.interactive==allow:return
        self.interactive=allow
        visible=self.isVisible()
        self.setWindowFlag(Qt.WindowTransparentForInput,not allow)
        if visible:self.show()

    def mousePressEvent(self,event):
        if event.button()!=Qt.LeftButton or not event.modifiers()&Qt.ShiftModifier:return
        self.dragging=True
        self.drag_offset=event.globalPos()-QPoint(round(self.xpos),round(self.ypos))
        self.drag_started()
        event.accept()

    def mouseMoveEvent(self,event):
        if not self.dragging:return
        point=event.globalPos()
        area=(QApplication.screenAt(point) or QApplication.primaryScreen()).availableGeometry()
        self.xpos=max(area.left(),min(area.right()-self.width()+1,point.x()-self.drag_offset.x()))
        self.ypos=max(area.top(),min(area.bottom()-self.height()+1,point.y()-self.drag_offset.y()))
        self.manual_floor=self.ypos
        self.move(round(self.xpos),round(self.ypos))

    def end_drag(self):
        if not self.dragging:return
        self.dragging=False;self.trail=[];self.behavior.motion_speed=0
        self.drag_finished()

    def mouseReleaseEvent(self,event):
        if event.button()==Qt.LeftButton:self.end_drag()

    def draw_pose(self,p,row,frame,dest=None):
        dest=QRectF(0,0,self.width(),self.height()-18) if dest is None else dest
        if self.pose_rects:
            x,y,w,h=self.pose_rects[row]
            dest=QRectF(dest.x()+x*dest.width()/192,dest.y()+y*dest.height()/208,w*dest.width()/192,h*dest.height()/208)
        p.drawPixmap(dest,self.atlas,QRectF(frame*self.cell_width,row*208,self.cell_width,208))

    def paintEvent(self, event):
        p = QPainter(self)
        p.setRenderHint(QPainter.SmoothPixmapTransform)
        group=lambda row:1 if row==2 else row
        if self.drawn_row is not None and group(self.drawn_row)!=group(self.row):
            self.fade_row,self.fade_frame=self.drawn_row,self.drawn_frame;self.fade=0.0
        self.fade=min(1.0,self.fade+0.10)
        if self.fade<1:
            p.setOpacity(1-self.fade)
            self.draw_pose(p,self.fade_row,self.fade_frame)
        p.setOpacity(self.fade)
        self.draw_pose(p,self.row,self.frame)
        self.drawn_row,self.drawn_frame=self.row,self.frame
        p.setOpacity(1)
        p.setPen(Qt.white)
        p.fillRect(0, self.height()-18, self.width(), 18, QColor(25, 25, 30, 180))
        label=p.fontMetrics().elidedText(self.name,Qt.ElideRight,max(1,self.width()-8))
        p.drawText(0, self.height()-18, self.width(), 18, Qt.AlignCenter, label)
        p.end()


class Laser(QWidget):
    def __init__(self):
        super().__init__(None, Qt.Tool | Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint | Qt.WindowTransparentForInput)
        self.setAttribute(Qt.WA_TranslucentBackground)
        self.setAttribute(Qt.WA_ShowWithoutActivating)
        self.resize(16, 16)

    def paintEvent(self, event):
        p = QPainter(self)
        p.setRenderHint(QPainter.Antialiasing)
        p.setBrush(Qt.red)
        p.setPen(Qt.darkRed)
        p.drawEllipse(2, 2, 11, 11)
        p.end()


class Companions:
    def __init__(self, app, smoke=False, config_path=None):
        self.app, self.tick = app, 0
        self.smoke=smoke;self.last_save_error=None
        self.shown_icon=None
        self.config = Path(config_path) if config_path is not None else Path(os.environ.get('XDG_CONFIG_HOME', str(Path.home()/'.config'))) / 'nero-og-balder/settings.json'
        self.selected, self.size, self.always = 0, 1, False
        self.names=['Nero','Balder']
        self.screensaver=False;self.saver_windows=[]
        self.saver_minutes=1;self.saver_preview=False;self.preview_arm_tick=0;self.preview_idle=0
        self.room=QPixmap(str(ASSETS/'room-interactive.png'))
        if self.room.isNull():raise RuntimeError('Missing living-room backdrop')
        if not smoke or config_path is not None:
            try:
                data = json.loads(self.config.read_text(encoding='utf-8'))
                self.selected = max(0, min(2, int(data['cat'])))
                self.size = max(0, min(3, int(data['size'])))
                self.always = bool(data['always'])
                self.screensaver=data.get('screensaver',False) is True
                self.saver_minutes=saver_minutes(data.get('saver_minutes'))
                names=data.get('names',[])
                if isinstance(names,list):
                    self.names=[clean_name(names[i] if len(names)>i else None,self.names[i]) for i in range(2)]
            except (OSError, ValueError, KeyError, TypeError):
                pass
        self.play = self.paused = self.laser_enabled = False
        self.pair,self.pair_until,self.pair_next=0,0,1500
        self.contact_until=self.next_contact=0;self.was_contact=False
        self.pair_leader,self.pair_lag,self.both_were_active=0,12,False
        self.x11 = X11()
        if not self.x11.display:
            self.always = True
        self.pets = [Pet(name, QPixmap(str(ASSETS/file)), i*200) for i, (name, file) in enumerate([('Nero','nero.png'), ('Balder','balder.png')])]
        metrics=[[int(value) for value in line.split(',')] for line in (ASSETS/'size.csv').read_text().splitlines()]
        for i,pet in enumerate(self.pets):
            pet.pose_rects={}
            pet.body_rects={}
            for values in metrics:
                row=values[0];x,y,w,h=values[1+i*4:5+i*4];scale=values[9]/h
                pet.pose_rects[row]=(96-(x+w/2)*scale,196-(y+h)*scale,192*scale,208*scale)
                pet.body_rects[row]=(96-w*scale/2,196-values[9],w*scale,values[9])
            pet.identity=i
        for pet in self.pets:
            if pet.atlas.isNull() or pet.atlas.width()!=1536 or pet.atlas.height()!=3328:
                raise RuntimeError('Missing or invalid cat atlas: '+pet.name)
        self.icons = [QIcon(p.atlas.copy(48, 45 if i else 62, 96 if i else 80, 96 if i else 80)) for i,p in enumerate(self.pets)]
        self.groom=Pet('Nero og Balder',QPixmap(str(ASSETS/'grooming.png')),0)
        self.groom.cell_width=384
        self.drag_visible_until=0
        for pet in self.pets:
            pet.drag_started=self.start_drag
            pet.drag_finished=self.finish_drag
        if self.groom.atlas.isNull():raise RuntimeError('Missing grooming atlas')
        self.laser = Laser()
        self.menu = QMenu()
        self.menu.addAction('PetRoam').setEnabled(False)
        cats = QActionGroup(self.menu)
        self.cat_actions=[]
        for i, name in enumerate((*self.names,'Begge')):
            a = self.menu.addAction(name)
            self.cat_actions.append(a)
            a.setCheckable(True); a.setChecked(i == self.selected); cats.addAction(a)
            a.triggered.connect(lambda checked, n=i: self.choose(n))
        name_menu=self.menu.addMenu('Navn på dyrene')
        self.rename_actions=[]
        for i,name in enumerate(self.names):
            self.rename_actions.append(name_menu.addAction('Endre navn på '+name,lambda checked=False,n=i:self.rename(n)))
        sizes = self.menu.addMenu('Størrelse på kattene')
        group = QActionGroup(sizes)
        for i, name in enumerate(('Liten','Middels','Stor','Adaptiv størrelse (3D-effekt)')):
            a = sizes.addAction(name)
            a.setCheckable(True); a.setChecked(i == self.size); group.addAction(a)
            a.triggered.connect(lambda checked, n=i: self.resize(n))
        self.menu.addSeparator()
        self.play_action = self.menu.addAction('Lek · Ctrl+Alt+N', self.toggle)
        self.play_action.setCheckable(True)
        self.check('Laserprikk ved musepekeren', False, lambda value: setattr(self,'laser_enabled',value))
        self.check('Vis også mens jeg bruker PC-en', self.always, self.set_always)
        saver_menu=self.menu.addMenu('Skjermsparer')
        self.saver_action=saver_menu.addAction('Aktivert')
        self.saver_action.setCheckable(True);self.saver_action.setChecked(self.screensaver)
        self.saver_action.setEnabled(bool(self.x11.display))
        self.saver_action.setToolTip('Krever X11 for å oppdage inaktivitet og avslutte ved aktivitet.')
        self.saver_action.triggered.connect(self.set_screensaver)
        saver_menu.setEnabled(bool(self.x11.display))
        delay_menu=saver_menu.addMenu('Start etter');delay_group=QActionGroup(delay_menu)
        self.saver_delay_actions=[]
        for minutes in SAVER_DELAYS:
            action=delay_menu.addAction(str(minutes)+' min');action.setCheckable(True)
            action.setChecked(minutes==self.saver_minutes);delay_group.addAction(action)
            action.triggered.connect(lambda checked,n=minutes:self.set_saver_minutes(n))
            self.saver_delay_actions.append(action)
        saver_menu.addAction('Forhåndsvis',self.preview_saver)
        self.pause_action=self.check('Pause / skjul kattene', False, self.pause)
        self.menu.addSeparator()
        self.menu.addAction('Oppdateringer …',self.open_updates)
        self.menu.addAction('Om PetRoam',lambda:QMessageBox.information(None,'PetRoam','PetRoam v'+app.applicationVersion()+'\n\nProgramvaren leveres som den er, uten garanti, og brukes på eget ansvar. Opphavspersoner og bidragsytere fraskriver seg ansvar i den grad gjeldende lov tillater det. Se LICENSE for MIT-vilkårene.'))
        self.menu.addAction('Avslutt', app.quit)
        self.tray = QSystemTrayIcon(self.icons[self.selected % 2], app)
        self.tray.setToolTip('PetRoam v'+app.applicationVersion()+' · Ctrl+Alt+N')
        self.tray.setContextMenu(self.menu)
        self.apply_names()
        self.tray.activated.connect(lambda reason: self.toggle() if reason == QSystemTrayIcon.DoubleClick else None)
        if not smoke:
            self.tray.show()
        self.timer = QTimer()
        self.timer.timeout.connect(self.step)
        if not smoke:
            self.timer.start(40)
        app.aboutToQuit.connect(self.close)

    def check(self, title, value, callback):
        a = self.menu.addAction(title); a.setCheckable(True); a.setChecked(value); a.toggled.connect(callback)
        return a

    def open_updates(self):
        url='https://github.com/tortekdata/petroam/releases'
        if not QDesktopServices.openUrl(QUrl(url)):
            QMessageBox.information(None,'PetRoam','Last ned ny versjon fra:\n'+url)

    def update_contact(self,active):
        if not active or self.pair:self.was_contact=False;self.contact_until=0;return
        a,b=self.pets
        near=all(p.behavior.state!=3 and not p.behavior.settle for p in self.pets) and abs((a.xpos+a.width()/2)-(b.xpos+b.width()/2))<(a.width()+b.width())*0.42 and abs((a.ypos+a.height())-(b.ypos+b.height()))<35
        if near and not self.was_contact and self.tick>=self.next_contact:
            self.next_contact=self.tick+random.randrange(400,1000)
            if random.random()<0.40:
                self.contact_until=self.tick+random.randrange(25,65)
                for pet in self.pets:pet.behavior.gaze.next_focus=0
        self.was_contact=near

    def save(self,names=None):
        try:
            atomic_save(self.config,dict(cat=self.selected,size=self.size,always=self.always,names=self.names if names is None else names,screensaver=self.screensaver,saver_minutes=self.saver_minutes))
            self.last_save_error=None;return True
        except OSError as error:
            self.last_save_error=str(error)
            if not self.smoke:QMessageBox.warning(None,'PetRoam','Innstillingene ble ikke lagret. Forrige lagrede valg er beholdt.\n'+str(error))
            return False

    def apply_names(self):
        for i,name in enumerate(self.names):
            self.pets[i].name=name;self.pets[i].setWindowTitle(name)
            self.cat_actions[i].setText(name.replace('&','&&'))
            self.rename_actions[i].setText('Endre navn på '+name.replace('&','&&'))
        self.groom.name=' og '.join(self.names)
        self.shown_icon=None

    def rename(self,index):
        value,accepted=QInputDialog.getText(None,'Navn på dyret','Nytt navn:',text=self.names[index])
        if accepted:self.set_name(index,value)

    def set_name(self,index,value):
        candidate=list(self.names);candidate[index]=clean_name(value,self.names[index])
        if not self.save(candidate):return False
        self.names=candidate;self.apply_names();return True

    def choose(self, n): self.selected=n; self.save()
    def resize(self, n): self.size=n; self.save()
    def set_always(self, value): self.always=value; self.save()
    def pause(self, value):
        self.paused=value
        if value: self.play=False; self.play_action.setChecked(False)

    def toggle(self):
        self.play=not self.play; self.paused=False; self.play_action.setChecked(self.play)

    def start_drag(self):
        self.pair=0;self.pair_next=self.tick+1500;self.groom.hide()

    def finish_drag(self):self.drag_visible_until=self.tick+250

    def set_screensaver(self,value):
        previous=self.screensaver;self.screensaver=value
        if not self.save():self.screensaver=previous
        self.saver_action.setChecked(self.screensaver)
        self.saver_preview=False
        self.update_screensaver(False)

    def set_saver_minutes(self,minutes):
        previous=self.saver_minutes;self.saver_minutes=saver_minutes(minutes)
        if not self.save():self.saver_minutes=previous
        for action,value in zip(self.saver_delay_actions,SAVER_DELAYS):action.setChecked(value==self.saver_minutes)

    def preview_saver(self):
        self.paused=self.play=False;self.play_action.setChecked(False)
        self.pause_action.setChecked(False)
        self.saver_preview=True;self.preview_arm_tick=self.tick+10

    def saver_active(self,idle_ms,dragging):
        if self.saver_preview:
            if self.tick<=self.preview_arm_tick:self.preview_idle=idle_ms
            elif idle_ms<self.preview_idle:self.saver_preview=False
            else:self.preview_idle=idle_ms
        if self.paused or self.play or dragging:self.saver_preview=False
        return bool(self.x11.display) and not self.paused and not self.play and not dragging and (self.saver_preview or (self.screensaver and idle_ms>=self.saver_minutes*60000))

    def update_screensaver(self,active):
        bounds=[s.geometry() for s in QApplication.screens()]
        if active and len(bounds)==len(self.saver_windows) and all(w.geometry()==b for w,b in zip(self.saver_windows,bounds)):return
        for window in self.saver_windows:window.close();window.deleteLater()
        self.saver_windows=[]
        if active:
            for rect in bounds:
                identities=[i for i,p in enumerate(self.pets) if self.selected in (i,2) and (QApplication.screenAt(QPoint(round(p.xpos+p.width()/2),round(p.ypos+p.height()/2))) or QApplication.primaryScreen()).geometry()==rect]
                window=Saver(rect,self.room,self.pets,identities);window.show();self.saver_windows.append(window)
            for pet in (*self.pets,self.groom):
                if pet.isVisible():pet.raise_()

    def step(self):
        self.tick += 1
        if self.x11.hotkey(): self.toggle()
        point = self.x11.pointer()
        shift=bool(QApplication.queryKeyboardModifiers()&Qt.ShiftModifier)
        dragging=any(p.dragging for p in self.pets)
        idle_ms=self.x11.idle();idle=idle_ms>=60000
        self.update_screensaver(self.saver_active(idle_ms,dragging))
        if self.saver_windows:
            self.pair=0;self.groom.hide();self.laser.hide()
            for pet in self.pets:pet.hide()
            for window in self.saver_windows:window.advance(not any(other is not window and other.scene.fly.active for other in self.saver_windows))
            return
        if dragging:self.drag_visible_until=self.tick+250
        keep_visible_for_drag=shift and any(p.isVisible() for p in self.pets)
        visible = not self.paused and (self.always or self.play or self.saver_preview or keep_visible_for_drag or self.tick<self.drag_visible_until or idle)
        index=(self.tick//100)%2 if self.selected==2 else self.selected
        if self.shown_icon!=(self.selected,index):
            self.tray.setIcon(self.icons[index])
            self.tray.setToolTip('PetRoam v'+self.app.applicationVersion()+' · '+(' og '.join(self.names) if self.selected==2 else self.names[index])+' · Ctrl+Alt+N')
            self.shown_icon=(self.selected,index)
        self.laser.setVisible(visible and self.play and self.laser_enabled)
        if self.laser.isVisible(): self.laser.move(point.x()-8, point.y()-8)
        both_active=visible and self.selected==2 and not self.play and not dragging
        self.update_contact(both_active)
        if both_active and not self.both_were_active:self.pair_next=self.tick+random.randrange(1500,3000)
        self.both_were_active=both_active
        if self.pair and (self.tick>=self.pair_until or not both_active):
            self.pair=0;self.pair_next=self.tick+random.randrange(1500,4500)
        if both_active and not self.pair and self.tick>=self.contact_until and self.tick>=self.pair_next:
            left,right=self.pets
            nearby=abs(left.xpos-right.xpos)<450 and abs(left.ypos-right.ypos)<250
            awake=all(p.behavior.state!=3 and not p.behavior.settle for p in self.pets)
            if nearby and awake and random.random()<0.6:
                self.pair=random.choice((1,2));self.pair_leader=random.randrange(2);self.pair_lag=random.randrange(8,21)
                self.pair_until=self.tick+random.randrange(100,170)
            else:self.pair_next=self.tick+random.randrange(500,1125)
        for i, pet in enumerate(self.pets):
            pet.allow_drag(shift or pet.dragging)
            enabled=visible and self.selected in (i,2)
            if pet.dragging and (not enabled or not QApplication.mouseButtons()&Qt.LeftButton):pet.end_drag()
            pet.setVisible(enabled and not (self.pair==1 and self.groom.isVisible()))
            if not enabled: continue
            if pet.dragging:continue
            old_x,old_y=pet.xpos,pet.ypos
            behavior=pet.behavior;behavior.advance()
            screen=QApplication.screenAt(point if self.play else QPoint(round(pet.xpos),round(pet.ypos))) or QApplication.primaryScreen()
            area=screen.availableGeometry()
            if self.size==3:
                if self.play: pet.target_depth=max(0,min(1,(point.y()-area.top())/max(1,area.height())))
                if self.pair: pet.target_depth=self.pets[0].target_depth
                pet.depth+=(pet.target_depth-pet.depth)*0.018
                width=round(58+158*pet.depth)
            else: width=(96,144,216)[self.size]
            pet.resize_pet(width)
            if self.tick<self.contact_until and both_active:pet.row=pet.frame=0;behavior.until+=1
            elif self.play:
                if behavior.clock>=behavior.next_react:
                    behavior.play_target=(max(area.left(),min(area.right()-pet.width(),point.x()-pet.width()/2+math.sin(behavior.animation_clock*0.035)*30)),max(area.top(),min(area.bottom()-pet.height(),point.y()-pet.height()/2)))
                    behavior.next_react=behavior.clock+behavior.random.randrange(3,11)
                if behavior.watches():pet.row=pet.frame=0;behavior.motion_speed*=0.65
                else:
                    tx,ty=behavior.play_target
                    if math.hypot(tx-pet.xpos,ty-pet.ypos)>12:self.move_toward(pet,tx,ty,behavior.run_speed)
                    else:pet.row=4;pet.frame=behavior.frame(4,5)
            else:
                if self.pair:behavior.until+=1
                elif behavior.activity():
                    if behavior.state==1:
                        pet.target=behavior.random.uniform(area.left(),max(area.left(),area.right()-pet.width()))
                        if self.size==3:pet.target_depth=behavior.random.random()
                    elif self.size==3:pet.target_depth=pet.depth
                state=behavior.effective_state
                floor=area.top()+area.height()*((0.62+0.38*pet.depth) if self.saver_windows else (0.3+0.7*pet.depth))-pet.height() if self.size==3 else area.bottom()-pet.height()
                if not self.saver_windows and self.size!=3 and pet.manual_floor is not None:floor=max(area.top(),min(area.bottom()-pet.height(),pet.manual_floor))
                pet.ypos+=(floor-pet.ypos)*0.15
                if self.pair:
                    lead=self.pets[self.pair_leader]
                    follow=lead.trail[-1-self.pair_lag] if len(lead.trail)>self.pair_lag else (lead.xpos,lead.ypos)
                    tx=(self.pets[0].xpos+self.pets[1].xpos)/2+(-0.325 if i==0 else 0.325)*pet.width() if self.pair==1 else (area.left()+area.width()*(0.25 if (self.tick//100)%2 else 0.75) if i==self.pair_leader else follow[0])
                    tx=max(area.left(),min(area.right()-pet.width(),tx))
                    self.move_toward(pet,tx,floor,behavior.walk_speed if self.pair==1 else behavior.run_speed*0.65)
                    if self.pair==1 and abs(pet.xpos-tx)<12:pet.row=7 if i==(self.tick//75)%2 else 0;pet.frame=behavior.frame(5,6) if pet.row==7 else 0
                elif state==1 and (abs(pet.target-pet.xpos)>3 or abs(pet.target_depth-pet.depth)>0.025):
                    coast=(behavior.settle-10)/8 if behavior.settle>10 else 1
                    self.move_toward(pet,pet.target,floor,behavior.walk_speed*coast)
                elif state==2:
                    pet.row=behavior.groom_row();pet.frame=behavior.frame(5,COUNTS[pet.row]) if pet.row else 0
                elif state in (3,4,5):
                    pet.row={3:13,4:11,5:12}[state];pet.frame=behavior.frame(12,COUNTS[pet.row])
                else:
                    pet.row=pet.frame=0
                    if not pet.next_blink:pet.next_blink=behavior.clock+behavior.random.randrange(150,300)
                    if behavior.clock>=pet.next_blink:pet.blink_start=behavior.clock;pet.next_blink=behavior.clock+behavior.random.randrange(150,300)
                    elapsed=behavior.clock-pet.blink_start
                    if 0<=elapsed<6:pet.frame=(1,2,3,3,4,5)[elapsed]
            pet.xpos=max(area.left(),min(area.right()-pet.width(),pet.xpos))
            pet.ypos=max(area.top(),min(area.bottom()-pet.height(),pet.ypos))
            if pet.row==0 and pet.frame==0 and (self.play or behavior.effective_state<2 or self.tick<self.contact_until):
                other=self.pets[1-i];focus=self.play or (other.isVisible() and (self.tick<self.contact_until or behavior.clock%200<90))
                if self.play:dx=point.x()-(pet.xpos+pet.width()/2);dy=point.y()-(pet.ypos+pet.height()*0.3)
                else:dx=(other.xpos+other.width()/2)-(pet.xpos+pet.width()/2);dy=(other.ypos+other.height()*0.3)-(pet.ypos+pet.height()*0.3)
                pose=behavior.gaze.pose(behavior.clock,dx,dy,focus,i)
                if pose is not None:pet.row,pet.frame=pose
            if self.selected==2 and self.pair!=1:
                other=self.pets[1-i]
                if other.isVisible() and pet.body_bounds().intersects(other.body_bounds()):
                    next_x,next_y=pet.xpos,pet.ypos;pet.xpos,pet.ypos=old_x,old_y
                    if pet.body_bounds().intersects(other.body_bounds()):pet.xpos,pet.ypos=next_x,next_y
                    else:pet.row=pet.frame=0;pet.behavior.motion_speed=0
            pet.move(round(pet.xpos),round(pet.ypos));pet.update()
            pet.trail.append((pet.xpos,pet.ypos));pet.trail=pet.trail[-32:]
        self.separate_pets()
        left,right=self.pets
        together=visible and not self.play and self.selected==2 and self.pair==1 and abs(abs(right.xpos-left.xpos)-left.width()*0.65)<22 and abs(right.ypos-left.ypos)<24
        self.groom.setVisible(together)
        if together:
            self.groom.resize(left.width()*2,left.height())
            self.groom.move(round((left.xpos+right.xpos+left.width())/2-self.groom.width()/2),round((left.ypos+right.ypos)/2))
            self.groom.row=(self.tick//100)%2;self.groom.frame=(self.tick//5)%4;self.groom.update()
            for pet in self.pets:pet.hide()

    def move_toward(self, pet, tx, ty, speed):
        dx,dy=tx-pet.xpos,ty-pet.ypos;dist=math.hypot(dx,dy)
        behavior=pet.behavior
        if behavior.walk_pauses():
            behavior.motion_speed*=0.55
            pet.row=0;pet.frame=0
            return
        desired=speed*min(1,dist/65)
        behavior.motion_speed+=(desired-behavior.motion_speed)*0.20
        if dist>3:
            step=min(max(0.12,behavior.motion_speed),dist);pet.xpos+=dx/dist*step;pet.ypos+=dy/dist*step
            pet.row=1 if dx>=0 else 2;pet.frame=behavior.frame(3,8)
        else:behavior.motion_speed*=0.6;pet.row=0;pet.frame=0

    def separate_pets(self):
        if self.selected!=2 or self.pair==1 or any(not p.isVisible() or p.dragging for p in self.pets):return
        if not self.pets[0].body_bounds().intersects(self.pets[1].body_bounds()):return
        moving=0 if self.pets[1].behavior.state==3 and self.pets[0].behavior.state!=3 else 1
        for attempt in range(2):
            pet,other=self.pets[moving],self.pets[1-moving];a,b=pet.body_bounds(),other.body_bounds()
            area=(QApplication.screenAt(QPoint(round(pet.xpos),round(pet.ypos))) or QApplication.primaryScreen()).availableGeometry()
            centers=a.center().x()-b.center().x()
            direction=(-1 if moving==0 else 1) if abs(centers)<0.01 else (1 if centers>0 else -1)
            if attempt==1:direction=-direction
            gap=b.right()-a.left()+8 if direction>0 else a.right()-b.left()+8
            next_x=max(area.left(),min(area.right()-pet.width(),pet.xpos+direction*min(4,gap)))
            if abs(next_x-pet.xpos)>0.01:
                pet.xpos=next_x;pet.move(round(pet.xpos),round(pet.ypos));pet.update();return


    def close(self):
        self.update_screensaver(False)
        self.timer.stop();self.tray.hide();self.laser.close()
        for p in self.pets:p.close()
        self.groom.close()
        self.x11.close()


def main():
    app=QApplication(sys.argv);app.setApplicationName('PetRoam');app.setApplicationVersion('0.1.10');app.setQuitOnLastWindowClosed(False)
    smoke='--smoke-test' in sys.argv
    lock=QLockFile(str(Path(os.environ.get('XDG_RUNTIME_DIR','/tmp'))/('nero-balder-'+str(os.getuid())+'.lock')))
    if not lock.tryLock(0):
        if smoke:print('FAIL: another instance holds the instance lock',file=sys.stderr);return 2
        return 0
    cats=Companions(app,smoke)
    if smoke:
        blocked=subprocess.run([sys.executable,str(Path(__file__).resolve()),'--smoke-test'],capture_output=True,text=True,timeout=10)
        assert blocked.returncode==2 and 'instance lock' in blocked.stderr,'occupied lock produced a false test pass'
        cats.always=True;cats.selected=2
        from unittest.mock import patch
        with patch.object(QDesktopServices,'openUrl',return_value=True) as open_page:
            cats.open_updates()
            assert open_page.call_args[0][0].toString()=='https://github.com/tortekdata/petroam/releases','update menu opened an unexpected page'
        actual_idle=cats.x11.idle
        try:
            cats.always=False;cats.x11.idle=lambda:0
            for pet in cats.pets:pet.hide()
            with patch.object(QApplication,'queryKeyboardModifiers',return_value=Qt.ShiftModifier):
                cats.step();assert all(not p.isVisible() for p in cats.pets),'Shift revealed hidden cats'
                cats.always=True;cats.step();cats.always=False
                cats.step();assert all(p.isVisible() for p in cats.pets),'Shift hid visible pets before dragging'
            with patch.object(QApplication,'queryKeyboardModifiers',return_value=Qt.NoModifier):
                cats.step();assert all(not p.isVisible() for p in cats.pets),'pets stayed visible after Shift was released'
        finally:cats.always=True;cats.x11.idle=actual_idle
        def desktop_snapshot():
            return (cats.size,tuple((p.xpos,p.ypos,p.width(),p.height(),p.depth,p.target_depth,p.manual_floor,p.behavior.clock) for p in cats.pets))
        for mode in range(4):
            cats.size=mode;cats.step();before=desktop_snapshot()
            cats.update_screensaver(True)
            for _ in range(100):
                for window in cats.saver_windows:window.advance()
            cats.update_screensaver(False)
            assert desktop_snapshot()==before,'screensaver changed desktop 2D/3D settings or position'
        cats.size=1
        cats.update_screensaver(True)
        assert len(cats.saver_windows)==len(QApplication.screens()) and all(w.isVisible() for w in cats.saver_windows)
        assert all(not w.grab().isNull() for w in cats.saver_windows)
        cats.update_screensaver(False);assert not cats.saver_windows
        actual_idle=cats.x11.idle
        try:
            cats.x11.idle=lambda:60001
            cats.step();assert not cats.saver_windows,'screensaver enabled by default'
            cats.screensaver=True;cats.step();assert cats.saver_windows,'idle did not open room'
            cats.saver_minutes=5;cats.x11.idle=lambda:299999
            cats.step();assert not cats.saver_windows,'screensaver started before selected delay'
            cats.x11.idle=lambda:300000
            cats.step();assert cats.saver_windows,'selected delay did not open room'
            cats.x11.idle=lambda:0
            cats.step();assert not cats.saver_windows,'activity did not dismiss room'
            cats.screensaver=False;cats.preview_saver();cats.step()
            assert cats.saver_windows,'preview did not open room while disabled'
            cats.tick=cats.preview_arm_tick+1;cats.x11.idle=lambda:1000;cats.step()
            assert cats.saver_windows
            cats.x11.idle=lambda:0;cats.step()
            assert not cats.saver_windows and not cats.saver_preview,'input did not dismiss preview'
            assert not cats.screensaver and cats.saver_minutes==5,'preview changed saved choices'
            cats.screensaver=True;cats.saver_minutes=1
            cats.x11.idle=lambda:60001
            cats.play=True;cats.step();assert not cats.saver_windows,'play opened screensaver'
            cats.play=False;cats.paused=True;cats.step();assert not cats.saver_windows,'pause opened screensaver'
        finally:
            cats.x11.idle=actual_idle;cats.screensaver=False;cats.saver_minutes=1;cats.saver_preview=False;cats.play=False;cats.paused=False
        from PyQt5.QtCore import QEvent, QPointF
        from PyQt5.QtGui import QMouseEvent
        pet=cats.pets[0];area=QApplication.primaryScreen().availableGeometry()
        pet.xpos=area.left()+20;pet.ypos=area.top()+20
        origin=QPointF(pet.xpos+10,pet.ypos+10)
        pet.mousePressEvent(QMouseEvent(QEvent.MouseButtonPress,QPointF(10,10),origin,Qt.LeftButton,Qt.LeftButton,Qt.NoModifier))
        assert not pet.dragging,'regular click started a drag'
        pet.allow_drag(True)
        pet.mousePressEvent(QMouseEvent(QEvent.MouseButtonPress,QPointF(10,10),origin,Qt.LeftButton,Qt.LeftButton,Qt.ShiftModifier))
        assert pet.dragging
        pet.mouseMoveEvent(QMouseEvent(QEvent.MouseMove,QPointF(10,10),QPointF(area.left()+110,area.top()+110),Qt.NoButton,Qt.LeftButton,Qt.ShiftModifier))
        assert (pet.xpos,pet.ypos)==(area.left()+100,area.top()+100),'drag offset changed'
        pet.mouseMoveEvent(QMouseEvent(QEvent.MouseMove,QPointF(0,0),QPointF(area.left(),area.top()),Qt.NoButton,Qt.LeftButton,Qt.ShiftModifier))
        assert (pet.xpos,pet.ypos)==(area.left(),area.top()),'drag escaped screen'
        pet.mouseReleaseEvent(QMouseEvent(QEvent.MouseButtonRelease,QPointF(0,0),QPointF(area.left(),area.top()),Qt.LeftButton,Qt.NoButton,Qt.NoModifier))
        assert not pet.dragging and pet.manual_floor==area.top()
        cats.size=1;pet.behavior.state=0;pet.behavior.until=10000;cats.step()
        assert pet.ypos==area.top(),'drop height was lost'
        pet.manual_floor=None;pet.allow_drag(False)
        for size in range(4):
            cats.size=size
            for _ in range(100):cats.step()
        for pet in cats.pets:
            for row,count in enumerate(COUNTS):
                for frame in range(count):
                    pet.row=row;pet.frame=frame
                    assert not pet.grab().isNull()
        cats.toggle();cats.step();assert cats.play
        for row in range(2):
            for frame in range(4):
                cats.groom.row=row;cats.groom.frame=frame;assert not cats.groom.grab().isNull()
        cats.pause(True);cats.step();assert all(not p.isVisible() for p in cats.pets)
        cats.pair=0;area=QApplication.primaryScreen().availableGeometry()
        for pet in cats.pets:
            pet.show();pet.row=13;pet.xpos=area.right()-pet.width();pet.ypos=area.bottom()-pet.height();pet.behavior.state=0
        cats.pets[0].behavior.state=3;sleeping_x=cats.pets[0].xpos
        for _ in range(150):cats.separate_pets()
        assert not cats.pets[0].body_bounds().intersects(cats.pets[1].body_bounds()),'resting desktop cats overlap'
        assert cats.pets[0].xpos==sleeping_x,'spacing moved the sleeping cat'
        cats.close()
        with tempfile.TemporaryDirectory() as directory:
            config=Path(directory)/'settings.json'
            config.write_text(json.dumps(dict(cat=2,size=1,always=True)))
            renamed=Companions(app,True,config)
            renamed.set_screensaver(True)
            renamed.set_saver_minutes(15)
            assert renamed.names==['Nero','Balder'],'legacy settings lost default names'
            identities=[pet.atlas.cacheKey() for pet in renamed.pets]
            renamed.set_name(0,'  Sølve  ');renamed.set_name(1,'Luna')
            renamed.step()
            assert renamed.pets[0].name=='Sølve' and renamed.pets[1].name=='Luna'
            assert renamed.groom.name=='Sølve og Luna'
            assert 'Sølve' in renamed.tray.toolTip() and 'Luna' in renamed.tray.toolTip()
            assert identities==[pet.atlas.cacheKey() for pet in renamed.pets],'rename changed pet artwork'
            from unittest.mock import patch
            old_data=config.read_bytes()
            with patch('os.replace',side_effect=OSError('simulated replacement failure')):
                assert not renamed.set_name(0,'Not saved')
            assert config.read_bytes()==old_data and renamed.names==['Sølve','Luna'],'failed save changed saved preferences'
            assert renamed.pets[0].name=='Sølve' and renamed.last_save_error,'failed save changed visible name'
            assert not list(config.parent.glob('.petroam-*.tmp')),'failed save left temporary files'
            renamed.step()
            renamed.close()
            reloaded=Companions(app,True,config)
            assert reloaded.screensaver,'screensaver setting did not survive restart'
            assert reloaded.saver_minutes==15,'screensaver delay did not survive restart'
            assert reloaded.names==['Sølve','Luna'],'names did not survive restart'
            assert (reloaded.selected,reloaded.size)==(2,1),'rename changed other preferences'
            reloaded.close()
        print('PASS: Linux render, all poses, sizes, play, pause and persistent independent pet names');return 0
    return app.exec_()


if __name__=='__main__':
    sys.exit(main())
