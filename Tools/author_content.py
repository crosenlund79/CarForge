# Authoring helper: writes vehicles.json and factory.json, keeping the shared joint constants in one place.
# Run from the repository root: python Tools/author_content.py Assets/CarForge/Resources/CarForge
import json,sys
W="0.28,0.80,0.62,0.90,0.90,0.81,0.97,0.09"   # wide cowl/tail joint
N="0.50,0.48,0.80,0.61,1.06,0.52,1.14,0.12"   # narrow joint
AX=0.95; RA=-0.22
mods=[]
def M(slot,id,name,era,shapes,**k): mods.append(dict(id=id,name=name,slot=slot,era=era,shapes=shapes,**k))
def S(name,x=0,y=0,z=0,**k): return dict(name=name,x=x,y=y,z=z,**k)

# ---- chassis: origin at the cowl plane, y = 0 on the ground
def chassis(id,name,era,bay,joints,maxr,style,track=0.86):
    zr=-bay+RA; f=AX+0.55; r=zr-0.62
    L=f-r; c=(f+r)/2
    sh=[]
    if style=="ladder":
        sh+=[f"box frame s=0.09,0.13,{L:.2f} at=0.40,0.42,{c:.2f} b=0.02 mirror"]
        n=5; sh+=[f"box frame s=0.80,0.08,0.10 at=0,0.42,{f-0.12:.2f} rep={n},0,0,{-(L-0.24)/(n-1):.3f}"]
    elif style=="perimeter":
        mid=(-0.1-bay)/2
        sh+=[f"box frame s=0.12,0.13,{bay-0.05:.2f} at=0.70,0.36,{-bay/2:.2f} b=0.02 mirror",
             f"box frame s=0.10,0.13,1.55 at=0.42,0.42,0.75 b=0.02 mirror",
             f"box frame s=0.10,0.13,0.95 at=0.42,0.42,{-bay-0.42:.2f} b=0.02 mirror",
             f"box frame s=1.50,0.10,0.14 at=0,0.38,0 rep=2,0,0,{-bay:.2f}",
             f"box frame s=0.90,0.08,0.10 at=0,0.42,1.42 rep=2,0,0,{-(bay+2.2):.2f}"]
    else:
        sh+=[f"box frame s=1.50,0.05,{bay:.2f} at=0,0.34,{-bay/2:.2f}",
             f"box frame s=0.12,0.14,{bay:.2f} at=0.74,0.36,{-bay/2:.2f} b=0.02 mirror",
             f"box steel s=0.18,0.10,{bay:.2f} at=0,0.40,{-bay/2:.2f} b=0.03",
             f"box frame s=0.12,0.16,1.35 at=0.44,0.42,0.72 b=0.02 mirror",
             f"box frame s=0.12,0.14,0.95 at=0.46,0.42,{-bay-0.45:.2f} b=0.02 mirror",
             f"box frame s=1.0,0.12,0.10 at=0,0.42,1.38 rep=2,0,0,{-(bay+2.25):.2f}"]
    # running gear appears once the frame has been prepared
    for z in (AX,zr):
        sh+=[f"cyl steel r=0.045 l=1.44 seg=8 at=0,0.34,{z:.2f} g=fit",
             f"cyl iron r=0.13 l=0.07 seg=12 at={track-0.17:.2f},0.34,{z:.2f} mirror g=fit",
             f"box copper s=0.06,0.05,0.80 at=0.52,0.36,{z:.2f} b=0.02 mirror g=fit"]
    sh+=[f"lathe iron p=-0.12,0;-0.12,0.10;0,0.15;0.12,0.10;0.12,0 seg=10 at=0,0.34,{zr:.2f} g=fit",
         f"beam steel a=0,0.40,0.1 to=0,0.36,{zr+0.1:.2f} s=0.07 g=fit"]
    so=[S("axle.front",track,0.34,AX),S("axle.rear",track,0.34,round(zr,3))]
    for j in joints: so+=[S("cowl."+j),S("tail."+j,z=-bay)]
    M("Chassis",id,name,era,sh,bay=bay,maxRadius=maxr,sockets=so)
chassis("ch30s","Ladder frame, short","1930s",1.50,["narrow"],0.40,"ladder")
chassis("ch30l","Ladder frame, heavy","1930s",1.90,["narrow","wide"],0.42,"ladder")
chassis("ch50","Perimeter frame","1950s",1.92,["wide"],0.37,"perimeter")
chassis("ch70","Unit platform","1970s",1.70,["wide"],0.36,"platform")
chassis("ch70c","Compact platform","1970s",1.42,["wide"],0.34,"platform")

# ---- fronts: origin at the cowl plane
fend30=lambda m,hw=0.17:[f"fender {m} p=1.50,0.40;1.44,0.62;1.24,0.80;0.95,0.86;0.66,0.79;0.44,0.60;0.24,0.42;0.0,0.355 w={hw} crown=0.07 skirt=0.05 at=0.73,0,0 mirror"]
M("Front","fr30","Long hood, pontoon fenders","1930s",
  [f"loft paint st=0,{N};0.5,0.52,0.40,0.80,0.50,1.04,0.38,1.13,0.11;1.02,0.52,0.30,0.80,0.36,1.02,0.26,1.12,0.09 hood=0.12,0.98,0.30,0.52",
   "box trim s=0.02,0.18,0.03 at=0.47,0.84,0.34 rot=0,-14,0 rep=6,-0.018,0,0.09 mirror g=closed",
   "box chrome s=0.03,0.03,1.0 at=0,1.135,0.5 g=closed"]+fend30("paint2"),
  mount="cowl.narrow",engineBay=0.86,maxRadius=0.40,
  sockets=[S("grille.tall",0,0.79,1.03,w=0.56,h=0.64),S("lamp.pod",0.44,0.98,1.12),S("lamp.flush",0.73,0.80,1.33),S("engine.bay",0,0.50,0.55),S("bumper.front",0,0.44,1.58,w=1.66)])
M("Front","fr30u","Short utility nose","1930s",
  [f"loft paint st=0,{N};0.45,0.52,0.44,0.82,0.54,1.06,0.46,1.15,0.06;0.92,0.52,0.40,0.82,0.48,1.04,0.42,1.12,0.05 hood=0.12,0.86,0.36,0.52",
   "box trim s=0.02,0.05,0.60 at=0.56,0.80,0.44 rot=0,-7,0 rep=3,-0.004,0.08,0 mirror g=closed"]+
  ["prism paint2 p=1.42,0.52;1.36,0.82;0.60,0.84;0.36,0.44;0.0,0.38;0.0,0.34;0.42,0.38;0.66,0.76;1.28,0.76;1.36,0.52 w=0.34 at=0.73,0,0 mirror"] ,
  mount="cowl.narrow",engineBay=0.72,maxRadius=0.42,
  sockets=[S("grille.tall",0,0.79,0.94,w=0.80,h=0.60),S("lamp.pod",0.62,0.98,1.02),S("lamp.flush",0.72,0.66,1.40),S("engine.bay",0,0.50,0.50),S("bumper.front",0,0.44,1.48,w=1.70)])
M("Front","fr50","Rounded nose, raised fenders","1950s",
  [f"loft paint st=0,{W};0.5,0.28,0.80,0.62,0.92,0.90,0.79,1.00,0.12;1.0,0.28,0.80,0.64,0.92,0.87,0.76,1.00,0.15;1.40,0.30,0.76,0.62,0.89,0.82,0.70,0.95,0.17;1.62,0.34,0.70,0.60,0.82,0.76,0.60,0.87,0.18;1.72,0.40,0.60,0.58,0.72,0.70,0.52,0.77,0.15 arch={AX},0.40 hood=0.10,1.34,0.52,0.44",
   "loft paint st=0.05,0.70,0.09,0.80,0.11,0.92,0.09,0.94,0.05;0.8,0.66,0.13,0.78,0.16,0.93,0.13,0.97,0.08;1.5,0.60,0.15,0.74,0.18,0.90,0.14,0.94,0.09;1.74,0.60,0.12,0.74,0.15,0.86,0.12,0.89,0.08 at=0.74,0,0 mirror",
   "box chrome s=0.025,0.05,1.30 at=0.915,0.70,0.72 mirror g=closed",
   "box chrome s=0.05,0.04,0.42 at=0,1.005,1.22 rot=9,0,0 g=closed"],
  mount="cowl.wide",engineBay=1.1,maxRadius=0.37,
  sockets=[S("grille.wide",0,0.60,1.725,w=1.16,h=0.26),S("lamp.flush",0.74,0.76,1.75),S("engine.bay",0,0.50,0.68),S("bumper.front",0,0.42,1.80,w=1.80)])
M("Front","fr50b","Bullet nose","1950s",
  [f"loft paint st=0,{W};0.5,0.28,0.80,0.62,0.92,0.90,0.76,1.02,0.14;1.0,0.28,0.80,0.62,0.92,0.86,0.70,1.04,0.18;1.35,0.30,0.78,0.60,0.90,0.80,0.62,0.98,0.20;1.56,0.34,0.74,0.58,0.84,0.74,0.54,0.86,0.18;1.64,0.40,0.68,0.56,0.76,0.68,0.46,0.74,0.14 arch={AX},0.40 hood=0.10,1.28,0.46,0.44",
   "lathe chrome p=0,0.17;0.05,0.18;0.16,0.12;0.24,0.0 seg=14 rot=0,-90,0 at=0,0.72,1.62 g=closed",
   "box chrome s=0.025,0.04,1.1 at=0.915,0.62,0.55 mirror g=closed"],
  mount="cowl.wide",engineBay=1.0,maxRadius=0.38,
  sockets=[S("grille.wide",0,0.52,1.64,w=1.24,h=0.20),S("lamp.flush",0.66,0.74,1.60),S("engine.bay",0,0.50,0.66),S("bumper.front",0,0.40,1.74,w=1.74)])
M("Front","fr70","Straight-edge nose","1970s",
  [f"loft paint hard st=0,{W};0.7,0.28,0.82,0.58,0.90,0.86,0.82,0.93,0.05;1.25,0.28,0.82,0.56,0.90,0.81,0.81,0.88,0.05;1.58,0.32,0.80,0.54,0.88,0.77,0.80,0.83,0.04;1.62,0.34,0.78,0.54,0.86,0.75,0.78,0.80,0.04 arch={AX},0.39 hood=0.08,1.40,0.62,0.40",
   "box trim s=0.02,0.035,1.45 at=0.905,0.56,0.76 mirror g=closed",
   "box amber s=0.02,0.06,0.12 at=0.895,0.66,1.48 mirror g=closed"],
  mount="cowl.wide",engineBay=1.0,maxRadius=0.36,
  sockets=[S("grille.wide",0,0.64,1.63,w=1.00,h=0.20),S("lamp.flush",0.66,0.64,1.64),S("engine.bay",0,0.42,0.64),S("bumper.front",0,0.42,1.70,w=1.80)])
M("Front","fr70s","Low wedge nose","1970s",
  [f"loft paint st=0,{W};0.5,0.28,0.82,0.56,0.91,0.84,0.80,0.94,0.05;1.0,0.27,0.82,0.54,0.91,0.76,0.80,0.86,0.05;1.45,0.28,0.80,0.50,0.88,0.66,0.78,0.73,0.05;1.70,0.32,0.74,0.48,0.82,0.58,0.74,0.62,0.04 arch={AX},0.38 hood=0.08,1.10,0.56,0.40",
   "box trim s=0.34,0.05,0.30 at=0,0.965,0.42 rot=6,0,0 b=0.02 g=closed",
   "box amber s=0.02,0.05,0.12 at=0.88,0.56,1.46 mirror g=closed"],
  mount="cowl.wide",engineBay=0.92,maxRadius=0.35,
  sockets=[S("grille.wide",0,0.47,1.71,w=1.04,h=0.15,tilt=-6),S("lamp.flush",0.58,0.60,1.66),S("engine.bay",0,0.42,0.60),S("bumper.front",0,0.36,1.78,w=1.70)])

# ---- cabins: z is normalised, 0 at the cowl and -1 at the tail plane, stretched to the chassis bay
nb=lambda hw,y1=1.08:[f"loft paint st=0,{N};-0.3,0.46,0.52,0.80,{hw},1.05,{hw-0.05:.2f},{y1},0.08;-0.7,0.46,0.52,0.80,{hw},1.05,{hw-0.05:.2f},{y1},0.08;-1,{N}",
   "box paint2 s=0.30,0.05,1.0 at=0.73,0.36,-0.5 b=0.01 mirror"]
M("Cabin","cb30","Tall sedan cabin","1930s",nb(0.70)+[
   "cabin glass frame=paint belt=1.08 roof=1.70 zf=-0.03 zfr=-0.09 zrr=-0.92 zr=-0.99 hwb=0.68 hwr=0.58 dome=0.08 pil=0.09 posts=-0.48",
   "box trim s=0.02,0.56,0.012 at=0.705,0.78,-0.47 mirror","box chrome s=0.03,0.03,0.05 at=0.715,0.96,-0.40 mirror"],
  mount="cowl.narrow",bayMin=1.4,bayMax=2.0)
M("Cabin","cb30c","Business coupe cabin","1930s",nb(0.67)+[
   "cabin glass frame=paint belt=1.07 roof=1.58 zf=-0.03 zfr=-0.13 zrr=-0.60 zr=-0.72 hwb=0.65 hwr=0.55 dome=0.07 pil=0.10",
   "loft paint st=-0.70,0.9,0.5,1.0,0.62,1.06,0.54,1.14,0.1;-1.0,0.9,0.46,1.0,0.58,1.06,0.50,1.14,0.12",
   "box trim s=0.02,0.54,0.012 at=0.675,0.78,-0.62 mirror","box chrome s=0.03,0.03,0.05 at=0.685,0.95,-0.54 mirror"],
  mount="cowl.narrow",bayMin=1.4,bayMax=1.7)
M("Cabin","cb30o","Open roadster tub","1930s",[
   f"loft paint st=0,{N};-0.3,0.46,0.52,0.80,0.68,1.02,0.62,1.06,0.07;-0.7,0.46,0.52,0.80,0.68,1.02,0.62,1.06,0.07;-1,{N} cut=-0.78,-0.16,0.56,0.66 bed=leather",
   "box paint2 s=0.30,0.05,1.0 at=0.73,0.36,-0.5 b=0.01 mirror",
   "box leather s=1.06,0.20,0.26 at=0,0.76,-0.52 b=0.05","box leather s=1.06,0.42,0.09 at=0,0.96,-0.70 b=0.04 rot=-8,0,0",
   "prism glass p=-0.06,1.10;-0.12,1.44;-0.135,1.44;-0.075,1.10 w=1.02","beam chrome a=-0.52,1.45,-0.127 to=0.52,1.45,-0.127 s=0.03","beam chrome a=0.52,1.08,-0.06 to=0.52,1.46,-0.127 s=0.03 mirror",
   "lathe trim p=-0.015,0.15;0.015,0.15;0.015,0.18;-0.015,0.18;-0.015,0.15 seg=12 rot=0,65,0 at=-0.27,1.08,-0.32"],
  mount="cowl.narrow",bayMin=1.4,bayMax=1.7)
wb=lambda y=0.60:[f"loft paint st=0,{W};-0.5,0.28,0.80,{y},0.91,0.90,0.82,0.96,0.08;-1,{W}"]
M("Cabin","cb50","Curved sedan cabin","1950s",wb(0.62)+[
   "cabin glass frame=paint2 belt=0.95 roof=1.46 zf=-0.01 zfr=-0.20 zrr=-0.80 zr=-1.02 hwb=0.80 hwr=0.62 dome=0.08 pil=0.07 posts=-0.52",
   "box chrome s=0.025,0.05,1.0 at=0.915,0.70,-0.5 mirror","box trim s=0.02,0.50,0.012 at=0.905,0.64,-0.52 mirror","box chrome s=0.03,0.035,0.07 at=0.915,0.82,-0.44 mirror"],
  mount="cowl.wide",provides=["roof.high"],bayMin=1.65,bayMax=2.05)
M("Cabin","cb50h","Pillarless hardtop","1950s",wb(0.62)+[
   "cabin glass frame=paint2 belt=0.95 roof=1.38 zf=-0.01 zfr=-0.24 zrr=-0.70 zr=-0.98 hwb=0.80 hwr=0.60 dome=0.07 pil=0.055",
   "box chrome s=0.02,0.03,0.96 at=0.80,0.96,-0.5 mirror","box chrome s=0.025,0.05,1.0 at=0.915,0.70,-0.5 mirror","box trim s=0.02,0.50,0.012 at=0.905,0.64,-0.70 mirror"],
  mount="cowl.wide",bayMin=1.65,bayMax=2.05)
M("Cabin","cb70","Square sedan cabin","1970s",wb(0.58)+[
   "cabin glass frame=paint belt=0.95 roof=1.40 zf=-0.01 zfr=-0.25 zrr=-0.82 zr=-1.0 hwb=0.81 hwr=0.66 dome=0.035 pil=0.06 posts=-0.54",
   "box trim s=0.02,0.035,1.0 at=0.905,0.56,-0.5 mirror","box trim s=0.02,0.54,0.012 at=0.90,0.62,-0.54 mirror","box chrome s=0.03,0.03,0.07 at=0.91,0.82,-0.46 mirror",
   "box trim s=0.14,0.10,0.05 at=0.90,1.02,-0.10 b=0.02 mirror"],
  mount="cowl.wide",provides=["roof.high"],bayMin=1.35,bayMax=1.95)
M("Cabin","cb70c","Fastback coupe cabin","1970s",wb(0.58)+[
   "cabin glass frame=paint belt=0.95 roof=1.30 zf=-0.01 zfr=-0.32 zrr=-0.64 zr=-1.06 hwb=0.81 hwr=0.62 dome=0.04 pil=0.07",
   "prism paint p=-0.60,0.93;-0.62,1.30;-0.70,1.27;-1.04,0.97;-1.0,0.93 w=0.03 at=0.735,0,0 rot=0,0,0 mirror",
   "box trim s=0.02,0.54,0.012 at=0.90,0.62,-0.66 mirror","box trim s=0.14,0.10,0.05 at=0.90,1.02,-0.12 b=0.02 mirror","box paint2 s=0.02,0.10,1.0 at=0.905,0.44,-0.5 mirror"],
  mount="cowl.wide",bayMin=1.35,bayMax=1.95)

# ---- rears: origin at the tail plane, axle at z = RA
rf=["fender paint2 p=0.34,0.36;0.20,0.52;0.06,0.76;-0.22,0.87;-0.50,0.78;-0.68,0.58;-0.76,0.40 w=0.17 crown=0.07 skirt=0.05 at=0.73,0,0 mirror"]
M("Rear","rr30","Rounded tail, spare wheel","1930s",
  [f"loft paint st=0,{N};-0.3,0.50,0.48,0.78,0.60,0.98,0.48,1.09,0.14;-0.58,0.52,0.42,0.74,0.52,0.86,0.38,0.97,0.15;-0.76,0.56,0.32,0.70,0.38,0.76,0.24,0.80,0.10",
   "lathe rubber p=-0.08,0.18;-0.08,0.30;0,0.33;0.08,0.30;0.08,0.18 seg=18 rot=20,90,0 at=0,0.78,-0.80","lathe chrome p=0,0;0.04,0.10;0.07,0.18;0.05,0.19 seg=14 rot=0,90,0 at=0,0.80,-0.84",
   "cyl tail r=0.05 l=0.06 seg=8 rot=0,90,0 at=0.62,0.74,-0.72 mirror"]+rf,
  mount="tail.narrow",maxRadius=0.42,sockets=[S("bumper.rear",0,0.44,-0.96,w=1.60,back=True)])
M("Rear","rr30p","Stake pickup bed","1930s",
  ["box wood s=1.36,0.06,1.10 at=0,0.72,-0.60","box paint s=0.05,0.34,1.10 at=0.68,0.90,-0.60 b=0.01 mirror","box paint s=1.36,0.34,0.05 at=0,0.90,-0.06 rep=2,0,0,-1.07",
   "box paint s=0.07,0.40,0.06 at=0.70,0.90,-0.10 rep=4,0,0,-0.34 mirror","box dark s=0.8,0.12,1.1 at=0,0.60,-0.58",f"loft paint st=0.0,{N};-0.05,0.52,0.48,0.80,0.60,1.04,0.52,1.12,0.10",
   "cyl tail r=0.05 l=0.06 seg=8 rot=0,90,0 at=0.60,0.62,-1.15 mirror"]+rf,
  mount="tail.narrow",maxRadius=0.42,sockets=[S("bumper.rear",0,0.44,-1.22,w=1.50,back=True)])
fin="prism paint p=0.0,0.90;-0.6,1.00;-1.28,1.16;-1.40,1.10;-1.34,0.78;-0.4,0.84 w=0.07 at=0.82,0,0 mirror"
M("Rear","rr50","Finned tail","1950s",
  [f"loft paint st=0,{W};-0.5,0.29,0.80,0.62,0.92,0.89,0.81,0.96,0.09;-1.0,0.31,0.78,0.62,0.90,0.84,0.76,0.90,0.10;-1.30,0.36,0.74,0.60,0.85,0.78,0.70,0.82,0.09;-1.38,0.42,0.68,0.60,0.80,0.74,0.66,0.77,0.07 arch={RA},0.39",
   fin,"box chrome s=0.025,0.05,1.16 at=0.90,0.70,-0.62 rot=0,2,0 mirror","cyl tail r=0.075,0.05 l=0.12 seg=10 rot=0,90,0 at=0.80,0.76,-1.40 mirror","cyl chrome r=0.095 l=0.06 seg=10 rot=0,90,0 at=0.80,0.76,-1.36 mirror",
   "box chrome s=0.30,0.04,0.04 at=0,0.72,-1.40"],
  mount="tail.wide",maxRadius=0.37,sockets=[S("bumper.rear",0,0.44,-1.46,w=1.74,back=True)])
M("Rear","rr50r","Round trunk","1950s",
  [f"loft paint st=0,{W};-0.4,0.29,0.80,0.62,0.92,0.88,0.76,1.00,0.13;-0.85,0.31,0.78,0.60,0.88,0.80,0.66,0.94,0.18;-1.12,0.36,0.70,0.58,0.80,0.72,0.54,0.80,0.18;-1.22,0.42,0.60,0.56,0.68,0.66,0.46,0.70,0.14 arch={RA},0.39",
   "lathe tail p=0,0.07;0.05,0.05;0.07,0 seg=10 rot=0,90,0 at=0.66,0.66,-1.16 mirror","box chrome s=0.24,0.04,0.05 at=0,0.78,-1.13"],
  mount="tail.wide",maxRadius=0.38,sockets=[S("bumper.rear",0,0.42,-1.30,w=1.66,back=True)])
M("Rear","rr70","Notchback trunk","1970s",
  [f"loft paint hard st=0,{W};-0.5,0.28,0.82,0.58,0.90,0.88,0.82,0.94,0.05;-1.05,0.32,0.80,0.56,0.88,0.84,0.81,0.88,0.04;-1.14,0.36,0.78,0.56,0.86,0.81,0.80,0.84,0.04 arch={RA},0.38",
   "box tail s=0.40,0.13,0.04 at=0.58,0.68,-1.15 mirror","box amber s=0.10,0.13,0.05 at=0.79,0.68,-1.145 mirror","box white s=0.34,0.11,0.03 at=0,0.66,-1.15","box trim s=0.02,0.035,0.95 at=0.895,0.56,-0.60 mirror"],
  mount="tail.wide",maxRadius=0.36,sockets=[S("bumper.rear",0,0.44,-1.22,w=1.76,back=True)])
M("Rear","rr70h","Short hatch tail","1970s",
  [f"loft paint hard st=0,{W};-0.34,0.28,0.82,0.58,0.90,0.88,0.81,0.93,0.05;-0.70,0.32,0.80,0.56,0.87,0.82,0.79,0.86,0.04;-0.76,0.36,0.78,0.56,0.85,0.80,0.78,0.82,0.04 arch={RA},0.37",
   "box trim s=1.44,0.05,0.16 at=0,0.90,-0.70 rot=-8,0,0 b=0.02","box tail s=0.26,0.16,0.04 at=0.62,0.66,-0.77 mirror","box trim s=0.90,0.16,0.03 at=0,0.66,-0.765","box white s=0.32,0.10,0.03 at=0,0.66,-0.785"],
  mount="tail.wide",maxRadius=0.35,sockets=[S("bumper.rear",0,0.42,-0.84,w=1.72,back=True)])
M("Rear","rr70w","Wagon load bay","1970s",
  [f"loft paint hard st=0,{W};-0.6,0.28,0.82,0.58,0.90,0.90,0.82,0.95,0.05;-1.10,0.34,0.80,0.56,0.88,0.90,0.82,0.94,0.04 arch={RA},0.38",
   "cabin glass frame=paint belt=0.95 roof=1.42 zf=0.40 zfr=0.42 zrr=-0.96 zr=-1.08 hwb=0.81 hwr=0.67 dome=0.035 pil=0.09 posts=-0.10",
   "box steel s=0.04,0.04,1.2 at=0.52,1.50,-0.25 mirror","box tail s=0.10,0.30,0.04 at=0.80,0.74,-1.11 mirror","box white s=0.34,0.11,0.03 at=0,0.62,-1.11","box wood s=0.02,0.20,0.95 at=0.895,0.70,-0.60 mirror"],
  mount="tail.wide",requires=["roof.high"],maxRadius=0.36,sockets=[S("bumper.rear",0,0.44,-1.18,w=1.76,back=True)])
M("Rear","rr50p","Fleetside pickup bed","1950s",
  [f"loft paint hard st=0,{W};-0.10,0.30,0.80,0.62,0.90,0.94,0.84,0.95,0.03;-1.34,0.32,0.80,0.62,0.90,0.94,0.84,0.95,0.03;-1.40,0.34,0.78,0.62,0.88,0.92,0.82,0.93,0.03 arch={RA},0.40 cut=-1.32,-0.10,0.76,0.56 bed=wood",
   "box steel s=0.03,0.02,1.18 at=-0.52,0.57,-0.71 rep=5,0.26,0,0","box tail s=0.08,0.20,0.04 at=0.80,0.72,-1.41 mirror","box paint2 s=0.70,0.12,0.02 at=0,0.72,-1.41"],
  mount="tail.wide",maxRadius=0.42,sockets=[S("bumper.rear",0,0.42,-1.48,w=1.70,back=True)])

# ---- engines: origin at the bay socket
eng=lambda l:[f"box iron s=0.30,0.34,{l} at=0,0.04,0 b=0.03",f"box steel s=0.20,0.10,{l-0.06:.2f} at=0,0.26,0 b=0.03",f"cyl trim r=0.15 l=0.03 seg=10 rot=0,90,0 at=0,0.08,{l/2+0.04:.2f}",f"box iron s=0.24,0.22,0.26 at=0,-0.04,{-l/2-0.10:.2f} b=0.05"]
M("Engine","en4","Inline four","1930s",eng(0.56)+["cyl copper r=0.03 l=0.05 seg=6 at=0.17,0.20,-0.18 rep=4,0,0,0.12","cyl trim r=0.10 l=0.10 seg=10 rot=0,0,90 at=-0.12,0.33,0.05","beam copper a=0.22,0.16,-0.2 to=0.22,0.16,0.2 s=0.07"],mount="engine.bay",length=0.6)
M("Engine","en6","Inline six","1950s",eng(0.78)+["cyl copper r=0.03 l=0.05 seg=6 at=0.17,0.20,-0.30 rep=6,0,0,0.12","cyl machine2 r=0.13 l=0.10 seg=12 rot=0,0,90 at=-0.10,0.34,0.02","beam copper a=0.22,0.16,-0.32 to=0.22,0.16,0.32 s=0.07"],mount="engine.bay",length=0.8)
M("Engine","en8","V8","1970s",[ "box iron s=0.34,0.30,0.70 at=0,0,0 b=0.04","box machine2 s=0.20,0.12,0.66 at=0.22,0.22,0 rot=0,0,-42 b=0.03 mirror","cyl chrome r=0.20 l=0.09 seg=14 rot=0,0,90 at=0,0.36,0.04","box steel s=0.20,0.12,0.40 at=0,0.28,0.04 b=0.03","cyl trim r=0.17 l=0.03 seg=10 rot=0,90,0 at=0,0.08,0.40","beam copper a=0.36,0.06,-0.28 to=0.36,0.06,0.28 s=0.07 mirror"],mount="engine.bay",length=0.9)

# ---- grilles: unit-sized, scaled to the opening
M("Grille","gr30s","Shield radiator","1930s",["prism chrome p=0,-0.5;0.05,-0.5;0.05,0.52;0,0.52 w=1.0","prism trim p=0.05,-0.42;0.07,-0.42;0.07,0.42;0.05,0.42 w=0.76","box chrome s=0.05,0.84,0.04 at=-0.30,0,0.08 rep=5,0.15,0,0","box chrome s=0.12,0.10,0.08 at=0,0.56,0.03 b=0.03"],mount="grille.tall",fit=True)
M("Grille","gr30w","Waterfall","1930s",["box paint s=0.96,1.0,0.06 at=0,0,0.02 b=0.03","box chrome s=0.07,0.94,0.05 at=-0.24,0,0.07 rep=4,0.16,0,0 rot=-4,0,0","box chrome s=0.86,0.05,0.05 at=0,0.46,0.07"],mount="grille.tall",fit=True)
M("Grille","gr50t","Chrome teeth","1950s",["box dark s=0.98,0.94,0.04","box chrome s=1.04,0.20,0.10 at=0,0.46,0.03 b=0.02","box chrome s=1.04,0.20,0.10 at=0,-0.46,0.03 b=0.02","box chrome s=0.055,0.80,0.10 at=-0.42,0,0.03 rep=8,0.12,0,0 b=0.015"],mount="grille.wide",fit=True)
M("Grille","gr50e","Egg-crate","1950s",["box dark s=0.98,0.94,0.04","box chrome s=1.0,0.10,0.06 at=0,-0.44,0.02 rep=4,0,0.29,0","box chrome s=0.025,0.94,0.05 at=-0.45,0,0.02 rep=10,0.10,0,0"],mount="grille.wide",fit=True)
M("Grille","gr70b","Black slats","1970s",["box trim s=1.0,1.0,0.03","box steel s=0.96,0.09,0.04 at=0,-0.34,0.01 rep=4,0,0.23,0","box chrome s=1.02,0.08,0.05 at=0,0.50,0.01","box chrome s=0.09,0.44,0.05 at=0,0,0.02"],mount="grille.wide",fit=True)
M("Grille","gr70t","Twin panel","1970s",["box trim s=0.44,0.96,0.04 at=0.27,0,0 mirror","box chrome s=0.44,0.12,0.05 at=0.27,-0.45,0.01 rep=2,0,0.9,0 mirror","box chrome s=0.025,0.90,0.05 at=0.12,0,0.01 rep=4,0.10,0,0 mirror","box paint s=0.10,1.0,0.05"],mount="grille.wide",fit=True)

# ---- lamps
rl=lambda r,x=0,y=0:[f"lathe chrome p=-0.05,{r+0.02:.3f};0.02,{r+0.025:.3f};0.03,{r:.3f} seg=14 rot=0,-90,0 at={x},{y},0",f"lathe lens p=0.015,{r:.3f};0.035,{r*0.7:.3f};0.045,0 seg=14 rot=0,-90,0 at={x},{y},0"]
M("Lamps","lp30","Free-standing pods","1930s",["lathe chrome p=-0.20,0;-0.16,0.06;-0.06,0.11;0,0.125;0.02,0.12 seg=14 rot=0,-90,0","lathe lens p=0.01,0.11;0.035,0.07;0.045,0 seg=14 rot=0,-90,0","beam chrome a=0,-0.10,-0.06 to=0,-0.30,-0.06 s=0.04"],mount="lamp.pod")
M("Lamps","lp50","Single round","1950s",rl(0.10),mount="lamp.flush")
M("Lamps","lp60","Twin round","1950s",rl(0.075,-0.085)+rl(0.075,0.085),mount="lamp.flush")
M("Lamps","lp70","Rectangular","1970s",["box chrome s=0.31,0.18,0.05 at=0,0,-0.01 b=0.01","box lens s=0.27,0.14,0.05 at=0,0,0.005"],mount="lamp.flush")

# ---- bumpers: unit width
M("Bumper","bp30","Spring bar","1930s",["box chrome s=1.0,0.06,0.04 at=0,0.04,0.02 b=0.01","box chrome s=1.0,0.05,0.04 at=0,-0.05,0.02 b=0.01","box frame s=0.03,0.05,0.24 at=0.24,0,-0.10 mirror"],mount="bumper.front",fit=True)
M("Bumper","bp50","Chrome with overriders","1950s",["loft chrome st=-0.5,-0.07,0.03,0,0.05,0.05,0.04,0.06,0.02;-0.2,-0.08,0.04,0,0.06,0.06,0.05,0.07,0.02;0.2,-0.08,0.04,0,0.06,0.06,0.05,0.07,0.02;0.5,-0.07,0.03,0,0.05,0.05,0.04,0.06,0.02 rot=0,90,0","box chrome s=0.05,0.22,0.12 at=0.22,0.03,0.05 b=0.02 mirror","box chrome s=0.05,0.12,0.22 at=0.485,0,-0.12 b=0.01 mirror"],mount="bumper.front",fit=True)
M("Bumper","bp70","Slim blade, rubber strip","1970s",["box chrome s=1.0,0.11,0.07 at=0,0,0 b=0.01","box trim s=1.005,0.045,0.03 at=0,0,0.035","box chrome s=0.03,0.11,0.20 at=0.485,0,-0.10 mirror"],mount="bumper.front",fit=True)
M("Bumper","bp70r","Impact bumper","1970s",["box trim s=1.0,0.18,0.13 at=0,-0.01,0 b=0.03","box trim s=0.03,0.18,0.24 at=0.485,-0.01,-0.12 mirror","box amber s=0.08,0.05,0.02 at=0.36,0,0.065 mirror"],mount="bumper.front",fit=True)

# ---- wheels: hub at origin, outer face at x = 0
def tyre(r,w=0.19,rim=0.68,m="rubber"): return [f"lathe rubber p={-w},{r*0.6:.3f};{-w},{r*0.92:.3f};{-w+0.03:.3f},{r};-0.03,{r};0,{r*0.92:.3f};0,{r*rim:.3f};-0.04,{r*rim-0.01:.3f} seg=24"]
back=lambda r:[f"lathe dark p=-0.10,0;-0.10,{r*0.7:.3f} seg=16"]
M("Wheels","wh30w","Wire wheel","1930s",tyre(0.37,0.14,0.70)+back(0.37)+["box white s=0.02,0.25,0.016 at=-0.03,0.13,0 spin=12","lathe chrome p=-0.03,0.07;0.02,0.05;0.035,0 seg=10","lathe white p=-0.04,0.255;-0.005,0.255;-0.005,0.23;-0.04,0.23 seg=20"],mount="axle.front",radius=0.37)
M("Wheels","wh30s","Artillery wheel","1930s",tyre(0.39,0.17,0.66)+back(0.39)+["box wpaint s=0.04,0.24,0.05 at=-0.03,0.13,0 spin=8","lathe wpaint p=-0.03,0.09;0.01,0.08;0.02,0 seg=10","lathe wpaint p=-0.04,0.255;-0.005,0.25;-0.005,0.215;-0.04,0.21 seg=20"],mount="axle.front",radius=0.39)
M("Wheels","wh50w","Whitewall, full cap","1950s",tyre(0.35,0.19,0.82)+["lathe white p=-0.002,0.27;0.004,0.265;0.004,0.215;-0.01,0.21 seg=24","lathe chrome p=-0.02,0.205;0.012,0.18;0.0,0.12;0.03,0.08;0.045,0 seg=20"],mount="axle.front",radius=0.35)
M("Wheels","wh50d","Steel wheel, small cap","1950s",tyre(0.36,0.19,0.66)+["lathe wpaint2 p=-0.03,0.24;0,0.22;-0.03,0.16;-0.01,0.10 seg=20","lathe chrome p=-0.01,0.10;0.03,0.08;0.04,0 seg=14"],mount="axle.front",radius=0.36)
M("Wheels","wh70r","Slotted rally wheel","1970s",tyre(0.33,0.21,0.66)+["lathe steel p=-0.02,0.225;0.0,0.21;-0.03,0.17;0.0,0.10;0.015,0.05;0.02,0 seg=20","box dark s=0.02,0.05,0.06 at=0.0,0.155,0 spin=8","lathe chrome p=-0.01,0.232;0.004,0.228;0.004,0.205 seg=24"],mount="axle.front",radius=0.33)
M("Wheels","wh70a","Five-spoke alloy","1970s",tyre(0.32,0.22,0.70)+back(0.32)+["box chrome s=0.05,0.19,0.075 at=-0.02,0.12,0 b=0.015 spin=5","lathe chrome p=-0.06,0.225;0.0,0.225;0.0,0.20;-0.06,0.19 seg=24","lathe trim p=0,0.05;0.015,0.045;0.02,0 seg=10"],mount="axle.front",radius=0.32)

paints=[("claret","Claret","8E2430"),("signal","Signal red","C93A2B"),("tangerine","Tangerine","E0762A"),("mustard","Mustard","D9A32E"),("cream","Ivory","EADFC2"),("mint","Mint","9CCDB4"),("racing","Forest green","2F5E43"),("olive","Olive drab","77793F"),("teal","Lagoon","2E8C8C"),("sky","Powder blue","86B3CF"),("cobalt","Cobalt","2C55A0"),("midnight","Midnight","2A3354"),("plum","Plum","63365E"),("brown","Tobacco","7A4B2C"),("silver","Silver grey","A7AEB6"),("black","Black","2C2C34")]
def P(name,era,paint,paint2,mods): return dict(name=name,era=era,paint=paint,paint2=paint2,modules=mods.split())
presets=[
 P("Alder Eight","1930s","claret","black","ch30s fr30 cb30 rr30 en6 gr30s lp30 bp30 wh30w"),
 P("Halcyon Star","1950s","teal","cream","ch50 fr50 cb50 rr50 en6 gr50t lp50 bp50 wh50w"),
 P("Corsa 1700","1970s","tangerine","black","ch70 fr70 cb70 rr70 en4 gr70b lp70 bp70 wh70r"),
 P("Drover Pickup","1930s","racing","black","ch30l fr30u cb30c rr30p en4 gr30w lp30 bp30 wh30s"),
 P("Vela Fastback","1970s","mustard","black","ch70c fr70s cb70c rr70h en4 gr70t lp60 bp70r wh70a"),
 P("Harbour Wagon","1970s","sky","cream","ch70 fr70 cb70 rr70w en6 gr70t lp60 bp70 wh70r")]
presets[3]["modules"][2]="cb30"
out=sys.argv[1]
json.dump(dict(version=1,modules=mods,paints=[dict(id=a,name=b,hex=c) for a,b,c in paints],presets=presets),open(out+"/vehicles.json","w",newline="\n"),indent=1)

# ================= factory: flow along +Z, belt centre x = 0, footprint 6 x 6 m
def mod(id,x=0,y=0,z=0,yaw=0,sz=1): return dict(id=id,x=x,y=y,z=z,yaw=yaw,sz=sz)
def part(shapes,motion="",amp=0,phase=0,p=(0,0,0),modules=[]): return dict(motion=motion,amp=amp,phase=phase,px=p[0],py=p[1],pz=p[2],shapes=shapes,modules=modules)
def spot(prop,x,z,turn=0): return dict(prop=prop,x=x,z=z,turn=turn)
pad=lambda c="hazard":[f"box {c} s=0.10,0.015,5.7 at=2.80,0.01,0 mirror",f"box {c} s=1.4,0.015,0.10 at=2.10,0.01,2.80 mirror",f"box {c} s=1.4,0.015,0.10 at=2.10,0.01,-2.80 mirror"]
def pallet(x,z,w,d,y=0): return [f"box wood s={w},0.04,{d} at={x},{y+0.12:.2f},{z}",f"box wood s=0.10,0.10,{d} at={x-w/2+0.05:.2f},{y+0.05:.2f},{z} rep=3,{w/2-0.05:.3f},0,0"]
def crate(x,y,z,w,h,d,turn=0): return [f"box crate s={w},{h},{d} at={x},{y+h/2:.3f},{z} rot=0,{turn},0 b=0.02",f"box wood s={w+0.03:.2f},0.07,{d+0.03:.2f} at={x},{y+h*0.18:.3f},{z} rot=0,{turn},0 rep=2,0,{h*0.62:.3f},0"]
def carton(x,y,z,w,h,d,turn=0): return [f"box carton s={w},{h},{d} at={x},{y+h/2:.3f},{z} rot=0,{turn},0",f"box white s=0.07,{h+0.01:.2f},{d+0.01:.2f} at={x},{y+h/2:.3f},{z} rot=0,{turn},0"]
def drum(x,z,c,y=0): return [f"cyl {c} r=0.28 l=0.86 seg=14 rot=0,0,90 at={x},{y+0.43:.2f},{z}",f"cyl trim r=0.295 l=0.04 seg=14 rot=0,0,90 at={x},{y+0.28:.2f},{z} rep=2,0,0.30,0",f"cyl steel r=0.24 l=0.03 seg=14 rot=0,0,90 at={x},{y+0.87:.2f},{z}"]
def bottle(x,z,c): return [f"cyl {c} r=0.14 l=1.15 seg=10 rot=0,0,90 at={x},0.62,{z}",f"cyl steel r=0.06 l=0.16 seg=8 rot=0,0,90 at={x},1.27,{z}"]
st=[]
def T(id,name,tip,i,o,sec,parts,crew,nearby): st.append(dict(id=id,name=name,tip=tip,input=i,output=o,seconds=sec,parts=parts,crew=crew,nearby=nearby))
T("prep","Chassis preparation","Welds the frame and fits axles and springs","","Chassis",11,[
  part(pad()+["box machine s=0.5,0.9,0.5 at=1.55,0.45,1.9 b=0.05 mirror","box machine s=0.5,0.9,0.5 at=1.55,0.45,-1.9 b=0.05 mirror","box steel s=0.5,0.12,0.2 at=1.15,0.80,1.9 mirror","box steel s=0.5,0.12,0.2 at=1.15,0.80,-1.9 mirror",
    "box frame s=0.08,1.1,0.08 at=2.35,0.55,-1.6 rep=2,0,0,1.7","box frame s=0.7,0.06,0.06 at=2.35,0.45,-1.6 rep=2,0,0,1.7","box frame s=0.7,0.06,0.06 at=2.35,0.95,-1.6 rep=2,0,0,1.7",
    "box steel s=0.09,0.10,2.5 at=2.12,0.54,-0.75 rep=4,0.15,0,0","box steel s=0.09,0.10,2.5 at=2.15,1.04,-0.75 rep=3,0.18,0,0"]
    +bottle(-2.5,-1.5,"green")+bottle(-2.18,-1.5,"machine2")+["box cap s=0.5,0.62,0.42 at=-2.4,0.36,-0.75 b=0.03","box trim s=0.42,0.05,0.44 at=-2.4,0.50,-0.75"])],
  [-1.42,-0.7,1.42,-0.5,-1.42,-1.35],
  [spot("frames",-4.1,0,0),spot("cylinders",4,-1.6,3),spot("cabinet",4,0.2,3),spot("trolley",4,1.9,0)])
gantry=lambda h,z=2.2,m="hazard":[f"box {m} s=0.22,{h},0.22 at=2.45,{h/2},{z} b=0.03 mirror",f"box {m} s=0.22,{h},0.22 at=2.45,{h/2},{-z} b=0.03 mirror",f"box {m} s=0.24,0.30,{2*z+0.4} at=2.45,{h},0 b=0.03 mirror","box trim s=0.5,0.08,0.5 at=2.45,0.04,%s mirror"%z,"box trim s=0.5,0.08,0.5 at=2.45,0.04,%s mirror"%(-z)]
T("body","Body installation","Lowers front, cabin and rear sections onto the frame","Chassis","Body",17,[
  part(pad()+gantry(3.7)+["box primer s=0.05,0.7,1.5 at=-2.15,0.50,-0.2 rot=0,0,12 rep=3,-0.14,0,0","box frame s=0.7,0.08,1.7 at=-2.25,0.10,-0.2",
    "box hazard s=5.0,0.28,0.24 at=0,3.78,0.35 b=0.03","box hazard s=5.0,0.28,0.24 at=0,3.78,-0.35 b=0.03","box machine s=0.8,0.30,1.0 at=0,4.02,0 b=0.06"]
    +crate(2.35,0,0.55,0.6,0.5,0.7)+["box cap s=0.5,0.8,0.8 at=2.4,0.42,-0.7 b=0.03","box trim s=0.52,0.03,0.7 at=2.4,0.30,-0.7 rep=3,0,0.2,0"])],
  [-1.42,-0.3,1.42,-0.5,-1.42,0.7],
  [spot("bodystand",-4.2,0,0),spot("rearstand",4.2,-1.1,0),spot("cartons",4,1.8,0)])
T("power","Powertrain installation","Lifts engine and gearbox from the stand into the open bay","Body","Powertrain",14,[
  part(pad()+["box machine s=0.7,0.30,0.8 at=2.4,0.15,1.15 b=0.05","box machine s=0.28,3.7,0.28 at=2.4,1.85,1.15 b=0.04","beam machine a=2.55,3.0,1.15 to=-2.6,3.0,1.15 s=0.20,0.24","beam machine a=2.4,2.2,1.15 to=1.5,2.95,1.15 s=0.12","beam trim a=2.4,3.65,1.15 to=-1.3,3.10,1.15 s=0.06",
    "box hazard s=0.12,0.28,0.24 at=-2.62,3.0,1.15",
    "box frame s=0.64,0.07,1.0 at=-2.15,0.50,1.15","box frame s=0.07,0.46,0.07 at=-2.42,0.27,0.72 rep=2,0.54,0,0","box frame s=0.07,0.46,0.07 at=-2.42,0.27,1.58 rep=2,0.54,0,0","box hazard s=0.60,0.10,0.10 at=-2.15,0.57,0.90 rep=2,0,0,0.5"]
    +pallet(-2.25,-1.25,1.0,2.4)+crate(2.35,0,-1.7,0.8,0.7,0.8)+crate(2.35,0.7,-1.75,0.5,0.4,0.5,14)+["box cap s=0.5,0.9,0.7 at=2.4,0.47,-0.5 b=0.03","box trim s=0.52,0.03,0.6 at=2.4,0.34,-0.5 rep=3,0,0.2,0"],
    modules=[mod("en6",-2.25,0.34,-2.05,90),mod("en8",-2.25,0.34,-1.25,90),mod("en4",-2.25,0.34,-0.45,90)])],
  [-1.42,-0.3,1.42,-0.6,-1.42,-1.3],
  [spot("enginepallet",-4,-0.9,0),spot("enginetrolley",-4,1.6,0),spot("drums",4,-1.4,0),spot("crates",4,1.2,0)])
rackw=["wh50w","wh70r","wh30w","wh70a","wh50d","wh50w","wh70r","wh30s"]
T("wheel","Wheel installation","Presses on and bolts a matched set of wheels","Powertrain","Wheels",9,[
  part(pad()+["box frame s=0.07,1.7,0.07 at=2.60,0.85,-1.6 rep=3,0,0,1.6","box frame s=0.44,0.06,3.3 at=2.60,0.30,0 rep=2,0,0.82,0",
    "box steel s=0.10,0.04,4.0 at=1.62,0.02,0 mirror","box machine s=0.5,0.8,0.5 at=-2.45,0.40,1.95 b=0.05","box window s=0.03,0.24,0.30 at=-2.19,0.62,1.95"]
    +["lathe rubber p=-0.09,0.16;-0.09,0.31;-0.06,0.34;0.06,0.34;0.09,0.31;0.09,0.16 seg=14 rot=0,0,90 at=-2.42,0.12,-0.45 rep=5,0,0.19,0","lathe rubber p=-0.09,0.16;-0.09,0.31;-0.06,0.34;0.06,0.34;0.09,0.31;0.09,0.16 seg=14 rot=0,0,90 at=-2.42,0.12,0.35 rep=3,0,0.19,0"],
    modules=[mod(rackw[i],2.42,(0.72 if i<4 else 1.54),-1.2+(i%4)*0.8,180) for i in range(8)])],
  [-1.42,-0.3,1.42,-0.4,-1.42,0.45],
  [spot("wheeltrolley",-4,-1.2,0),spot("tyres",-4,1.2,0),spot("bins",4,-1.3,3),spot("cartons",4,1.4,0)])
arch=lambda z:[f"box brick2 s=0.18,2.5,0.24 at=1.75,1.25,{z} mirror",f"beam brick2 a=1.75,2.45,{z} to=1.15,2.95,{z} s=0.18,0.24 mirror",f"box brick2 s=2.4,0.18,0.24 at=0,2.95,{z}",f"box light s=0.05,1.7,0.08 at=1.64,1.35,{z} mirror",f"box light s=1.7,0.05,0.08 at=0,2.84,{z}"]
T("finish","Finishing and inspection","Fits glass, trim and hood, sprays the paint, then a final check","Wheels","Finished",22,[
  part(pad()+sum([arch(z) for z in (-2.2,0,2.2)],[])+["box brick2 s=0.12,0.7,4.5 at=1.78,0.35,0 mirror","box machine s=0.5,1.5,0.9 at=2.42,0.75,-1.0 b=0.04","box window s=0.03,0.5,0.6 at=2.15,1.1,-1.0","box steel s=0.08,0.05,4.2 at=1.50,0.14,0 mirror",
    "cyl machine2 r=0.17 l=0.45 seg=12 rot=0,0,90 at=2.45,0.23,0.5","cyl green r=0.17 l=0.45 seg=12 rot=0,0,90 at=2.45,0.23,0.95","cyl denim r=0.17 l=0.45 seg=12 rot=0,0,90 at=2.45,0.23,1.4",
    "cyl steel r=0.24 l=0.9 seg=12 rot=0,90,0 at=-2.42,0.42,-0.9","box machine s=0.34,0.26,0.44 at=-2.42,0.78,-0.9 b=0.04","cyl white r=0.15 l=0.34 seg=12 rot=0,0,90 at=-2.45,0.17,0.3 rep=3,0,0,0.42"])],
  [-1.42,-2.6,1.42,-2.6,-1.42,2.6],
  [spot("drums",-4,-1.5,0),spot("trolley",-4,1.3,0),spot("bench",4,-0.9,3),spot("crates",4,1.7,0)])
T("dispatch","Dispatch","Drives finished vehicles off the line","Finished","",6,[
  part(pad("green")+["box brick s=0.5,3.0,0.5 at=1.75,1.5,1.9 mirror","box brick s=4.0,0.7,0.5 at=0,3.05,1.9","box trim s=2.2,0.34,0.05 at=0,3.05,1.62","box hazard s=1.7,0.10,0.04 at=0,3.05,1.59",
    "box green s=0.5,0.015,1.2 at=0,0.125,-1.3","prism green p=-0.75,0.125;-0.75,0.135;-0.10,0.135;-0.10,0.125 w=1.1","lathe green p=-0.05,0.14;0.05,0.14;0.05,0;-0.05,0;-0.05,0.14 seg=10 rot=0,0,90 at=1.75,3.55,1.9 mirror",
    "box crate s=0.9,0.8,0.9 at=-2.3,0.4,-1.2 b=0.02","box crate s=0.6,0.5,0.6 at=-2.2,1.05,-1.2 b=0.02 rot=0,20,0","box machine s=0.7,1.0,0.5 at=2.35,0.5,-1.4 b=0.04"])],
  [-1.42,-0.3,1.42,-0.5,-1.42,0.6],
  [spot("cartons",-4,-1.3,0),spot("pallets",-4,1.2,0),spot("crates",4,-1.4,0),spot("trolley",4,1.0,0)])

# moving components: positioned at run time from station progress
rigs=[
 ("robot",["box machine2 s=0.5,0.35,0.5 at=0,0.18,0 b=0.06","box machine2 s=0.24,1.0,0.26 at=0,0.85,0 b=0.05","beam machine2 a=0,1.35,0 to=-0.98,1.58,0 s=0.18,0.18","beam frame a=-0.98,1.58,0 to=-1.46,0.80,0 s=0.12,0.12","cyl frame r=0.16 l=0.34 seg=12 rot=0,90,0 at=0,1.35,0","cyl frame r=0.12 l=0.26 seg=12 rot=0,90,0 at=-0.98,1.58,0","beam trim a=-1.46,0.80,0 to=-1.54,0.66,0 s=0.06"]),
 ("spreader",["box steel s=2.04,0.10,0.12 at=0,2.10,0.62 rep=2,0,0,-1.24 b=0.02","box steel s=0.14,0.12,1.30 at=0,2.12,0 b=0.02","beam hazard a=0.99,2.08,0.62 to=0.99,0.42,0.62 s=0.05 mirror","beam hazard a=0.99,2.08,-0.62 to=0.99,0.42,-0.62 s=0.05 mirror","box trim s=0.16,0.05,0.10 at=0.93,0.42,0.62 mirror","box trim s=0.16,0.05,0.10 at=0.93,0.42,-0.62 mirror"]),
 ("trolley",["box trim s=0.36,0.16,0.40 at=0,2.82,0 b=0.03","box hazard s=0.18,0.10,1.16 at=0,2.71,0 b=0.02"]),
 ("hook",["box hazard s=0.20,0.16,0.16 at=0,0.22,0 b=0.03","beam trim a=0,0.16,0 to=0.12,-0.10,0.22 s=0.04 mirror","beam trim a=0,0.16,0 to=0.12,-0.10,-0.22 s=0.04 mirror"]),
 ("runner",["cyl steel r=0.06 l=0.24 seg=8 at=0.14,0.46,0","box machine2 s=0.30,0.28,0.28 at=0.38,0.46,0 b=0.04","box machine s=0.14,0.34,0.18 at=0.40,0.20,0","box machine s=0.42,0.09,0.36 at=0.38,0.045,0 b=0.02"]),
 ("mast",["box trim s=0.07,2.45,0.10 at=0,1.38,0","box machine2 s=0.18,0.14,0.26 at=0,0.20,0 b=0.02"]),
 ("gun",["box machine2 s=0.16,0.18,0.20 at=0,0,0 b=0.03","beam steel a=0,0,0 to=-0.26,0,0 s=0.07","cyl machine2 r=0.07,0.04 l=0.14 seg=8 at=-0.32,0,0"])]

# decoration: front faces -Z; sizes in metres
props=[]
def prop(id,w,d,shapes,modules=[]): props.append(dict(id=id,w=w,d=d,shapes=shapes,modules=modules))
def rack(w,d,levels,h): return [f"box denim s=0.09,{h},0.09 at={-w/2+0.05:.2f},{h/2},{-d/2+0.05:.2f} rep=3,{w/2-0.05:.3f},0,0",f"box denim s=0.09,{h},0.09 at={-w/2+0.05:.2f},{h/2},{d/2-0.05:.2f} rep=3,{w/2-0.05:.3f},0,0"]+sum([[f"box machine2 s={w},0.12,0.06 at=0,{y-0.06:.2f},{-d/2+0.04:.2f} rep=2,0,0,{d-0.08:.2f}",f"box wood s={w-0.1:.2f},0.03,{d-0.1:.2f} at=0,{y-0.015:.3f},0"] for y in levels],[])
prop("rack_engines",3.8,1.1,rack(3.8,1.1,[0.16,1.20,2.20],2.5)+crate(-1.4,2.2,0,0.8,0.55,0.8)+crate(-0.45,2.2,0,0.7,0.45,0.7)+carton(0.6,2.2,0,0.6,0.42,0.6)+carton(1.35,2.2,0,0.6,0.5,0.6),
  [mod(e,x,y,0,90) for e,x,y in [("en8",-1.38,0.36),("en6",-0.45,0.36),("en8",0.5,0.36),("en4",1.4,0.36),("en6",-1.38,1.40),("en4",-0.45,1.40),("en8",0.5,1.40),("en6",1.4,1.40)]])
prop("rack_wheels",3.8,1.1,rack(3.8,1.1,[0.16,1.10,2.04],2.75),[mod(["wh50w","wh50w","wh70r","wh70r","wh30w","wh30w","wh70a","wh50d","wh50d","wh30s","wh30s","wh70a","wh50w","wh70r","wh50d"][l*5+i],-1.52+i*0.76,[0.16,1.10,2.04][l]+0.37,-0.30,90) for l in range(3) for i in range(5)])
prop("rack_body",3.9,1.95,rack(3.9,1.95,[0.16,1.42],1.75),[mod("fr50",-1.84,-0.12,0,90),mod("rr50",1.68,-0.12,0,90),mod("cb70",-0.12,1.14,0,90,1.7),mod("fr70",0.18,1.14,0,90)])
prop("rack_boxes",3.8,1.1,rack(3.8,1.1,[0.16,1.20,2.20],2.5)+crate(-1.35,0.16,0,0.9,0.75,0.85)+crate(-0.4,0.16,0,0.8,0.6,0.8)+carton(0.5,0.16,0,0.7,0.6,0.7)+carton(1.35,0.16,0,0.8,0.5,0.8)+carton(1.35,0.66,0,0.6,0.35,0.6,10)+carton(-1.4,1.2,0,0.7,0.5,0.7)+carton(-0.6,1.2,0,0.6,0.7,0.6)+crate(0.5,1.2,0,0.8,0.6,0.8)+carton(1.4,1.2,0,0.7,0.45,0.7)+carton(-1.2,2.2,0,0.8,0.4,0.8)+crate(0.2,2.2,0,0.9,0.5,0.8)+carton(1.3,2.2,0,0.6,0.6,0.6))
binrow=lambda y,cs:[f"box {c} s=0.30,0.20,0.40 at={-0.72+i*0.36:.2f},{y+0.10:.2f},-0.04 b=0.02" for i,c in enumerate(cs)]+[f"box dark s=0.24,0.02,0.30 at={-0.72+i*0.36:.2f},{y+0.20:.2f},-0.04" for i in range(len(cs))]
prop("bins",1.95,0.6,["box frame s=0.06,1.30,0.5 at=0.94,0.65,0 mirror"]+[f"box steel s=1.85,0.04,0.5 at=0,{y},0" for y in (0.12,0.52,0.92,1.28)]+binrow(0.14,["denim","denim","cap","cap","green"])+binrow(0.54,["machine2","green","green","denim","machine2"])+binrow(0.94,["cap","machine2","denim","green","cap"]))
prop("cabinet",1.3,0.6,["box cap s=1.1,0.95,0.52 at=0,0.55,0 b=0.03","box trim s=1.02,0.025,0.02 at=0,0.28,-0.27 rep=4,0,0.18,0","box chrome s=0.30,0.03,0.03 at=-0.27,0.37,-0.28 rep=4,0,0.18,0","box chrome s=0.30,0.03,0.03 at=0.27,0.37,-0.28 rep=4,0,0.18,0","cyl trim r=0.07 l=0.06 seg=8 at=0.45,0.07,0.16 rep=2,0,0,-0.32 mirror","box steel s=0.34,0.10,0.18 at=-0.25,1.08,0 b=0.02","box machine2 s=0.16,0.16,0.26 at=0.28,1.11,0 b=0.03"])
prop("bench",2.0,0.8,["box wood s=1.9,0.08,0.72 at=0,0.86,0 b=0.01","box frame s=0.08,0.82,0.08 at=0.86,0.41,0.28 rep=2,0,0,-0.56 mirror","box frame s=1.7,0.05,0.5 at=0,0.22,0","box iron s=0.20,0.22,0.24 at=-0.62,1.01,-0.16 b=0.03","beam steel a=-0.62,1.04,-0.28 to=-0.62,1.04,-0.48 s=0.05","box cap s=0.42,0.18,0.24 at=0.55,0.99,0.05 b=0.02","beam steel a=-0.2,0.92,-0.1 to=0.12,0.92,0.08 s=0.05","beam machine2 a=0.0,0.92,-0.24 to=0.26,0.92,-0.20 s=0.06"]+carton(-0.4,0.25,0,0.5,0.32,0.4)+["box green s=0.4,0.24,0.36 at=0.4,0.37,0 b=0.02"])
prop("cylinders",1.5,0.7,sum([bottle(-0.51+i*0.34,0.08,c) for i,c in enumerate(["green","machine2","machine2","denim"])],[])+["box frame s=1.44,0.06,0.62 at=0,0.03,0.04","box frame s=0.06,1.0,0.06 at=0.70,0.5,-0.22 mirror","box hazard s=1.44,0.06,0.04 at=0,0.72,-0.24","box frame s=1.44,0.9,0.04 at=0,0.5,0.34"])
prop("drums",1.4,1.4,pallet(0,0,1.3,1.3)+drum(-0.31,-0.31,"denim",0.14)+drum(0.31,-0.31,"machine2",0.14)+drum(-0.31,0.31,"denim",0.14)+drum(0.31,0.31,"green",0.14))
prop("crates",1.7,1.4,crate(-0.38,0,0,0.85,0.75,0.95,4)+crate(0.48,0,0.1,0.66,0.6,0.7,-6)+crate(-0.32,0.75,0.05,0.6,0.45,0.6,16))
prop("cartons",1.4,1.3,pallet(0,0,1.3,1.2)+carton(-0.32,0.14,-0.28,0.58,0.45,0.52)+carton(0.32,0.14,-0.28,0.58,0.45,0.52)+carton(-0.32,0.14,0.28,0.58,0.45,0.52)+carton(0.32,0.14,0.28,0.58,0.45,0.52)+carton(-0.28,0.59,0.05,0.56,0.40,0.56,8)+carton(0.34,0.59,0.2,0.44,0.32,0.44,-10))
prop("pallets",1.4,1.3,sum([pallet(0.02*(i%2),0.02*(i%3),1.3,1.2,0.15*i) for i in range(5)],[]))
prop("trolley",1.0,1.5,["box frame s=0.76,0.06,1.2 at=0,0.24,0 b=0.02","cyl trim r=0.10 l=0.07 seg=10 at=0.32,0.10,0.45 rep=2,0,0,-0.9 mirror","beam hazard a=0.34,0.26,0.60 to=0.34,0.98,0.68 s=0.05 mirror","beam hazard a=-0.34,0.98,0.68 to=0.34,0.98,0.68 s=0.05"]+carton(-0.02,0.27,0.18,0.56,0.40,0.46,5)+["box denim s=0.60,0.24,0.40 at=0,0.39,-0.34 b=0.02","box steel s=0.46,0.05,0.28 at=0,0.51,-0.34"])
prop("enginetrolley",1.0,1.6,["box frame s=0.70,0.06,1.2 at=0,0.24,0 b=0.02","cyl trim r=0.10 l=0.07 seg=10 at=0.30,0.10,0.45 rep=2,0,0,-0.9 mirror","beam hazard a=0.32,0.26,0.60 to=0.32,0.98,0.72 s=0.05 mirror","beam hazard a=-0.32,0.98,0.72 to=0.32,0.98,0.72 s=0.05","box wood s=0.56,0.10,0.10 at=0,0.31,0.10 rep=2,0,0,-0.5"],[mod("en8",0,0.52,-0.12)])
prop("enginepallet",1.4,2.3,pallet(0,0,1.3,2.2),[mod("en6",0,0.34,-0.72,90),mod("en4",0,0.34,0,90),mod("en8",0,0.34,0.72,90)])
prop("wheeltrolley",1.2,2.0,["box frame s=0.90,0.06,1.8 at=0,0.24,0 b=0.02","cyl trim r=0.10 l=0.07 seg=10 at=0.38,0.10,0.70 rep=2,0,0,-1.4 mirror","beam hazard a=0.42,0.26,0.88 to=0.42,0.98,0.96 s=0.05 mirror","beam hazard a=-0.42,0.98,0.96 to=0.42,0.98,0.96 s=0.05","box frame s=0.80,0.05,0.05 at=0,0.32,-0.80 rep=2,0,0,1.5"],[mod("wh50w",-0.30+i*0.24,0.62,z,180) for i in range(4) for z in (-0.42,0.36)])
tyre_s="lathe rubber p=-0.09,0.16;-0.09,0.31;-0.06,0.34;0.06,0.34;0.09,0.31;0.09,0.16 seg=14 rot=0,0,90"
prop("tyres",1.6,1.6,[f"{tyre_s} at=-0.36,0.10,-0.34 rep=5,0,0.19,0",f"{tyre_s} at=0.38,0.10,-0.30 rep=3,0,0.19,0",f"{tyre_s} at=0.02,0.10,0.40 rep=4,0,0.19,0"])
prop("frames",1.9,4.3,["box wood s=1.7,0.12,0.16 at=0,0.06,-1.3 rep=3,0,0,1.3"]+["box wood s=1.6,0.10,0.12 at=0,0.36,-1.3 rep=3,0,0,1.3"],[mod("ch30s",0,-0.22,0.80),mod("ch30s",0,0.06,0.80)])
trestle=lambda z:[f"box wood s=1.5,0.10,0.12 at=0,0.34,{z}",f"beam wood a=0.62,0.32,{z} to=0.74,0,{z-0.2:.2f} s=0.07 mirror",f"beam wood a=0.62,0.32,{z} to=0.74,0,{z+0.2:.2f} s=0.07 mirror"]
prop("bodystand",1.95,4.0,trestle(-1.5)+trestle(-0.5)+trestle(0.5)+trestle(1.5),[mod("cb50",0,0.12,-0.10,0,1.7),mod("fr50",0,0.12,0.14)])
prop("rearstand",1.95,1.9,trestle(-0.45)+trestle(0.45),[mod("rr70",0,0.12,0.60)])
prop("compressor",1.6,0.9,["cyl machine r=0.28 l=1.3 seg=14 at=0,0.50,0","box frame s=0.10,0.24,0.5 at=0.45,0.12,0 mirror","box machine2 s=0.44,0.34,0.40 at=-0.28,0.92,0 b=0.05","cyl trim r=0.20 l=0.08 seg=12 rot=0,90,0 at=0.28,0.96,-0.14","cyl steel r=0.05 l=0.30 seg=8 rot=0,0,90 at=0.52,0.90,0.1"])

dressing=[]
def D(*a): dressing.append(spot(*a))
# back wall, front to the hall
for name,x in [("rack_body",4.2),("rack_engines",9.2),("rack_wheels",13.6),("bench",17.4),("cabinet",19.4),("rack_boxes",22.6),("rack_body",28.0),("cylinders",31.6),("rack_wheels",35.0),("rack_engines",39.2),("bench",42.6),("rack_boxes",46.2)]:
    D(name,x,30.9 if name=="rack_body" else 31.3)
# right wall
for name,z in [("rack_boxes",25.6),("cabinet",22.4),("compressor",20.4),("rack_engines",16.6),("rack_wheels",12.0),("bench",8.6),("cylinders",6.4),("rack_boxes",3.0)]:
    D(name,51.3,z,1)
# goods-in area on the open floor: gives way to anything the player builds
for a in [("frames",37,22),("frames",39.2,22),("cartons",42,23),("cartons",43.7,23),("crates",42.2,20.8),("drums",44.4,20.9),("enginepallet",46.4,22.2),("pallets",37.2,17.6),("tyres",39.4,17.6),("trolley",41.4,17.8),
          ("bodystand",35,8),("rearstand",37.6,8.8),("crates",40,8.6),("cartons",42,8.4),("pallets",44,8.6),
          ("drums",1.2,17.2),("pallets",1.2,19.2),("crates",1.4,1.4),("cartons",3.4,1.2),("tyres",24.6,1.4),("drums",26.6,1.3),("trolley",28.6,1.6,1)]: D(*a)
worker=[part(["box denim s=0.13,0.80,0.16 at=0.09,0.42,0 b=0.03 mirror","box trim s=0.15,0.10,0.28 at=0.09,0.05,0.04 b=0.02 mirror","box shirt s=0.42,0.58,0.26 at=0,1.08,0 b=0.07","box denim s=0.30,0.36,0.28 at=0,0.98,0.01 b=0.03","box skin s=0.22,0.24,0.22 at=0,1.52,0 b=0.06","box cap s=0.25,0.10,0.26 at=0,1.66,0 b=0.04","box cap s=0.20,0.03,0.14 at=0,1.62,0.17"]),
  part(["beam shirt a=0,0,0 to=0,-0.22,0.18 s=0.12","beam skin a=0,-0.22,0.18 to=0,-0.10,0.46 s=0.09","box steel s=0.05,0.05,0.26 at=0,-0.06,0.56"],"rotX",28,0,(0.27,1.30,0)),
  part(["beam shirt a=0,0,0 to=0,-0.24,0.14 s=0.12","beam skin a=0,-0.24,0.14 to=0,-0.16,0.42 s=0.09"],"rotX",20,0.5,(-0.27,1.30,0))]
carrier=[part(["box hazard s=0.12,0.12,3.4 at=0.30,0.22,0 b=0.02 mirror","box trim s=0.95,0.10,0.22 at=0,0.30,1.30 b=0.02","box trim s=0.95,0.10,0.22 at=0,0.30,-1.30 b=0.02","cyl trim r=0.10 l=0.08 seg=8 at=0.42,0.18,1.3 mirror","cyl trim r=0.10 l=0.08 seg=8 at=0.42,0.18,-1.3 mirror"])]
json.dump(dict(stations=st,worker=worker,carrier=carrier,rigs=[dict(id=a,shapes=b) for a,b in rigs],props=props,dressing=dressing),open(out+"/factory.json","w",newline="\n"),indent=1)
print(len(mods),"modules")
