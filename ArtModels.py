"""Rebuild the original low-poly meshes with Blender in background mode."""
import math
import sys
from pathlib import Path

import bmesh
import bpy

OUT = Path(__file__).resolve().parent / "Assets" / "Resources" / "Models"
TARGETS = set(sys.argv[sys.argv.index("--") + 1:]) if "--" in sys.argv else set()

def compact_obj(path):
    lines = []
    for line in path.read_text().splitlines():
        if line.startswith(("v ", "vn ")):
            field, *values = line.split()
            values = [value.rstrip("0").rstrip(".") if "." in value else value for value in values]
            line = " ".join([field, *values])
        if line and not line.startswith("#"):
            lines.append(line)
    path.write_text("\n".join(lines) + "\n")


def finish(name, vertices, faces, bevel=0):
    if TARGETS and name not in TARGETS:
        return
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    if name in {"tire", "plate"}:
        editable = bmesh.new()
        editable.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
        editable.to_mesh(mesh)
        editable.free()
    part = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(part)
    bpy.context.view_layer.objects.active = part
    part.select_set(True)
    if bevel:
        mod = part.modifiers.new("Chamfer", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        normals = part.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
    path = OUT / f"{name}.obj"
    bpy.ops.wm.obj_export(filepath=str(path), export_selected_objects=True,
                          export_materials=False, forward_axis="NEGATIVE_Z", up_axis="Y")
    compact_obj(path)

def rings(name, sections, sides=8, bevel=.025):
    verts = [(rx*math.cos(2*math.pi*i/sides + math.pi/8), ry*math.sin(2*math.pi*i/sides + math.pi/8), z)
             for z,rx,ry in sections for i in range(sides)]
    faces = [tuple(reversed(range(sides)))]
    for ring in range(len(sections)-1):
        for i in range(sides):
            a,b = ring*sides+i,ring*sides+(i+1)%sides
            faces.append((a,b,b+sides,a+sides))
    faces.append(tuple(range(len(verts)-sides,len(verts))))
    finish(name,verts,faces,bevel)

finish("panel", [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),
                 (-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)],
       [(3,2,1,0),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7),(4,5,6,7)], .15)
rings("torso", [(-1,.66,.78),(-.55,.86,.87),(.51,1,.93),(.8,.74,.77)])
rings("limb", [(-1,.68,.69),(-.70,.81,.83),(.67,1,1),(1,.78,.81)])
rings("helmet", [(-1,.78,.8),(-.67,1,1),(.24,1,.98),(.72,.81,.86),(1,.44,.49)], 12)
rings("head", [(-1,.58,.68),(-.53,.85,.92),(.46,1,1),(.83,.78,.84),(1,.48,.51)], 9)
rings("barrel", [(-1,.85,.85),(-.84,1,1),(.88,1,1),(1,.85,.85)], 10)
rings("bush", [(-1,.28,.37),(-.44,.83,.84),(.24,1,.9),(.72,.63,.77),(1,.25,.31)], 7, 0)


def tire():
    # The axle is parallel to Blender Y, which exports as Unity Z.
    sectors, profile = 14, [(.80,-.31),(1,-.21),(1,.21),(.80,.31),(.56,.25),(.56,-.25)]
    points = [(r*math.cos(2*math.pi*i/sectors), depth, r*math.sin(2*math.pi*i/sectors))
              for r,depth in profile for i in range(sectors)]
    faces = []
    for ring in range(len(profile)):
        start, following = ring*sectors, (ring+1)%len(profile)*sectors
        for i in range(sectors):
            j = (i+1)%sectors
            faces.append((start+i, following+i, following+j, start+j))
    finish("tire", points, faces)


def plate():
    outline = [(-.56,-1),(.56,-1),(.90,-.68),(1,.48),(.70,1),(-.70,1),(-1,.48),(-.90,-.68)]
    points = [(x,-depth,z) for depth in (-.22,.22) for x,z in outline]
    faces = [tuple(reversed(range(8))),tuple(range(8,16))]
    for i in range(8):
        j = (i+1)%8
        faces.append((i,j,8+j,8+i))
    finish("plate", points, faces, .07)


tire()
plate()


# Tapered equipment shell, shared by the operator, weapons and cargo terminal.
rings("cowl", [(-1, .84, .83), (-.62, 1, 1), (.48, .98, .93), (1, .59, .66)], 8, .075)
rings("grip", [(-1, .63, .73), (-.63, .86, 1), (.48, 1, .85), (1, .75, .70)], 6, .043)

rings("turbine", [(-1, .84, .84), (-.68, 1, 1), (.59, 1, 1), (.82, .76, .76), (1, .38, .38)], 12, .028)

rings("insulator", [(-1, .61, .61), (-.76, 1, 1), (-.51, .62, .62), (-.26, 1, 1), (0, .62, .62),
                    (.25, 1, 1), (.51, .62, .62), (.76, 1, 1), (1, .70, .70)], 10, .02)
