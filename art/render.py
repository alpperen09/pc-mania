import bpy as b,os,math as m
from mathutils import Vector
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=12
s.cycles.use_denoising=True
s.cycles.max_bounces=4
s.render.resolution_x=640
s.render.resolution_y=480
s.render.resolution_percentage=100
s.render.film_transparent=True
s.world=b.data.worlds.new('Studio')
s.world.color=(.21,.24,.33)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
s.view_settings.exposure=.45
def mat(col,metal=.7,rough=.27,glow=0):
 a=b.data.materials.new('Finish');a.use_nodes=True
 n=a.node_tree.nodes.get('Principled BSDF');n.inputs['Base Color'].default_value=(*col,1)
 n.inputs['Metallic'].default_value=metal;n.inputs['Roughness'].default_value=rough
 n.inputs['Emission Color'].default_value=(*col,1);n.inputs['Emission Strength'].default_value=glow
 return a
silver=mat((.45,.50,.59));black=mat((.012,.018,.033));gun=mat((.06,.078,.11));gold=mat((.9,.47,.065));dark=mat((.004,.005,.009),0,.6);pcb=mat((.01,.048,.053));white=mat((.8,.84,.91))
def finish(o,a,r):
 o.data.materials.append(a)
 if r:
  mod=o.modifiers.new('Edge','BEVEL');mod.width=r;mod.segments=4
  o.modifiers.new('Normals','WEIGHTED_NORMAL')
 return o
def box(x,y,z,w,d,h,a=black,r=.02,angle=0):
 b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=b.context.object
 o.dimensions=w,d,h;b.ops.object.transform_apply(location=False,rotation=False,scale=True);o.rotation_euler.z=angle
 return finish(o,a,min(r,w*.45,d*.45,h*.45))
def disk(x,y,z,rad,h,a):
 b.ops.mesh.primitive_cylinder_add(vertices=64,radius=rad,depth=h,location=(x,y,z));return finish(b.context.object,a,min(.016,h*.28))
def point(o):
 o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(pos,col,power,size):
 b.ops.object.light_add(type='AREA',location=pos);o=b.context.object;o.data.color=col;o.data.energy=power;o.data.shape='DISK';o.data.size=size;point(o)
def pins(n,start,y,w,z):
 for i in range(n):
  if i!=int(n*.32):box(start+w*i,y,z,w*.65,.21,.025,gold,0)
def cpu():
 box(0,0,-.11,3,3,.18,pcb,.08)
 box(0,0,-.205,2.95,2.95,.04,gold)
 for k in range(4):
  for i in range(18):
   x=i*.145-1.23;y=1.39
   box(x if k<2 else y*(-1)**k,y*(-1)**k if k<2 else x,.01,.072,.072,.055,gold,.01)
 box(0,0,.015,2.63,2.63,.1,black)
 box(0,0,.09,2.58,2.58,.13,silver,.055)
 box(0,0,.18,2.32,2.32,.17,accent,.08)
 box(0,0,.28,2.21,2.21,.10,gun,.05)
 box(0,0,.34,2.05,2.05,.042,black,.02)
 for i in range(7):
  box(-.7+i*.23,.86,.37,.15,.032,.01,silver,0)
 b.ops.object.text_add(location=(0,0,.37));o=b.context.object;o.data.body='CPU';o.data.size=.61;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.materials.append(white)
def gpu():
 box(0,0,-.26,5.6,2.48,.15)
 for i in range(66):box(-2.72+i*.083,0,-.025,.04,2.4,.39,gun,.005)
 box(-.7,-1.31,-.26,3.02,.34,.065,black);pins(34,-2.115,-1.38,.086,-.22)
 box(-2.89,0,-.05,.12,2.96,.92,silver)
 box(0,0,.23,5.68,2.46,.18,gun,.085)
 box(0,-1.22,.2,5.25,.04,.058,accent)
 for x in [-1.36,1.36]:
  disk(x,0,.34,1.185,.1,black);disk(x,0,.395,1.10,.025,accent);disk(x,0,.42,1.065,.045,dark)
  for j in range(13):
   a=j*m.tau/13
   box(x+.67*m.cos(a),.67*m.sin(a),.49,.676,.212,.088,gun,.041,a+.43)
  disk(x,0,.54,.365,.17,black);disk(x,0,.636,.26,.032,silver);disk(x,0,.657,.228,.021,gun)
  disk(x,0,.67,.103,.014,accent)
 for i in [-1,1]:
  for j in [-1,1]:disk(i*2.64,j*1.03,.337,.063,.037,silver)
def ram():
 for i in [-1,1]:
  y=i*.85;z=i*.16
  box(0,y,z,5.8,1.51,.1,black)
  pins(62,-2.76,y-.63,.09,z+.053)
  box(0,y+.08,z+.09,5.84,1.2,.13,gun)
  box(0,y+.13,z+.17,5.46,.84,.08,black)
  for j in range(8):
   box(-2.34+j*.67,y+.11,z+.245,.55,.70,.11,gun)
   box(-2.34+j*.67,y+.11,z+.306,.47,.61,.023,black)
  box(0,y+.656,z+.246,5.64,.106,.17,accent,.035)
def ssd():
 box(0,0,0,5.6,1.92,.11,pcb)
 for i in range(29):
  if i not in [5,6]:box(-2.68,-.87+i*.062,.065,.24,.033,.025,gold,0)
 for x in [-1.86,-.49,.88]:
  box(x,0,.14,1.23,1.54,.16,gun)
  box(x,0,.235,1.14,1.44,.04,black)
  for j in range(3):box(x-.19,.45-j*.092,.261,.49,.023,.01,silver,0)
  box(x,.45-.34,.26,.87,.036,.01,accent,0)
 box(1.99,0,.18,.81,.8,.21,silver)
 for k in [-1,1]:
  for j in range(6):box(1.65+j*.13,k*.66,.11,.073,.21,.089,gold)
 disk(2.69,0,.067,.208,.04,gold);disk(2.69,0,.096,.149,.04,black)
for i,(func,color,extent,view) in enumerate([(cpu,(.025,.34,1),5.37,(-4,-6,7)),(gpu,(.49,.14,1),6.93,(-3,-7,10)),(ram,(.04,.92,.61),7.28,(-3,-7,9)),(ssd,(1,.39,.05),6.55,(-4,-6,9))]):
 b.ops.object.select_all(action='SELECT');b.ops.object.delete()
 accent=mat(color,.25,.23,1.65);func()
 b.ops.object.camera_add(location=view);cam=b.context.object;point(cam);cam.data.type='ORTHO';cam.data.ortho_scale=extent;s.camera=cam
 lamp((-3,1,6),(.92,.96,1),530,4);lamp((3,-4,5),(.78,.87,1),340,3)
 lamp((2,3,1.5),color,750,3);lamp((-4,-3,1),color,390,3)
 s.render.filepath=os.path.join(os.path.dirname(__file__),str(i)+'.png')
 b.ops.render.render(write_still=True)
