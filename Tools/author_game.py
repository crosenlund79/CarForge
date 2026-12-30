# Authoring helper for the company game: writes game_vehicles.json, game_factory.json and game.json.
# Run from the repository root: python Tools/author_game.py Assets/CarForge/Resources/CarForge
# Reuses the lab's helpers, so importing author_content also rewrites the (unchanged) lab files.
import json,sys
import author_content as lab
from author_content import S,tyre,crate,carton,pallet,drum,part,spot,mod
out=sys.argv[1]
mods=[]; stats=[]
def M(slot,id,name,shapes,cost,weight,work=1.0,tip="",hp=0,rated=0,rel=0,comfort=0,finish=0,room=0,**k):
    mods.append(dict(id=id,name=name,slot=slot,era="1900s",shapes=shapes,**k))
    stats.append(dict(id=id,cost=cost,weight=weight,work=work,tip=tip,hp=hp,rated=rated,reliability=rel,comfort=comfort,finish=finish,room=room))
E="0.50,0.40,0.70,0.45,0.92,0.41,0.99,0.05"  # joint shared by every early body section
AX=0.95; RA=-0.22; TR=0.76

# ---- chassis: origin at the cowl plane
def chassis(id,name,bay,maxr,wood,cost,weight,rated,comfort,tip,work):
    zr=round(-bay+RA,3); f=AX+0.50; r=zr-0.50; L=f-r; c=(f+r)/2; m="oak" if wood else "frame"
    sh=[f"box {m} s=0.08,0.12,{L:.2f} at=0.36,0.43,{c:.2f} b=0.02 mirror",f"box {m} s=0.72,0.07,0.09 at=0,0.43,{f-0.10:.2f} rep=4,0,0,{-(L-0.20)/3:.3f}"]
    for z in (AX,zr):
        sh+=[f"cyl steel r=0.04 l=1.30 seg=8 at=0,0.34,{z:.2f} g=fit",f"cyl iron r=0.09 l=0.08 seg=10 at={TR-0.14:.2f},0.34,{z:.2f} mirror g=fit",f"box iron s=0.05,0.05,0.86 at=0.46,0.375,{z:.2f} b=0.02 mirror g=fit"]
    sh+=[f"lathe iron p=-0.10,0;-0.10,0.08;0,0.13;0.10,0.08;0.10,0 seg=10 at=0,0.34,{zr:.2f} g=fit",f"beam steel a=0.12,0.40,0.1 to=0.12,0.36,{zr+0.1:.2f} s=0.05 g=fit"]
    M("Chassis",id,name,sh,cost,weight,work,tip,rated=rated,comfort=comfort,bay=bay,maxRadius=maxr,sockets=[S("axle.front",TR,0.34,AX),S("axle.rear",TR,0.34,zr),S("cowl.early"),S("tail.early",z=-bay)])
chassis("ch08l","Ash runabout frame",1.20,0.43,True,95,180,14,0.0,"Light and cheap. Made for small engines",0.9)
chassis("ch08t","Touring frame",1.75,0.45,True,150,260,26,0.05,"Room for a second row of seats",1.0)
chassis("ch08h","Pressed-steel frame",1.75,0.45,False,215,310,45,0.10,"Strong enough for the largest engines and rides better",1.1)

# ---- fronts
fen=lambda c="paint2":[f"fender {c} p=1.45,0.60;1.30,0.79;0.95,0.87;0.60,0.77;0.36,0.52;0.10,0.40;0,0.39 w=0.12 crown=0.02 skirt=0.015 at=0.69,0,0 mirror"]
dash=["box oak s=0.96,0.62,0.05 at=0,0.86,0.0 b=0.01","beam brass a=-0.18,1.16,-0.05 to=-0.18,1.02,0.02 s=0.03"]
def front(id,name,shapes,cost,weight,zl,bay,engine,g,tip,finish,work=1.0,lamp=None):
    M("Front",id,name,shapes+fen(),cost,weight,work,tip,finish=finish,mount="cowl.early",engineBay=bay,maxRadius=0.45,
      sockets=[g,S("lamp.pod",*(lamp or (0.40,0.98,zl))),S("engine.bay",0,0.48,engine),S("bumper.front",0,0.42,1.46,w=1.0)])
front("fr08k","Curved dash",["prism paint p=0.0,0.52;0.42,0.52;0.60,0.62;0.66,0.80;0.62,0.98;0.58,0.98;0.60,0.80;0.54,0.66;0.40,0.57;0,0.57 w=0.86","box paint s=0.86,0.10,0.55 at=0,0.55,0.20 b=0.02"],24,30,0.62,0.42,-0.42,S("grille.low",0,0.52,0.68,w=0.60,h=0.20),"No bonnet at all: the engine sits under the seat, so only the shortest fits",0.02,0.7,(0.40,0.94,0.52))
front("fr08b","Square bonnet",[f"loft paint hard st=0,0.52,0.36,0.70,0.38,0.92,0.35,0.99,0.03;0.70,0.52,0.30,0.70,0.32,0.90,0.29,0.96,0.03 hood=0.08,0.62,0.26,0.50","box brass s=0.025,0.03,0.66 at=0,0.985,0.35 g=closed"]+dash,42,55,0.66,0.55,0.36,S("grille.tall",0,0.74,0.72,w=0.60,h=0.50),"Plain folded panels",0.08)
front("fr08r","Barrel bonnet",[f"loft paint st=0,0.52,0.34,0.72,0.40,0.90,0.30,1.02,0.14;0.40,0.52,0.32,0.72,0.37,0.90,0.28,1.00,0.13;0.80,0.52,0.28,0.72,0.33,0.88,0.24,0.96,0.12 hood=0.08,0.72,0.26,0.50","box brass s=0.40,0.02,0.03 at=0,0.99,0.30 g=closed"]+dash,58,62,0.76,0.62,0.40,S("grille.tall",0,0.74,0.82,w=0.60,h=0.52),"Rounded sheet work, a little more to make",0.13,1.1)
front("fr08l","Long bonnet",[f"loft paint hard st=0,0.52,0.38,0.70,0.41,0.94,0.37,1.02,0.04;1.02,0.52,0.30,0.70,0.32,0.92,0.29,0.99,0.04 hood=0.08,0.94,0.28,0.50","box brass s=0.025,0.03,0.98 at=0,1.015,0.51 g=closed","box trim s=0.02,0.15,0.03 at=0.365,0.78,0.30 rep=5,-0.012,0,0.12 mirror g=closed"]+dash,82,85,0.96,0.85,0.50,S("grille.tall",0,0.77,1.04,w=0.62,h=0.56),"Room for four cylinders in line",0.20,1.15)

# ---- bodies: z runs from 0 at the cowl to -1 at the tail plane
boards=["box oak s=0.24,0.03,1.0 at=0.68,0.38,-0.5 mirror","box brass s=0.02,0.035,1.0 at=0.805,0.38,-0.5 mirror"]
floor="box oak s=0.84,0.05,1.0 at=0,0.53,-0.5"
bench=lambda z,w=0.84,d=0.22,h=1.30,t=0.07,c="leather":[f"box paint s={w+0.06:.2f},0.24,{d+0.04:.2f} at=0,0.68,{z} b=0.02",f"box {c} s={w},0.12,{d} at=0,0.85,{z} b=0.04",f"box {c} s={w},{h-0.86:.2f},{t} at=0,{(h+0.86)/2:.2f},{z-d/2-0.02:.2f} b=0.04 rot=-7,0,0",f"box paint s={w+0.06:.2f},{h-0.84:.2f},0.03 at=0,{(h+0.80)/2:.2f},{z-d/2-t/2-0.045:.3f} rot=-7,0,0",f"box paint s=0.05,0.24,{d+0.04:.2f} at={w/2+0.02:.2f},0.96,{z} b=0.02 mirror"]
wheelcol=["beam trim a=-0.20,0.62,-0.06 to=-0.20,1.12,-0.22 s=0.03","lathe oak p=-0.012,0.13;0.012,0.13;0.012,0.165;-0.012,0.165;-0.012,0.13 seg=14 rot=0,55,0 at=-0.20,1.14,-0.23"]
tub=[f"loft paint st=0,{E};-0.12,0.50,0.40,0.70,0.45,0.76,0.44,0.80,0.03;-0.30,0.50,0.40,0.70,0.45,0.76,0.44,0.80,0.03;-0.42,0.50,0.40,0.72,0.47,1.00,0.45,1.05,0.05;-1,0.50,0.40,0.72,0.47,1.02,0.45,1.08,0.05 cut=-0.97,-0.44,0.40,0.70 bed=leather"]
M("Cabin","cb08r","Runabout seat",[floor]+boards+bench(-0.60)+wheelcol,55,60,0.8,"One bench in the open air",comfort=0.20,finish=0.04,room=0.25,mount="cowl.early",bayMin=1.1,bayMax=1.4)
M("Cabin","cb08h","Runabout with folding top",[floor]+boards+bench(-0.60)+wheelcol+["box canvas s=1.00,0.04,0.62 at=0,1.88,-0.52 b=0.02 rot=2,0,0","box canvas s=1.00,0.62,0.03 at=0,1.56,-0.86","beam trim a=0.48,1.04,-0.66 to=0.48,1.86,-0.26 s=0.03 mirror","beam trim a=0.48,1.04,-0.70 to=0.48,1.86,-0.80 s=0.03 mirror"],88,80,1.0,"Keeps the rain off",comfort=0.36,finish=0.07,room=0.28,mount="cowl.early",bayMin=1.1,bayMax=1.4)
M("Cabin","cb08d","Doctor's coupe",["loft paint st=0,%s;-0.14,0.50,0.40,0.70,0.47,1.06,0.46,1.12,0.03;-0.86,0.50,0.40,0.70,0.47,1.06,0.46,1.12,0.03;-1,%s"%(E,E)]+boards+["cabin glass frame=paint belt=1.12 roof=1.80 zf=-0.10 zfr=-0.10 zrr=-0.90 zr=-0.90 hwb=0.46 hwr=0.45 dome=0.05 pil=0.07 posts=-0.50","box trim s=0.02,0.56,0.012 at=0.475,0.80,-0.24 mirror","box trim s=0.02,0.56,0.012 at=0.475,0.80,-0.72 mirror","box brass s=0.03,0.03,0.07 at=0.485,1.0,-0.64 mirror"],215,170,1.6,"Closed and dry: a bodybuilder's job",comfort=0.54,finish=0.14,room=0.30,mount="cowl.early",bayMin=1.1,bayMax=1.5)
M("Cabin","cb08t","Open tourer",[floor]+boards+tub+bench(-0.34,0.80,0.14,1.24,0.05)+bench(-0.84,0.80,0.14,1.30,0.05)+wheelcol,115,140,1.1,"Two rows for the whole family",comfort=0.42,finish=0.10,room=0.75,mount="cowl.early",bayMin=1.5,bayMax=1.95)
M("Cabin","cb08c","Tourer with hood and screen",[floor]+boards+tub+bench(-0.34,0.80,0.14,1.24,0.05)+bench(-0.84,0.80,0.14,1.30,0.05)+wheelcol+["box canvas s=1.02,0.04,0.86 at=0,1.94,-0.55 b=0.015","box canvas s=1.02,0.56,0.02 at=0,1.66,-0.985","beam trim a=0.49,1.04,-0.94 to=0.49,1.92,-0.70 s=0.03 mirror","beam trim a=0.49,1.04,-0.90 to=0.49,1.92,-0.20 s=0.03 mirror","prism glass p=0.0,1.04;-0.02,1.52;-0.03,1.52;-0.01,1.04 w=0.88","beam brass a=-0.45,1.53,-0.025 to=0.45,1.53,-0.025 s=0.03","beam brass a=0.45,1.02,-0.005 to=0.45,1.54,-0.025 s=0.03 mirror"],170,165,1.3,"Weather protection for five",comfort=0.50,finish=0.12,room=0.80,mount="cowl.early",bayMin=1.5,bayMax=1.95)
M("Cabin","cb08l","Limousine",["loft paint st=0,%s;-0.12,0.50,0.40,0.70,0.45,0.76,0.44,0.80,0.03;-0.38,0.50,0.40,0.70,0.45,0.76,0.44,0.80,0.03;-0.44,0.50,0.42,0.72,0.50,1.08,0.48,1.13,0.03;-0.90,0.50,0.42,0.72,0.50,1.08,0.48,1.13,0.03;-1,%s"%(E,E)]+boards+bench(-0.28,0.80,0.14,1.20,0.05,"trim")+wheelcol+["cabin glass frame=paint belt=1.13 roof=1.88 zf=-0.43 zfr=-0.43 zrr=-0.94 zr=-0.94 hwb=0.48 hwr=0.47 dome=0.05 pil=0.07 posts=-0.70","box paint s=0.98,0.04,0.40 at=0,1.90,-0.24 b=0.01","beam brass a=0.46,1.0,-0.02 to=0.46,1.89,-0.05 s=0.03 mirror","box brass s=0.03,0.03,0.05 at=0.515,1.0,-0.52 mirror"],330,290,2.0,"The chauffeur sits outside, the owner does not",comfort=0.64,finish=0.17,room=0.78,mount="cowl.early",bayMin=1.5,bayMax=1.95)

# ---- rears: origin at the tail plane
rf=["fender paint2 p=0.36,0.40;0.26,0.62;0.08,0.80;-0.22,0.87;-0.52,0.78;-0.70,0.56 w=0.12 crown=0.02 skirt=0.015 at=0.69,0,0 mirror","cyl tail r=0.035 l=0.05 seg=8 rot=0,90,0 at=0.42,0.66,-0.60"]
rs=lambda z=-0.62:dict(mount="tail.early",maxRadius=0.45,sockets=[S("bumper.rear",0,0.42,z,w=0.9,back=True)])
M("Rear","rr08d","Tool deck",[f"loft paint hard st=0,{E};-0.05,0.50,0.40,0.66,0.44,0.76,0.42,0.80,0.03;-0.52,0.50,0.38,0.64,0.41,0.74,0.40,0.78,0.03","box brass s=0.10,0.05,0.02 at=0,0.70,-0.53"]+rf,20,25,0.7,"A lid over the axle",finish=0.02,room=0.02,**rs())
M("Rear","rr08r","Rounded tail",[f"loft paint st=0,{E};-0.24,0.50,0.40,0.70,0.45,0.94,0.38,1.04,0.10;-0.46,0.52,0.36,0.68,0.40,0.84,0.30,0.92,0.10;-0.58,0.56,0.28,0.66,0.32,0.76,0.22,0.80,0.08"]+rf,40,35,1.0,"Beaten panels that finish the line of the body",finish=0.09,room=0.04,**rs(-0.66))
M("Rear","rr08k","Luggage trunk",[f"loft paint hard st=0,{E};-0.05,0.50,0.40,0.64,0.42,0.70,0.40,0.72,0.02;-0.50,0.50,0.38,0.62,0.40,0.68,0.39,0.70,0.02","box leather s=0.78,0.38,0.38 at=0,0.92,-0.30 b=0.03","box oak s=0.80,0.04,0.40 at=0,0.98,-0.30","box brass s=0.05,0.40,0.40 at=0.24,0.92,-0.30 mirror"]+rf,46,45,1.0,"A leather trunk for long journeys",comfort=0.03,finish=0.07,room=0.12,**rs())
M("Rear","rr08p","Parcel box",[f"loft paint hard st=0,{E};-0.04,0.50,0.40,0.62,0.44,1.38,0.43,1.42,0.03;-0.60,0.50,0.40,0.62,0.44,1.38,0.43,1.42,0.03","box trim s=0.012,0.72,0.02 at=0,1.0,-0.605","box brass s=0.10,0.03,0.03 at=0.10,1.0,-0.615","box paint2 s=0.89,0.05,0.58 at=0,1.44,-0.31 b=0.01"]+rf,42,60,1.0,"Carries samples, tools or deliveries",finish=0.0,room=0.30,**rs(-0.70))

# ---- engines (bought in complete)
def eng(l,n): return [f"box iron s=0.26,0.20,{l} at=0,-0.02,0 b=0.03",f"cyl copper r=0.085 l=0.26 seg=10 rot=0,0,90 at=0,0.20,{-(n-1)*0.075:.3f} rep={n},0,0,0.15",f"cyl brass r=0.04 l=0.06 seg=8 rot=0,0,90 at=0,0.36,{-(n-1)*0.075:.3f} rep={n},0,0,0.15",f"lathe iron p=-0.03,0;-0.03,0.19;0.03,0.19;0.03,0 seg=16 rot=0,90,0 at=0,0.04,{-l/2-0.05:.2f}",f"beam copper a=0.17,0.22,{-l/2+0.05:.2f} to=0.17,0.22,{l/2-0.03:.2f} s=0.04","box brass s=0.09,0.10,0.10 at=-0.17,0.16,0 b=0.02"]
M("Engine","en08s","Single cylinder, 7 hp",eng(0.28,1),75,85,0.7,"Simple and hard to kill, but slow",hp=7,rel=0.82,mount="engine.bay",length=0.40)
M("Engine","en08t","Twin, 12 hp",eng(0.40,2),125,125,0.9,"Lively in a light car",hp=12,rel=0.76,mount="engine.bay",length=0.50)
M("Engine","en08f","Four, 20 hp",eng(0.56,4),205,180,1.1,"Smooth, proven and dearer",hp=20,rel=0.80,comfort=0.05,mount="engine.bay",length=0.60)
M("Engine","en08g","Big four, 36 hp",eng(0.72,4)+["box brass s=0.05,0.14,0.60 at=0.20,0.06,0 b=0.01"],365,275,1.4,"Fast. Highly strung in a weak frame",hp=36,rel=0.70,comfort=0.03,finish=0.06,mount="engine.bay",length=0.80)

# ---- radiators, lamps, irons (unit-sized where fitted)
M("Grille","gr08p","Coil condenser",["box iron s=0.92,0.9,0.05","cyl copper r=0.05 l=0.9 seg=6 at=0,-0.36,0.04 rep=5,0,0.18,0"],14,12,0.8,"A bent pipe. It works",rel=-0.03,mount="grille.tall|grille.low",fit=True)
M("Grille","gr08t","Finned radiator",["box brass s=1.0,1.0,0.07 b=0.02","box dark s=0.80,0.76,0.08 at=0,-0.02,0","box steel s=0.80,0.03,0.09 at=0,-0.36,0 rep=7,0,0.115,0","cyl brass r=0.07 l=0.10 seg=8 rot=0,0,90 at=0,0.55,0"],24,18,0.9,"Cools properly on hills",rel=0.01,finish=0.03,mount="grille.tall|grille.low",fit=True)
M("Grille","gr08b","Brass honeycomb",["loft brass st=-0.05,-0.5,0.46,0.1,0.50,0.40,0.42,0.62,0.10;0.04,-0.5,0.46,0.1,0.50,0.40,0.42,0.62,0.10","box dark s=0.76,0.74,0.04 at=0,-0.04,0.04","box copper s=0.02,0.74,0.05 at=-0.32,-0.04,0.04 rep=9,0.08,0,0","box copper s=0.76,0.02,0.05 at=0,-0.36,0.04 rep=9,0,0.08,0","lathe brass p=0,0.05;0.08,0.05;0.10,0.09;0.14,0.09;0.16,0 seg=10 rot=0,0,90 at=0,0.60,0"],40,24,1.1,"The face of an expensive motor car",rel=0.03,finish=0.13,mount="grille.tall|grille.low",fit=True)
M("Lamps","lp08o","Oil side lamps",["box trim s=0.12,0.18,0.12 at=0,-0.04,0 b=0.02","box lens s=0.08,0.11,0.02 at=0,-0.04,0.065","cyl trim r=0.04 l=0.06 seg=8 rot=0,0,90 at=0,0.08,0","beam trim a=0,-0.12,-0.03 to=0,-0.30,-0.06 s=0.03"],12,6,0.8,"Enough to be seen by",finish=0.01,mount="lamp.pod")
M("Lamps","lp08a","Acetylene headlamps",["lathe brass p=-0.16,0;-0.14,0.07;-0.05,0.12;0.03,0.135;0.04,0.12 seg=14 rot=0,-90,0","lathe lens p=0.02,0.115;0.035,0.07;0.04,0 seg=14 rot=0,-90,0","cyl brass r=0.035 l=0.08 seg=8 rot=0,0,90 at=0,0.15,-0.05","beam brass a=0,-0.11,-0.05 to=0,-0.30,-0.06 s=0.035"],36,12,1.0,"Bright enough to drive at night",comfort=0.03,finish=0.08,mount="lamp.pod")
M("Bumper","bp08i","Plain spring irons",["box iron s=0.05,0.07,0.24 at=0.36,0,-0.08 b=0.02 mirror","cyl iron r=0.045 l=0.07 seg=8 at=0.36,-0.01,0.05 mirror"],6,6,0.6,"The bare frame ends",mount="bumper.front",fit=True)
M("Bumper","bp08b","Brass guard rail",["box iron s=0.05,0.07,0.24 at=0.36,0,-0.08 b=0.02 mirror","cyl brass r=0.03 l=1.2 seg=10 at=0,0.04,0.08","cyl brass r=0.05 l=0.05 seg=10 at=0.60,0.04,0.08 mirror"],22,14,0.8,"Handsome, and saves the lamps in town",finish=0.05,mount="bumper.front",fit=True)

# ---- wheels
def spokes(r,n,m,w): return [f"box {m} s=0.045,{r*0.70:.3f},{w} at=-0.05,{r*0.42:.3f},0 spin={n}",f"lathe {m} p=-0.09,{r*0.84:.3f};-0.015,{r*0.84:.3f};-0.015,{r*0.72:.3f};-0.09,{r*0.72:.3f};-0.09,{r*0.84:.3f} seg=24","lathe brass p=-0.10,0;-0.10,0.07;-0.01,0.06;0.03,0.035;0.03,0 seg=10"]
def band(r,m,w=0.10): return [f"lathe {m} p={-w},{r*0.82:.3f};{-w},{r*0.94:.3f};{-w+0.025:.3f},{r};-0.025,{r};0,{r*0.94:.3f};0,{r*0.82:.3f};{-w},{r*0.82:.3f} seg=26"]
M("Wheels","wh08a","Wooden artillery wheels",band(0.42,"rubber")+spokes(0.42,10,"wood",0.05),44,60,1.0,"Cheap and strong",rel=0.01,mount="axle.front",radius=0.42)
M("Wheels","wh08w","Wire wheels",band(0.40,"rubber",0.09)+["box white s=0.015,0.27,0.014 at=-0.045,0.18,0 spin=18","lathe steel p=-0.08,0.335;-0.01,0.335;-0.01,0.305;-0.08,0.305;-0.08,0.335 seg=24","lathe brass p=-0.10,0;-0.10,0.06;0.0,0.05;0.03,0 seg=10"],62,42,1.2,"Light and lively, needs care",rel=-0.02,comfort=0.04,finish=0.05,mount="axle.front",radius=0.40)
M("Wheels","wh08l","Large painted wheels, white tyres",band(0.44,"white",0.11)+spokes(0.44,12,"wpaint2",0.05),78,72,1.2,"Roll over ruts and look the part",comfort=0.08,finish=0.09,mount="axle.front",radius=0.44)

paints=[("black","Japan black","26262C"),("claret","Claret","7E2430"),("coach","Coach green","2B5140"),("navy","Navy blue","2A3A63"),("yellow","Primrose","DDB84C"),("grey","Battleship grey","7F868C"),("ivory","Ivory","E6DAB8"),("maroon","Maroon","5A2430"),("vermilion","Vermilion","C2452C"),("royal","Royal blue","2F5AA0"),("sage","Sage","8B9B70"),("brown","Tobacco","70482C"),("lake","Crimson lake","9C2038"),("olive","Olive","66683A"),("cream","Straw","D9C48C"),("sky","Pale blue","8FB0C4")]
def P(name,paint,paint2,m): return dict(name=name,era="1900s",paint=paint,paint2=paint2,modules=m.split())
presets=[P("Runabout","claret","black","ch08l fr08k cb08r rr08d en08s gr08p lp08o bp08i wh08a"),
 P("Family tourer","coach","black","ch08t fr08b cb08t rr08r en08t gr08t lp08o bp08i wh08a"),
 P("Doctor's coupe","navy","black","ch08l fr08b cb08d rr08k en08t gr08t lp08a bp08i wh08a"),
 P("Grand limousine","lake","black","ch08h fr08l cb08l rr08k en08g gr08b lp08a bp08b wh08l"),
 P("Carrier","sage","black","ch08l fr08b cb08h rr08p en08t gr08t lp08o bp08i wh08a"),
 P("Sporting two-seater","yellow","black","ch08l fr08r cb08r rr08r en08t gr08b lp08a bp08i wh08w")]
json.dump(dict(version=1,modules=mods,paints=[dict(id=a,name=b,hex=c) for a,b,c in paints],presets=presets),open(out+"/game_vehicles.json","w",newline="\n"),indent=1)

# ================= stations: flow along +Z, footprint 6 x 6 m, built of timber and iron
st=[]
def T(id,name,tip,i,o,work,cost,care,parts,crew,nearby):
    st.append(dict(id=id,name=name,tip=tip,input=i,output=o,seconds=sum(s for _,s in work) or 3,work=[w for w,_ in work],workSeconds=[s for _,s in work],cost=cost,care=care,parts=parts,crew=crew,nearby=nearby))
mark=["box white s=0.07,0.012,1.1 at=2.82,0.008,2.30 mirror","box white s=0.07,0.012,1.1 at=2.82,0.008,-2.30 mirror","box white s=1.0,0.012,0.07 at=2.35,0.008,2.82 mirror","box white s=1.0,0.012,0.07 at=2.35,0.008,-2.82 mirror"]
def timber(h=3.7,z=2.2): return [f"box wood s=0.22,{h},0.22 at=2.45,{h/2},{z} b=0.02 mirror",f"box wood s=0.22,{h},0.22 at=2.45,{h/2},{-z} b=0.02 mirror",f"box wood s=0.24,0.26,{2*z+0.5} at=2.45,{h},0 b=0.02 mirror",f"beam oak a=2.45,{h-0.7},{z} to=2.45,{h-0.1},{z-0.6:.2f} s=0.12 mirror",f"beam oak a=2.45,{h-0.7},{-z} to=2.45,{h-0.1},{-z+0.6:.2f} s=0.12 mirror","box oak s=5.1,0.24,0.20 at=0,3.78,0.35 b=0.02","box oak s=5.1,0.24,0.20 at=0,3.78,-0.35 b=0.02","box iron s=0.50,0.24,0.90 at=0,3.96,0 b=0.05"]
hoist=["box wood s=0.24,3.5,0.24 at=2.4,1.75,1.15 b=0.02","box oak s=0.8,0.14,0.8 at=2.4,0.07,1.15 b=0.02","beam wood a=2.55,3.0,1.15 to=-2.6,3.0,1.15 s=0.18,0.22","beam oak a=2.4,2.1,1.15 to=1.5,2.95,1.15 s=0.12","box iron s=0.10,0.30,0.24 at=-2.58,3.0,1.15"]
stand=["box oak s=0.64,0.07,0.9 at=-2.15,0.50,1.15","box oak s=0.08,0.46,0.08 at=-2.42,0.27,0.78 rep=2,0.54,0,0","box oak s=0.08,0.46,0.08 at=-2.42,0.27,1.52 rep=2,0.54,0,0"]
forge=lambda x,z:[f"box brick s=0.8,0.75,0.8 at={x},0.375,{z} b=0.02",f"box dark s=0.56,0.06,0.56 at={x},0.77,{z}",f"box ember s=0.34,0.05,0.34 at={x},0.80,{z}",f"box brick2 s=0.26,1.6,0.26 at={x+(0.3 if x>0 else -0.3)},1.4,{z}"]
anvil=lambda x,z:[f"cyl oak r=0.18 l=0.48 seg=10 rot=0,0,90 at={x},0.24,{z}",f"box iron s=0.18,0.16,0.42 at={x},0.56,{z} b=0.03",f"beam iron a={x},0.60,{z+0.2:.2f} to={x},0.60,{z+0.42:.2f} s=0.09"]
trestles=["box oak s=0.10,0.36,0.10 at=0.62,0.18,1.1 mirror","box oak s=0.10,0.36,0.10 at=0.62,0.18,-1.1 mirror"]
wbench=lambda x,z:[f"box wood s=0.62,0.08,1.7 at={x},0.84,{z} b=0.01",f"box oak s=0.08,0.80,0.08 at={x-0.22:.2f},0.40,{z-0.75:.2f} rep=2,0.44,0,0",f"box oak s=0.08,0.80,0.08 at={x-0.22:.2f},0.40,{z+0.75:.2f} rep=2,0.44,0,0",f"box iron s=0.22,0.20,0.20 at={x},0.98,{z-0.55:.2f} b=0.03",f"box cap s=0.24,0.14,0.40 at={x},0.95,{z+0.45:.2f} b=0.02",f"beam steel a={x-0.1:.2f},0.90,{z-0.1:.2f} to={x+0.12:.2f},0.90,{z+0.12:.2f} s=0.04"]
pots=["cyl white r=0.13 l=0.28 seg=10 rot=0,0,90 at=-2.40,0.14,-0.5 rep=3,0,0,0.40","cyl brass r=0.15 l=0.30 seg=10 rot=0,0,90 at=-2.40,0.15,0.9"]
T("craft","Craft bay","Everything by hand in one place: frame, body, engine, wheels and paint","","Finished",[("prep",9),("body",10),("power",7),("wheel",4),("finish",12)],420,1.15,
  [part(mark+timber()+hoist+stand+wbench(2.40,-1.0)+anvil(-2.35,-1.55)+pots)],[-1.42,-0.3,1.42,-0.6,-1.42,-1.6],
  [spot("oldcrates",-4,-1.2,0),spot("stove",-4,1.2,0),spot("bench8",4,0.2,3)])
T("prep","Frame shop","Forges and rivets the frame, then hangs axles and springs","","Chassis",[("prep",6)],380,0.9,
  [part(mark+forge(2.35,1.7)+forge(-2.35,-1.7)+anvil(2.30,-1.7)+anvil(-2.30,1.75)+["box oak s=0.5,0.06,1.6 at=2.4,0.5,-0.3","box iron s=0.08,0.08,1.5 at=2.25,0.58,-0.3 rep=3,0.13,0,0"])],[-1.42,-0.7,1.42,-0.5,-1.42,0.5],
  [spot("ashframes",-4.1,0,0),spot("coal",4,-1.4,0),spot("oldcrates",4,1.2,0)])
T("assembly","Assembly bay","Lowers the body, hangs the engine and fits the wheels","Chassis","Wheels",[("body",7),("power",5),("wheel",3)],640,0.95,
  [part(mark+timber()+hoist+stand+wbench(2.40,-1.0)+["box oak s=0.6,0.5,0.8 at=-2.35,0.25,-1.2 b=0.02"])],[-1.42,-0.3,1.42,-0.6,-1.42,-1.3],
  [spot("enginecrates",-4,0.9,0),spot("wheelstack",4,1.0,0),spot("oldcrates",-4,-1.4,0)])
T("body","Body shop","Lowers coachwork onto the frame","Chassis","Body",[("body",6)],460,0.75,
  [part(mark+timber()+wbench(2.40,-0.6)+["box paint s=0.05,0.6,1.3 at=-2.2,0.46,0.2 rot=0,0,12 rep=3,-0.13,0,0","box oak s=0.7,0.08,1.5 at=-2.25,0.10,0.2"])],[-1.42,-0.3,1.42,-0.5,-1.42,0.7],
  [spot("tubstand",-4.1,0,0),spot("planks",4,0.4,0)])
T("power","Engine shop","Chain hoist and stand for fitting engines","Body","Powertrain",[("power",5)],420,0.75,
  [part(mark+hoist+stand+wbench(2.40,-1.1),modules=[mod("en08t",-2.25,0.52,-0.9,90),mod("en08f",-2.25,0.52,-1.6,90)]),part(["box oak s=0.9,0.10,1.6 at=-2.25,0.20,-1.25"])],[-1.42,-0.3,1.42,-0.6,-1.42,-1.3],
  [spot("enginecrates",-4,0.0,0),spot("oilcans",4,1.2,0)])
T("wheel","Wheel shop","Presses on and pins a matched set of wheels","Powertrain","Wheels",[("wheel",3.5)],300,0.75,
  [part(mark+["box oak s=0.07,1.5,0.07 at=2.60,0.75,-1.6 rep=3,0,0,1.6","box wood s=0.44,0.05,3.3 at=2.60,0.26,0 rep=2,0,0.86,0"]+anvil(-2.35,1.7)+wbench(-2.40,-0.8),
    modules=[mod(["wh08a","wh08w","wh08a","wh08l"][i],2.42,0.70,-1.25+i*0.84,180) for i in range(4)])],[-1.42,-0.3,1.42,-0.4,-1.42,0.45],
  [spot("wheelstack",-4,0,0),spot("oldcrates",4,-1.2,0)])
frame=lambda z:[f"box white s=0.10,2.7,0.10 at=1.75,1.35,{z} mirror",f"box white s=3.6,0.10,0.10 at=0,2.70,{z}"]
T("finish","Paint shop","Trims the car, then builds up the paint coat by coat","Wheels","Finished",[("finish",9)],520,0.7,
  [part(mark+sum([frame(z) for z in (-2.3,2.3)],[])+["box white s=0.08,0.08,4.6 at=1.75,2.70,0 mirror","box canvas s=0.04,1.2,4.5 at=1.80,2.05,0 mirror","beam trim a=0,2.65,-1.2 to=0,2.45,-1.2 s=0.02 rep=2,0,0,2.4","lathe brass p=0,0.16;0.12,0.05;0.14,0 seg=10 rot=0,0,90 at=0,2.34,-1.2 rep=2,0,0,2.4","box lens s=0.08,0.05,0.08 at=0,2.32,-1.2 rep=2,0,0,2.4"]+pots+wbench(2.42,-0.6))],[-1.42,-2.55,1.42,-2.55,-1.42,2.55],
  [spot("oilcans",-4,-1.0,0),spot("ladder",4,0.4,0)])
T("inspect","Inspection bench","Road-tests and checks every car; faults found here are put right before the customer finds them","Finished","Finished",[("inspect",4)],340,1,
  [part(mark+wbench(2.40,0)+["box oak s=0.7,1.1,0.5 at=-2.35,0.55,-1.2 b=0.02","box white s=0.5,0.02,0.36 at=-2.35,1.12,-1.2","box oak s=0.08,1.9,0.08 at=-2.4,0.95,1.2","box slate s=0.06,0.8,1.2 at=-2.36,1.45,1.2","box white s=0.02,0.05,0.8 at=-2.32,1.65,1.2 rep=3,0,-0.16,0".replace("slate","dark")])],[-1.42,-0.3,1.42,-0.5,-1.42,0.9],
  [spot("oilcans",4,-1.3,0),spot("stool",-4,0,0)])
T("dispatch","Shed doors","Finished cars roll out to the yard, ready for sale. Needs no staff","Finished","",[],120,1,
  [part(mark+["box oak s=0.30,3.2,0.30 at=1.75,1.6,1.9 mirror b=0.02","box oak s=4.2,0.30,0.34 at=0,3.25,1.9 b=0.02","box wood s=1.55,2.9,0.08 at=2.55,1.5,2.05 rot=0,-24,0 mirror","box oak s=1.55,0.14,0.10 at=2.55,1.0,2.02 rot=0,-24,0 mirror","box oak s=1.55,0.14,0.10 at=2.55,2.3,2.02 rot=0,-24,0 mirror","box white s=2.6,0.42,0.05 at=0,3.27,1.70","box trim s=2.2,0.10,0.03 at=0,3.27,1.67","lathe brass p=0,0.13;0.10,0.05;0.14,0 seg=10 rot=0,0,90 at=1.2,2.95,1.70 mirror"])],[],
  [spot("oldcrates",-4,-1.0,0),spot("ladder",4,-1.0,0)])
for s in st:
    s["parts"]=[dict(p,shapes=[x.replace("slate","dark") for x in p["shapes"]]) for p in s["parts"]]

rigs=[
 ("robot",["box oak s=0.36,0.14,0.36 at=0,0.07,0 b=0.02","cyl iron r=0.07 l=1.6 seg=10 rot=0,0,90 at=0,0.85,0","beam iron a=0,1.55,0 to=-1.40,1.55,0 s=0.07,0.09","beam trim a=0,1.10,0 to=-0.80,1.52,0 s=0.04","beam trim a=-1.40,1.52,0 to=-1.52,0.86,0 s=0.03","cyl brass r=0.06 l=0.24 seg=10 rot=0,0,90 at=-1.53,0.78,0"]),
 ("spreader",["box oak s=2.04,0.10,0.12 at=0,2.10,0.62 rep=2,0,0,-1.24 b=0.02","box iron s=0.12,0.10,1.30 at=0,2.12,0 b=0.02","beam canvas a=0.99,2.08,0.62 to=0.99,0.42,0.62 s=0.05 mirror","beam canvas a=0.99,2.08,-0.62 to=0.99,0.42,-0.62 s=0.05 mirror"]),
 ("trolley",["cyl iron r=0.13 l=0.12 seg=12 at=0,2.80,0","box trim s=0.10,0.16,1.16 at=0,2.70,0 b=0.02"]),
 ("hook",["cyl iron r=0.09 l=0.08 seg=10 at=0,0.24,0","beam trim a=0,0.16,0 to=0.12,-0.10,0.18 s=0.035 mirror","beam trim a=0,0.16,0 to=0.12,-0.10,-0.18 s=0.035 mirror"]),
 ("runner",["box oak s=0.34,0.08,0.34 at=0.30,0.04,0","box iron s=0.10,0.34,0.12 at=0.36,0.22,0","cyl steel r=0.04 l=0.26 seg=8 at=0.16,0.42,0","box oak s=0.05,0.05,0.42 at=0.42,0.44,0"]),
 ("mast",["box oak s=0.05,0.02,0.05 at=0,0.01,0"]),("gun",["box oak s=0.02,0.02,0.02"])]

props=[]
def prop(id,w,d,shapes,modules=[]): props.append(dict(id=id,w=w,d=d,shapes=shapes,modules=modules))
prop("oldcrates",1.6,1.4,crate(-0.36,0,0,0.80,0.66,0.90,5)+crate(0.46,0,0.1,0.60,0.52,0.66,-8)+crate(-0.30,0.66,0.05,0.55,0.42,0.55,18))
prop("bench8",2.0,0.8,["box wood s=1.9,0.08,0.72 at=0,0.86,0 b=0.01","box oak s=0.09,0.82,0.09 at=0.86,0.41,0.28 rep=2,0,0,-0.56 mirror","box oak s=1.7,0.04,0.5 at=0,0.24,0","box iron s=0.20,0.22,0.24 at=-0.62,1.01,-0.16 b=0.03","box cap s=0.42,0.16,0.24 at=0.55,0.98,0.05 b=0.02","beam steel a=-0.2,0.92,-0.1 to=0.12,0.92,0.08 s=0.04","box oak s=1.8,0.70,0.05 at=0,1.40,0.33","beam steel a=-0.6,1.25,0.28 to=-0.6,1.6,0.28 s=0.04 rep=6,0.22,0,0"])
prop("stove",0.9,0.9,["cyl iron r=0.30 l=0.8 seg=12 rot=0,0,90 at=0,0.52,0","box ember s=0.20,0.12,0.03 at=0,0.40,-0.30","cyl trim r=0.07 l=3.2 seg=8 rot=0,0,90 at=0,2.5,0","box brick s=0.85,0.12,0.85 at=0,0.06,0"])
prop("coal",1.5,1.3,["box oak s=1.4,0.40,0.06 at=0,0.20,-0.60 rep=2,0,0,1.2","box oak s=0.06,0.40,1.2 at=0.68,0.20,0 mirror"]+[f"box dark s=0.34,0.28,0.34 at={x},{y},{z} rot={a},{b},0 b=0.08" for x,y,z,a,b in [(-0.4,0.3,-0.3,20,10),(0,0.36,-0.25,40,30),(0.4,0.3,-0.3,10,50),(-0.4,0.32,0.2,30,70),(0.05,0.46,0.15,15,20),(0.42,0.32,0.25,50,40)]])
prop("ashframes",1.9,3.6,["box oak s=1.5,0.12,0.14 at=0,0.06,-1.0 rep=3,0,0,1.0"],[mod("ch08l",0,-0.22,0.35),mod("ch08l",0,-0.02,0.35)])
prop("tubstand",1.95,3.6,["box oak s=1.3,0.10,0.12 at=0,0.34,-1.2 rep=3,0,0,1.2","box oak s=0.08,0.32,0.08 at=0.55,0.16,-1.2 rep=3,0,0,1.2 mirror"],[mod("cb08t",0,-0.12,0.8,0,1.6)])
prop("enginecrates",1.5,2.0,pallet(0,-0.5,1.3,0.9)+pallet(0,0.5,1.3,0.9)+["box crate s=0.05,0.5,0.9 at=0.62,0.40,0.5 mirror"],[mod("en08f",0,0.36,-0.5,90),mod("en08t",0,0.36,0.5,90)])
prop("wheelstack",1.3,2.0,["box oak s=0.08,0.08,1.9 at=0.3,0.04,0 mirror"],[mod("wh08a",-0.36+i*0.18,0.44,-0.45+0.9*(i%2),180) for i in range(5)])
prop("planks",1.0,3.0,[f"box wood s=0.24,0.05,2.8 at={-0.30+0.27*(i%3):.2f},{0.10+0.07*(i//3):.2f},{0.05*(i%2):.2f}" for i in range(11)]+["box oak s=0.9,0.08,0.10 at=0,0.04,-1.0 rep=2,0,0,2.0"])
prop("oilcans",1.3,1.0,["cyl trim r=0.24 l=0.70 seg=12 rot=0,0,90 at=-0.32,0.35,0.1","cyl cap r=0.24 l=0.70 seg=12 rot=0,0,90 at=0.24,0.35,0.15","cyl brass r=0.11 l=0.22 seg=10 rot=0,0,90 at=0.0,0.11,-0.32","beam brass a=0.06,0.16,-0.32 to=0.26,0.32,-0.32 s=0.03"])
prop("ladder",0.9,0.9,["beam oak a=-0.24,0,-0.30 to=-0.16,1.9,0 s=0.06","beam oak a=0.24,0,-0.30 to=0.16,1.9,0 s=0.06","beam oak a=-0.24,0,0.30 to=-0.16,1.9,0 s=0.05","beam oak a=0.24,0,0.30 to=0.16,1.9,0 s=0.05","box wood s=0.42,0.04,0.10 at=0,0.40,-0.24 rep=4,0,0.38,0.06"])
prop("stool",0.7,0.7,["cyl wood r=0.20 l=0.06 seg=12 rot=0,0,90 at=0,0.55,0","beam oak a=0.10,0.54,0.10 to=0.20,0,0.20 s=0.05 mirror","beam oak a=0.10,0.54,-0.10 to=0.20,0,-0.20 s=0.05 mirror"])
prop("desk",2.0,1.1,["box oak s=1.7,0.07,0.8 at=0,0.78,0 b=0.02","box oak s=0.40,0.74,0.7 at=0.60,0.37,0 b=0.01 mirror","box white s=0.42,0.02,0.32 at=-0.2,0.83,-0.05 rot=0,12,0","box green s=0.20,0.10,0.12 at=0.55,1.12,0.15 b=0.03","cyl brass r=0.03 l=0.26 seg=8 rot=0,0,90 at=0.55,0.94,0.15","box cap s=0.26,0.08,0.20 at=0.15,0.85,0.18","box leather s=0.5,0.08,0.45 at=0,0.48,-0.66","box leather s=0.5,0.55,0.07 at=0,0.78,-0.90"])
prop("shelf",3.0,0.8,["box oak s=0.08,2.1,0.6 at=1.42,1.05,0 mirror"]+[f"box wood s=2.8,0.05,0.6 at=0,{y},0" for y in (0.20,0.85,1.50,2.08)]+crate(-0.95,0.23,0,0.6,0.42,0.5)+crate(0.0,0.23,0,0.7,0.36,0.5)+["cyl brass r=0.10 l=0.24 seg=10 rot=0,0,90 at=0.75,0.35,0 rep=3,0.24,0,0","box cap s=0.5,0.26,0.4 at=-1.0,1.01,0 b=0.02","box green s=0.4,0.30,0.4 at=-0.4,1.03,0 b=0.02","cyl copper r=0.12 l=0.30 seg=10 rot=0,0,90 at=0.3,1.03,0 rep=3,0.32,0,0"]+crate(-0.7,1.53,0,0.8,0.4,0.5)+["box white s=0.5,0.16,0.4 at=0.5,1.61,0"])
# decoration per hall size: back wall z = depth, right wall x = width
def dress(w,d):
    a=[]; x=2.0; seq=["shelf","bench8","stove","shelf","ashframes2","shelf","bench8","oldcrates","shelf","planks2","shelf"]; i=0
    while x<w-2:
        n=seq[i%len(seq)]; i+=1
        if n.endswith("2"): x+=0.5; continue
        size=[p for p in props if p["id"]==n][0]; a.append(spot(n,round(x+size["w"]/2-1.2,2),round(d-size["d"]/2-0.15,2))); x+=size["w"]+1.6
    z=d-4.5
    for n in ["desk","oldcrates","shelf","oilcans","bench8","coal","shelf"]:
        size=[p for p in props if p["id"]==n][0]
        if z-size["w"]<1: break
        a.append(spot(n,round(w-size["d"]/2-0.15,2),round(z-size["w"]/2,2),1)); z-=size["w"]+1.4
    return a
worker=[part(["box tweed s=0.13,0.80,0.16 at=0.09,0.42,0 b=0.03 mirror","box trim s=0.15,0.10,0.28 at=0.09,0.05,0.04 b=0.02 mirror","box shirt s=0.42,0.58,0.26 at=0,1.08,0 b=0.07","box leather s=0.34,0.70,0.28 at=0,0.88,0.01 b=0.03","box skin s=0.22,0.24,0.22 at=0,1.52,0 b=0.06","box tweed s=0.27,0.08,0.28 at=0,1.66,0.01 b=0.03","box tweed s=0.20,0.03,0.12 at=0,1.63,0.16"])]+lab.worker[1:]
founder=[part(["box trim s=0.13,0.80,0.16 at=0.09,0.42,0 b=0.03 mirror","box leather s=0.15,0.10,0.28 at=0.09,0.05,0.04 b=0.02 mirror","box white s=0.42,0.58,0.26 at=0,1.08,0 b=0.07","box cap s=0.36,0.46,0.28 at=0,1.08,0 b=0.04","box skin s=0.22,0.24,0.22 at=0,1.52,0 b=0.06","box trim s=0.17,0.04,0.03 at=0,1.47,0.11","cyl trim r=0.19 l=0.03 seg=12 rot=0,0,90 at=0,1.64,0","cyl trim r=0.125 l=0.16 seg=12 rot=0,0,90 at=0,1.71,0"])]+[dict(p,shapes=[s.replace("shirt","white") for s in p["shapes"]]) for p in lab.worker[1:]]
carrier=[part(["box oak s=0.12,0.10,2.6 at=0.30,0.21,0 b=0.01 mirror","box wood s=0.85,0.08,0.20 at=0,0.29,1.05","box wood s=0.85,0.08,0.20 at=0,0.29,-1.05","cyl iron r=0.10 l=0.06 seg=10 at=0.40,0.15,1.05 mirror","cyl iron r=0.10 l=0.06 seg=10 at=0.40,0.15,-1.05 mirror"])]
def F(name,dr): return dict(stations=st,worker=worker,founder=founder,carrier=carrier,rigs=[dict(id=a,shapes=b) for a,b in rigs],props=props,dressing=dr)
json.dump(F("",[]),open(out+"/game_factory.json","w",newline="\n"),indent=1)

# ================= company, market and rivals. Money in dollars of the period, time in days (3 s at normal speed)
halls=[dict(name="Garage",width=10,depth=6,cost=0,rent=25,floor="canvas",tip="A rented shed behind the house"),
 dict(name="Workshop",width=14,depth=10,cost=1400,rent=60,floor="wood",tip="Room for separate frame, assembly and paint shops"),
 dict(name="Works",width=20,depth=12,cost=3600,rent=130,floor="concrete",tip="Room for a full line of specialised shops"),
 dict(name="Factory",width=26,depth=16,cost=8500,rent=260,floor="concrete",tip="Room for parallel lines")]
for h in halls: h["dressing"]=dress(h["width"]*2,h["depth"]*2)
game=dict(startYear=1908,startMonth=3,cash=2600,ticksPerDay=60,moveSpeed=3.6,components=stats,halls=halls,
 grades=[dict(name="Economy",tip="Cheapest supplier. Wears out sooner",cost=0.80,reliability=-0.13,finish=-0.08,comfort=-0.05,work=0.95,faults=1.35),
         dict(name="Standard",tip="Sound trade quality",cost=1.0,reliability=0,finish=0,comfort=0,work=1.0,faults=1.0),
         dict(name="Fine",tip="Selected materials, closely fitted",cost=1.30,reliability=0.07,finish=0.15,comfort=0.08,work=1.15,faults=0.8)],
 tests=[dict(name="Drawing board only",tip="Straight into production. Teething troubles go to the customers",days=4,cost=40,reliability=-0.08),
        dict(name="Road trials",tip="Two weeks on country roads",days=8,cost=130,reliability=0),
        dict(name="Endurance trials",tip="Drive it until it breaks, then mend the design",days=26,cost=320,reliability=0.07)],
 paces=[dict(name="Careful",tip="Slower, with fewer mistakes",speed=0.82,faults=0.55),dict(name="Normal",tip="A fair day's work",speed=1.0,faults=1.0),dict(name="Rushed",tip="Faster, with twice the mistakes",speed=1.22,faults=2.0)],
 segments=[
  dict(id="thrift",name="Thrifty buyers",icon="purse",tip="Farmers and shopkeepers buying their first motor car. Price first, then whether it keeps running",buyers=17,growth=0.026,budget=640,sense=6.4,want=0.36,reliability=0.40,performance=0.10,comfort=0.10,finish=0.05,room=0.35),
  dict(id="trade",name="Doctors and trades",icon="bag",tip="They earn a living with it, so it must start every morning",buyers=11,growth=0.020,budget=1050,sense=5.0,want=0.45,reliability=0.42,performance=0.18,comfort=0.17,finish=0.08,room=0.15),
  dict(id="wealth",name="Well-to-do",icon="hat",tip="Comfort, finish and speed. A low price does not impress them",buyers=7,growth=0.016,budget=2500,sense=4.6,want=0.60,reliability=0.15,performance=0.22,comfort=0.30,finish=0.28,room=0.05)],
 rivals=[
  dict(id="harrow",name="Harrow & Sons",motto="Motors for everyman",color="B8642C",cash=2600,capacity=5,lean=0,grades=[0,1],names=["Plover","Wren","Swift","Lark","Starling","Rook"],modules="ch08l fr08b cb08r rr08d en08s gr08t lp08o bp08i wh08a".split(),paint="black",paint2="black"),
  dict(id="belmont",name="Belmont Carriage Company",motto="Coachbuilders since 1871",color="6E3A6E",cash=6500,capacity=3,lean=2,grades=[1,2],names=["Regent","Consul","Sovereign","Ambassador","Chancellor","Viceroy"],modules="ch08h fr08l cb08c rr08r en08f gr08b lp08a bp08b wh08l".split(),paint="maroon",paint2="black")],
 people=["Ada Marsh","Tom Birch","Will Garrow","Ned Pike","Rose Calder","Ivor Lund","Sam Tully","Edith Frome","Jack Orrin","Bert Sallow","Maud Hollis","Frank Weir","Percy Dunn","Clara Voss","Hugh Tamar","Olive Reed","Alf Bramble","George Nash","Nell Archer","Walt Kemp","Dora Finch","Amos Quill","Harry Stroud","Ida Lowe","Joe Cutler","Mabel Thorne","Reg Hobb","Stan Eddy","Vera Lyle","Oscar Penn"])
json.dump(game,open(out+"/game.json","w",newline="\n"),indent=1)
print(len(mods),"game modules,",len(st),"stations")
