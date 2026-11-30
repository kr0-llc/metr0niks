import bpy, math, sys, os
from mathutils import Vector
T="/home/kr0/Developer/Metr0niks/unity/Assets/Frame_M_BW/Textures/"
OUT=sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath="/home/kr0/Developer/Metr0niks/unity/Assets/Frame_M_BW/Meshes/Frame_M_BW.fbx")
def tex(name):
    for k,v in [("balistic","Ballistic_Weapons_BaseColor.png"),("cabin","Frame_Cabine_BaseColor.png"),("armor","Plates_M_Woodland_Camo.png"),("plate","Plates_M_Woodland_Camo.png"),("frame","Frame_Basic_BaseColor.png")]:
        if k in name.lower(): return T+v
    return None
for m in bpy.data.materials:
    p=tex(m.name); print("MAT",m.name,p)
    m.use_nodes=True; nt=m.node_tree
    bsdf=[n for n in nt.nodes if n.type=='BSDF_PRINCIPLED']
    if p and bsdf:
        im=nt.nodes.new('ShaderNodeTexImage'); im.image=bpy.data.images.load(p)
        nt.links.new(im.outputs[0],bsdf[0].inputs['Base Color'])
        bsdf[0].inputs['Metallic'].default_value=0.2; bsdf[0].inputs['Roughness'].default_value=0.6
meshes=[o for o in bpy.data.objects if o.type=='MESH']
print("MESHES",[o.name for o in meshes])
bpy.context.view_layer.update()
mn=Vector((1e9,)*3); mx=Vector((-1e9,)*3)
for o in meshes:
    for c in o.bound_box:
        w=o.matrix_world@Vector(c); mn=Vector(map(min,mn,w)); mx=Vector(map(max,mx,w))
ctr=(mn+mx)/2; size=max(mx-mn); print("BOX",mn,mx)
sc=bpy.context.scene; sc.render.engine='BLENDER_EEVEE' if 'BLENDER_EEVEE' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
sc.render.resolution_x=900; sc.render.resolution_y=1100
w=bpy.data.worlds.new("w"); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(0.9,0.9,0.88,1); w.node_tree.nodes['Background'].inputs[1].default_value=1.0
for rot,e in [((50,0,30),3),((60,0,-120),1.5)]:
    l=bpy.data.lights.new("s",'SUN'); l.energy=e; lo=bpy.data.objects.new("s",l); lo.rotation_euler=[math.radians(a) for a in rot]; sc.collection.objects.link(lo)
cam=bpy.data.cameras.new("c"); cam.type='ORTHO'; cam.ortho_scale=size*1.15
co=bpy.data.objects.new("c",cam); sc.collection.objects.link(co); sc.camera=co
# detect forward: assume -Y forward (Blender FBX import); views
for name,ang in [("front",0),("q34",35),("side",90),("back",180)]:
    a=math.radians(ang); d=size*3
    co.location=ctr+Vector((math.sin(a)*d,-math.cos(a)*d,size*0.15))
    dirv=ctr-co.location; co.rotation_euler=dirv.to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=f"{OUT}/{name}.png"; bpy.ops.render.render(write_still=True)
