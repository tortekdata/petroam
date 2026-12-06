#!/usr/bin/python3
"""Nero and Balder desktop companions. Debian package uses system PyQt5."""
import ctypes as C
import json
import math
import os
from pathlib import Path
import random
import sys
from PyQt5.QtCore import Qt, QTimer, QPoint, QLockFile
from PyQt5.QtGui import QPixmap, QPainter, QIcon, QCursor, QColor
from PyQt5.QtWidgets import QApplication, QWidget, QSystemTrayIcon, QMenu, QActionGroup

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / 'assets'
COUNTS = [6, 8, 8, 4, 5, 8, 6, 6, 6, 8, 8, 4, 4, 4]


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


class Pet(QWidget):
    def __init__(self, name, atlas, offset):
        super().__init__(None, Qt.Tool | Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint | Qt.WindowTransparentForInput)
        self.setAttribute(Qt.WA_TranslucentBackground)
        self.setAttribute(Qt.WA_ShowWithoutActivating)
        self.setWindowTitle(name)
        self.name, self.atlas = name, atlas
        self.cell_width=192
        self.row = self.frame = 0
        self.depth = self.target_depth = 1.0
        self.state, self.until, self.next_blink, self.blink_start = 0, 0, 0, -10
        area = QApplication.primaryScreen().availableGeometry()
        self.xpos, self.ypos, self.target = area.left() + 100 + offset, area.bottom() - 190, area.left() + 250 + offset
        self.resize_pet(144)

    def resize_pet(self, width):
        self.resize(width, round(width * 208 / 192) + 18)

    def paintEvent(self, event):
        p = QPainter(self)
        p.setRenderHint(QPainter.SmoothPixmapTransform)
        p.drawPixmap(0, 0, self.width(), self.height()-18, self.atlas, self.frame*self.cell_width, self.row*208, self.cell_width, 208)
        p.setPen(Qt.white)
        p.fillRect(0, self.height()-18, self.width(), 18, QColor(25, 25, 30, 180))
        p.drawText(0, self.height()-18, self.width(), 18, Qt.AlignCenter, self.name)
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
    def __init__(self, app, smoke=False):
        self.app, self.tick = app, 0
        self.shown_icon=None
        self.config = Path(os.environ.get('XDG_CONFIG_HOME', str(Path.home()/'.config'))) / 'nero-og-balder/settings.json'
        self.selected, self.size, self.always = 0, 1, False
        if not smoke:
            try:
                data = json.loads(self.config.read_text())
                self.selected = max(0, min(2, int(data['cat'])))
                self.size = max(0, min(3, int(data['size'])))
                self.always = bool(data['always'])
            except (OSError, ValueError, KeyError, TypeError):
                pass
        self.play = self.paused = self.laser_enabled = False
        self.pair, self.pair_until, self.pair_next = 0, 0, 450
        self.x11 = X11()
        if not self.x11.display:
            self.always = True
        self.pets = [Pet(name, QPixmap(str(ASSETS/file)), i*200) for i, (name, file) in enumerate([('Nero','nero.png'), ('Balder','balder.png')])]
        for pet in self.pets:
            if pet.atlas.isNull() or pet.atlas.width()!=1536 or pet.atlas.height()<2912:
                raise RuntimeError('Missing or invalid cat atlas: '+pet.name)
        self.icons = [QIcon(p.atlas.copy(48, 45 if i else 62, 96 if i else 80, 96 if i else 80)) for i,p in enumerate(self.pets)]
        self.groom=Pet('Nero og Balder',QPixmap(str(ASSETS/'grooming.png')),0)
        self.groom.cell_width=384
        if self.groom.atlas.isNull():raise RuntimeError('Missing grooming atlas')
        self.laser = Laser()
        self.menu = QMenu()
        cats = QActionGroup(self.menu)
        for i, name in enumerate(('Nero','Balder (Balto)','Begge')):
            a = self.menu.addAction(name)
            a.setCheckable(True); a.setChecked(i == self.selected); cats.addAction(a)
            a.triggered.connect(lambda checked, n=i: self.choose(n))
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
        self.check('Pause / skjul kattene', False, self.pause)
        self.menu.addSeparator()
        self.menu.addAction('Avslutt', app.quit)
        self.tray = QSystemTrayIcon(self.icons[self.selected % 2], app)
        self.tray.setContextMenu(self.menu)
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

    def save(self):
        self.config.parent.mkdir(parents=True, exist_ok=True)
        self.config.write_text(json.dumps(dict(cat=self.selected, size=self.size, always=self.always)))

    def choose(self, n): self.selected=n; self.save()
    def resize(self, n): self.size=n; self.save()
    def set_always(self, value): self.always=value; self.save()
    def pause(self, value):
        self.paused=value
        if value: self.play=False; self.play_action.setChecked(False)

    def toggle(self):
        self.play=not self.play; self.paused=False; self.play_action.setChecked(self.play)

    def step(self):
        self.tick += 1
        if self.x11.hotkey(): self.toggle()
        point = self.x11.pointer()
        visible = not self.paused and (self.always or self.play or self.x11.idle() >= 60000)
        index=(self.tick//100)%2 if self.selected==2 else self.selected
        if self.shown_icon!=(self.selected,index):
            self.tray.setIcon(self.icons[index])
            self.tray.setToolTip(('Nero og Balder' if self.selected==2 else self.pets[index].name)+' · Ctrl+Alt+N')
            self.shown_icon=(self.selected,index)
        self.laser.setVisible(visible and self.play and self.laser_enabled)
        if self.laser.isVisible(): self.laser.move(point.x()-8, point.y()-8)
        if visible and self.selected==2 and not self.play and self.tick>=self.pair_next:
            self.pair=random.choice((1,2)); self.pair_until=self.tick+220; self.pair_next=self.tick+random.randint(600,1000)
        if self.tick>=self.pair_until or self.play: self.pair=0
        for i, pet in enumerate(self.pets):
            enabled=visible and self.selected in (i,2)
            pet.setVisible(enabled and not (self.pair==1 and self.groom.isVisible()))
            if not enabled: continue
            screen=QApplication.screenAt(point if self.play else QPoint(round(pet.xpos),round(pet.ypos))) or QApplication.primaryScreen()
            area=screen.availableGeometry()
            if self.size==3:
                if self.play: pet.target_depth=max(0,min(1,(point.y()-area.top())/max(1,area.height())))
                if self.pair: pet.target_depth=self.pets[0].target_depth
                pet.depth+=(pet.target_depth-pet.depth)*0.018
                width=round(58+158*pet.depth)
            else: width=(96,144,216)[self.size]
            pet.resize_pet(width)
            if self.play:
                tx=max(area.left(),min(area.right()-pet.width(),point.x()-pet.width()/2+(-25 if i==0 else 55)))
                ty=max(area.top(),min(area.bottom()-pet.height(),point.y()-pet.height()/2))
                self.move_toward(pet,tx,ty,10)
            else:
                if self.tick>=pet.until:
                    pet.state=random.randrange(6);pet.until=self.tick+random.randint(150,350)
                    pet.target=random.uniform(area.left(),max(area.left(),area.right()-pet.width()))
                    if self.size==3 and pet.state==1:pet.target_depth=random.random()
                floor=area.top()+area.height()*(0.3+0.7*pet.depth)-pet.height() if self.size==3 else area.bottom()-pet.height()
                pet.ypos+=(floor-pet.ypos)*0.15
                if self.pair:
                    lead=self.pets[0]
                    tx=area.left()+area.width()*0.5-pet.width()+(i*pet.width()*0.65) if self.pair==1 else (area.left()+area.width()*(0.25 if (self.tick//80)%2 else 0.75) if i==0 else lead.xpos-pet.width()*0.65)
                    self.move_toward(pet,tx,floor,3 if self.pair==1 else 5)
                    if self.pair==1 and abs(pet.xpos-tx)<12:pet.row=7;pet.frame=(self.tick//5)%6
                elif pet.state==1 and (abs(pet.target-pet.xpos)>3 or abs(pet.target_depth-pet.depth)>0.025):
                    self.move_toward(pet,pet.target,floor,2)
                elif pet.state in (2,3,4,5):
                    pet.row={2:7,3:13,4:11,5:12}[pet.state];pet.frame=(self.tick//(12 if pet.state>=3 else 5))%COUNTS[pet.row]
                else:
                    pet.row=pet.frame=0
                    if not pet.next_blink:pet.next_blink=self.tick+random.randint(150,300)
                    if self.tick>=pet.next_blink:pet.blink_start=self.tick;pet.next_blink=self.tick+random.randint(150,300)
                    elapsed=self.tick-pet.blink_start
                    if 0<=elapsed<6:pet.frame=(1,2,3,3,4,5)[elapsed]
            pet.xpos=max(area.left(),min(area.right()-pet.width(),pet.xpos))
            pet.ypos=max(area.top(),min(area.bottom()-pet.height(),pet.ypos))
            pet.move(round(pet.xpos),round(pet.ypos));pet.update()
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
        if dist>3:
            step=min(speed,dist);pet.xpos+=dx/dist*step;pet.ypos+=dy/dist*step
            pet.row=1 if dx>=0 else 2;pet.frame=(self.tick//3)%8
        else:pet.row=0;pet.frame=0

    def close(self):
        self.timer.stop();self.tray.hide();self.laser.close()
        for p in self.pets:p.close()
        self.groom.close()
        self.x11.close()


def main():
    app=QApplication(sys.argv);app.setQuitOnLastWindowClosed(False)
    smoke='--smoke-test' in sys.argv
    lock=QLockFile(str(Path(os.environ.get('XDG_RUNTIME_DIR','/tmp'))/('nero-balder-'+str(os.getuid())+'.lock')))
    if not lock.tryLock(0):return 0
    cats=Companions(app,smoke)
    if smoke:
        cats.always=True;cats.selected=2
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
        cats.close();print('PASS: Linux render, all poses, sizes, play and pause');return 0
    return app.exec_()


if __name__=='__main__':
    sys.exit(main())
