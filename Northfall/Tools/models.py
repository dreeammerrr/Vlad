"""Rebuild original meshes with python3 and numpy. Positions in Unity metres."""
from art import *
import numpy as np, random
from math import sin,cos,pi
A=lambda v:np.array(v,dtype=float)
def unit(v):return v/max(.000001,np.linalg.norm(v))
X,Y,Z=np.eye(3)
random.seed(43)
parts={};boxes=[]
def end(name):
 write(name,parts,boxes=boxes);parts.clear();boxes.clear()
def face(mat,ps,uv=None,norms=None):
 ps=list(map(A,ps))
 V,I=parts.setdefault(mat,([],[]));k=len(V)
 if uv is None:
  a=np.linalg.norm(ps[1]-ps[0])*.65;b=np.linalg.norm(ps[-1]-ps[0])*.65
  uv=[(0,0),(a,0),(a,b),(0,b)]
 normal=unit(np.cross(ps[1]-ps[0],ps[2]-ps[0]))
 for i,p in enumerate(ps):V.append((*p,*(norms[i] if norms is not None else normal),*uv[i]))
 for i in range(2,len(ps)):I.extend([k,k+i-1,k+i])
def lathe(mat,p,axis,profile,sides=12,ratio=1,tile=1):
 d=unit(A(axis));p=A(p);r=unit(np.cross(d,X if abs(d[0])<.9 else Y));s=np.cross(d,r)
 def point(i):return r*cos(2*pi*i/sides)+s*ratio*sin(2*pi*i/sides)
 for i in range(sides):
  a,b=point(i),point(i+1)
  for (h,w),(j,t) in zip(profile,profile[1:]):
   v=p+d*h;u=p+d*j
   k=(j-h);q=t-w
   n=unit(a*k-d*q);m=unit(b*k-d*q)
   ua=i/sides;ub=(i+1)/sides
   face(mat,[v+a*w,v+b*w,u+b*t,u+a*t],[(ua,h*tile),(ub,h*tile),(ub,j*tile),(ua,j*tile)],[n,m,m,n])
def rod(mat,p,q,r,s=8,t=None):
 delta=A(q)-p;h=np.linalg.norm(delta);t=t or r
 lathe(mat,p,delta,[(0,r*.002),(0,r),(h,t),(h,t*.002)],s)
def beam(mat,p,q,width,depth=None,edge=.13):
 p=A(p);q=A(q);d=unit(q-p);r=unit(np.cross(d,Z if abs(d[2])<.99 else Y));u=np.cross(d,r)
 a=width*.5;b=(depth or width)*.5;e=min(a,b)*edge
 poly=[r*x+u*y for x,y in [(a-e,b),(-a+e,b),(-a,b-e),(-a,-b+e),(-a+e,-b),(a-e,-b),(a,-b+e),(a,b-e)]]
 for i,v in enumerate(poly):
  w=poly[(i+1)%8];face(mat,[p+v,p+w,q+w,q+v])
 for c,loop in [(p,poly[::-1]),(q,poly)]:face(mat,[c+v for v in loop],[(np.dot(r,v),np.dot(u,v)) for v in loop])
def hit(p,size):boxes.append((*p,*size))
# Fir with bowed branches and cropped needle atlas.
for far in [False,True]:
 lathe('Bark',(0,0,0),Y,[(-.45,.41),(.2,.26),(2.2,.19),(6,.13),(10.6,.02)],6 if far else 11)
 for layer in range(8 if far else 15):
  f=layer/(8 if far else 15);h=1.5+f*9.3
  for i in range(5 if far else 8):
   a=layer*1.83+i*2*pi/(5 if far else 8)+random.uniform(-.2,.2)
   d=X*sin(a)+Z*cos(a);r=np.cross(Y,d)
   length=(2.65-2.27*f)*random.uniform(.88,1.14)
   p=Y*(h+random.uniform(-.24,.24));q=p+d*length+Y*(f*1.35-.56)
   if not far:rod('Bark',p,q-.33*d,.047*(1-.65*f),5,.006)
   for section in range(1 if far else 3):
    start=p+(q-p)*section/4
    tip=start+(q-p)*(.99 if far else .55)+.23*Y
    width=(.42+length*.22)*(1.55 if far else 1)
    for b in ([.65] if far else [-.58,.72]):
     v=(r*cos(b)+Y*sin(b))*width
     face('Needle',[start-v,start+v,tip+v,tip-v],[(.63,.15),(.986,.15),(.986,.565),(.63,.565)])
 end('FirFar' if far else 'Fir')
# Timber kits share a 3 m grid. Edges are bevelled. Bottom pivot at support plane.
for shape in ['Deck','Roof','Wall','Gate']:
 if shape in ['Deck','Roof']:
  top=.32 if shape=='Deck' else .17
  for i in range(13):
   z=(i-6)*3/13
   beam('Timber',(-1.5,top-.039,z),(1.5,top-.039,z),.078,.228)
  for x in [-1.34,0,1.34]:
   beam('Timber',(x,(top-.08)/2,-1.47),(x,(top-.08)/2,1.47),.17,top-.08)
   if shape=='Deck':
    for z in [-1.34,1.34]:rod('Bark',(x,-1.5,z),(x,.23,z),.16)
  hit((0,(top-.28)*.5,0),(3,top+.28,3)) if shape=='Deck' else hit((0,.085,0),(3,.17,3))
 else:
  gate=shape=='Gate'
  for i in range(16):
   x=(i-7.5)*3/16
   beam('Timber',(x,2.14 if gate and abs(x)<.56 else 0,0),(x,2.7,0),.184,.105)
  for x in ([-1.42,-.61,.61,1.42] if gate else [-1.42,1.42]):
   beam('Bark',(x,0,.048),(x,2.7,.048),.135)
  for y in [2.55,2.17] if gate else [.18,2.52]:
   beam('Bark',(-1.49,y,-.066),(1.49,y,-.066),.115)
  if gate:
   for x in [-1.03,1.03]:hit((x,1.35,0),(.94,2.7,.2))
   hit((0,2.42,0),(1.12,.56,.2))
  else:
   beam('Bark',(-1.38,.26,-.068),(1.38,2.46,-.068),.113)
   hit((0,1.35,0),(3,2.7,.21))
 end(shape)
# Abandoned pump house with open bays, window bands and bracing.
for side in [-1,1]:
 x=side*5
 for z in [-6,-3,0,3,6]:
  beam('Rust',(x,-1,z),(x,4.5,z),.25)
  beam('Rust',(x,4.3,z),(0,6.1,z),.21)
  beam('Rust',(x,3,z),(x*.7,4.6,z),.15)
 for y,t in [(.65,2.3),(3.72,1.25)]:
  beam('Cement' if y<1 else 'Rust',(x,y,-6),(x,y,6),.21,t)
  hit((x,y,0),(.23,t,12))
 for z in np.arange(-5.4,6,.6):
  if random.random()>.19:rod('Rust',(x,1.65,z),(x,3.35,z),.038,6)
 for z in [-6,6]:
  beam('Cement',(side*1.9,1.63,z),(x,1.63,z),4.45,.23)
  hit((3.45*side,1.63,z),(3.1,4.45,.25))
 for i in range(15):
  if (side,i) in [(-1,4),(-1,5),(1,12)]:continue
  z=-5.95+i*.85
  beam('Rust',(x*1.07,4.39,z),(0,6.17,z),.105,.87)
for z in [-6,6]:
 beam('Rust',(-5,4.11,z),(5,4.11,z),.84,.22)
 hit((0,4.13,z),(10,.84,.27))
 for i in range(-4,5):beam('Rust',(i,4.45,z),(i,6.13-.36*abs(i),z),.98,.16)
hit((0,5.25,0),(10,.2,12))
end('Depot')
lathe('Cement',(0,0,0),Y,[(-2,1.35),(1,1.35),(1.2,1.1),(2,1.1)],24)
lathe('Rust',(0,0,0),Y,[(1.8,1.14),(2,1.22),(2.25,1.1),(18,.62),(18.1,.7),(18.29,.7),(18.29,.54),(17,.5)],26)
for y in [3,6,9,12,15]:
 r=1.25-y*.032
 lathe('Cement',(0,0,0),Y,[(y,r),(y+.13,r)],22)
for x in [-.27,.27]:rod('Rust',(x,0,-1.42),(x,18,-1),.062)
for i in range(42):rod('Rust',(-.27,i*.42,-1.42+i*.01),(.27,i*.42,-1.42+i*.01),.035)
hit((0,8,0),(2.3,20,2.3))
end('Stack')
lathe('Rust',(0,0,0),Y,[(-1,2.6),(.2,2.6),(.24,2.48),(6,2.48),(6.16,2.59),(6.27,2.48),(6.86,.51),(7,.5),(7,.001)],32)
for y in [1.55,3.15,4.75]:lathe('Cement',(0,0,0),Y,[(y,2.49),(y+.06,2.54),(y+.14,2.49)],32)
for i in range(16):
 a=i*pi/8;d=X*sin(a)+Z*cos(a);rod('Rust',d*2.35+6.22*Y,d*2.35+7.13*Y,.034)
lathe('Rust',(0,0,0),Y,[(7.08,2.37),(7.17,2.37)],32)
rod('Rust',(0,1,-1.8),(0,1,-3.3),.25,14)
rod('Rust',(0,1,-3.3),(0,-.8,-3.3),.25,14)
hit((0,3,0),(4.7,7,4.7))
end('Silo')
# Four ducted rotors, landing struts, sensor turret.
lathe('Alloy',(0,0,0),Y,[(-.15,.01),(-.12,.3),(-.05,.41),(.12,.38),(.21,.23),(.22,.01)],12,1.22)
for side in [-1,1]:
 for z in [-1,1]:
  p=A([side*.54,.06,z*.48])
  rod('Alloy',(0,0,0),p,.084)
  lathe('Rust',p,Y,[(-.05,.29),(.076,.29),(.076,.275),(-.05,.275),(-.05,.29)],24)
  rod('Alloy',p-Y*.065,p+Y*.09,.061)
  rod('Alloy',p*.45,p*.65-Y*.31,.027)
 rod('Alloy',(side*.35,-.27,-.37),(side*.35,-.27,.37),.026)
lathe('Alloy',(0,-.035,.33),Z,[(0,.15),(.12,.14),(.155,.12),(.16,.01)])
rod('Signal',(0,-.035,.485),(0,-.035,.514),.089,20)
end('Warden')
for i in range(3):
 d=X*sin(i*2*pi/3)+Z*cos(i*2*pi/3)
 beam('Alloy',d*.021,d*.261,.061,.014)
end('Rotor')
# Gloved fingers follow a power grip. Sleeve, wrist and finger joints use swept profiles.
def link(m,p,q,w,ratio=1):
 h=np.linalg.norm(A(q)-p)
 lathe(m,p,A(q)-p,[(-.6*w,.12*w),(-.41*w,.77*w),(0,w),(h,.94*w),(h+.48*w,.56*w),(h+.56*w,.1*w)],10,ratio,9)
lathe('Cloth',(.035,-.028,-.057),(.28,-.35,-1),[(0,.038),(.034,.041),(.04,.056),(.066,.06),(.081,.054),(.1,.065),(.14,.059),(.32,.08),(.44,.082),(.57,.094)],18,1,6)
link('Glove',(.03,-.022,-.075),(.036,.001,.012),.029,1.7)
link('Glove',(.01,-.02,-.052),(.011,.005,.008),.024,1.43)
for i in range(4):
 y=.033-i*.023
 v=[(.043,y,-.01),(.03,y,.026),(.0,y,.041),(-.024,y,.024),(-.023,y,.005)]
 for a,b in zip(v,v[1:]):link('Glove',a,b,.0127-.0004*i)
for p,q in [((.014,.018,-.044),(-.026,.028,-.016)),((-.026,.028,-.016),(-.031,.02,.023)),((-.031,.02,.023),(-.005,.014,.036))]:link('Glove',p,q,.015)
lathe('Alloy',(.037,-.031,-.066),(.28,-.35,-1),[(.012,.041),(.013,.045),(.032,.045),(.035,.041)],16)
end('Grip')
