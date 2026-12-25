# Kit modellerinin önizlemesi (#194): FBX'i oyundaki dokularıyla açar, aynı açıdan resmini çeker.
#   blender -b --factory-startup -P onizle.py -- <işler.json>
# işler.json: [{"cikti": "x.png", "modeller": ["yol/A.fbx", ...], "az": 30, "el": 18, "en": 1400, "boy": 780, "aralik": 0.3}]
# az: ön yüzden (−Y) sağa doğru derece, eksi değer soldan bakar. Malzeme adı Textures/<ad>.png ile eşleşir.
import bpy, sys, os, json, math
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
KIT = os.path.normpath(os.path.join(HERE, ".."))
TEX = os.path.join(KIT, "Textures")
SPEC = {}
for _f in ("kit_materials.json", "street_materials.json"):
    with open(os.path.join(KIT, _f), encoding="utf-8") as f:
        for s in json.load(f)["materials"]:
            SPEC[s["name"]] = s


def _img(path, data=False):
    im = bpy.data.images.load(path, check_existing=True)
    if data:
        im.colorspace_settings.name = "Non-Color"
    return im


def malzeme(m):
    ad = m.name.split(".")[0]
    s = SPEC.get(ad, {})
    # Pişmiş malzeme: Kit_B_<Ad> → Textures/Bake/<Ad>.png; çamaşır makinesi: Kit_Washer_X → Washer_X.png
    kisa = ad[6:] if ad.startswith("Kit_B_") else ad[4:] if ad.startswith("Kit_Washer") else None
    pis = os.path.join(TEX, "Bake", kisa + ".png") if ad.startswith("Kit_B_") else os.path.join(TEX, (kisa or "yok") + ".png")
    doku, kat = (pis, 1.0) if kisa else (os.path.join(TEX, ad + ".png"), 2.0 / s.get("meters", 1.0))
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out, b = nt.nodes.new("ShaderNodeOutputMaterial"), nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(b.outputs[0], out.inputs[0])
    c = s.get("color", [0.8, 0.8, 0.8])
    # Unity renkleri sRGB: Blender doğrusal bekler.
    b.inputs["Base Color"].default_value = [x ** 2.2 for x in c] + [1]
    b.inputs["Roughness"].default_value = 1 - s.get("smoothness", 0.5)
    b.inputs["Metallic"].default_value = s.get("metallic", 0)
    if s.get("kind") == "emit":
        b.inputs["Emission Color"].default_value = [x ** 2.2 for x in c] + [1]
        b.inputs["Emission Strength"].default_value = min(2.5, s.get("emission", 1))
    if s.get("kind") == "glass":
        b.inputs["Alpha"].default_value = 0.35
    if not os.path.exists(doku):
        return
    uv, mp = nt.nodes.new("ShaderNodeUVMap"), nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (kat, kat, 1)
    nt.links.new(uv.outputs[0], mp.inputs[0])

    def tex(p, data):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = _img(p, data)
        nt.links.new(mp.outputs[0], t.inputs[0])
        return t

    nt.links.new(tex(doku, False).outputs[0], b.inputs["Base Color"])
    kok = doku[:-4]
    for alt in (kok, kok.replace("Mint", "Cozy").replace("Sky", "Cozy").replace("Butter", "Cozy").replace("Pink", "Cozy")):
        if os.path.exists(alt + "_M.png"):
            t = tex(alt + "_M.png", True)
            sep = nt.nodes.new("ShaderNodeSeparateColor")
            nt.links.new(t.outputs[0], sep.inputs[0])
            nt.links.new(sep.outputs[0], b.inputs["Metallic"])
            inv = nt.nodes.new("ShaderNodeInvert")
            nt.links.new(t.outputs[1], inv.inputs[1])
            nt.links.new(inv.outputs[0], b.inputs["Roughness"])
            if os.path.exists(alt + "_N.png"):
                n = nt.nodes.new("ShaderNodeNormalMap")
                nt.links.new(tex(alt + "_N.png", True).outputs[0], n.inputs[1])
                nt.links.new(n.outputs[0], b.inputs["Normal"])
            break


def isik():
    sc = bpy.context.scene
    w = bpy.data.worlds.new("w")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.80, 0.79, 0.78, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.75
    for rot, e, a in (((48, 0, 35), 2.6, 12), ((55, 0, -60), 0.7, 40)):
        l = bpy.data.lights.new("s", "SUN")
        l.energy, l.angle = e, math.radians(a)
        o = bpy.data.objects.new("s", l)
        o.rotation_euler = [math.radians(q) for q in rot]
        sc.collection.objects.link(o)


def is_(j):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    isik()
    x, hepsi = 0.0, []
    az, el = math.radians(j.get("az", 28)), math.radians(j.get("el", 16))
    sira = Vector((math.cos(az), math.sin(az), 0))
    for yol in j["modeller"]:
        once = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=yol)
        yeni = [o for o in bpy.data.objects if o not in once]
        bpy.context.view_layer.update()
        ko = [o.matrix_world @ Vector(c) for o in yeni if o.type == "MESH" for c in o.bound_box]
        lo, hi = min(c.dot(sira) for c in ko), max(c.dot(sira) for c in ko)
        z = min(c.z for c in ko)
        d = sira * (x - lo) - Vector((0, 0, z))
        for o in yeni:
            if o.parent is None:
                o.location += d
        x += hi - lo + j.get("aralik", 0.25) * (hi - lo)
        hepsi += [o for o in yeni if o.type == "MESH"]
    for m in bpy.data.materials:
        if m.users:
            malzeme(m)
    bpy.context.view_layer.update()
    ko = [o.matrix_world @ Vector(c) for o in hepsi for c in o.bound_box]
    bak = Vector((math.sin(az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
    yan, ust = sira, bak.cross(sira)
    us = [c.dot(yan) for c in ko]
    vs = [c.dot(ust) for c in ko]
    orta = yan * (min(us) + max(us)) / 2 + ust * (min(vs) + max(vs)) / 2 + bak * (sum(c.dot(bak) for c in ko) / len(ko))
    en, boy = j.get("en", 1400), j.get("boy", 780)
    cam = bpy.data.cameras.new("c")
    cam.lens = 85
    cam.sensor_width = 36
    fov = 2 * math.atan(18 / 85)
    gen = max(max(us) - min(us), (max(vs) - min(vs)) * en / boy) * 1.12
    co = bpy.data.objects.new("c", cam)
    uz = gen / 2 / math.tan(fov / 2) + (max(c.dot(bak) for c in ko) - min(c.dot(bak) for c in ko)) / 2
    co.location = orta + bak * uz
    co.rotation_euler = (-bak).to_track_quat("-Z", "Y").to_euler()
    cam.clip_end = uz * 4
    sc.collection.objects.link(co)
    sc.camera = co
    if j.get("zemin", True):
        bpy.ops.mesh.primitive_plane_add(size=uz * 8)
        p = bpy.context.active_object
        g = bpy.data.materials.new("zemin")
        g.use_nodes = True
        q = next(n for n in g.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        q.inputs["Base Color"].default_value = (0.50, 0.49, 0.48, 1)
        q.inputs["Roughness"].default_value = 1
        p.data.materials.append(g)
    sc.render.engine = "CYCLES"
    c = bpy.context.preferences.addons["cycles"].preferences
    c.compute_device_type = "OPTIX"
    c.get_devices()
    for d in c.devices:
        d.use = d.type == "OPTIX"
    sc.cycles.device = "GPU"
    sc.cycles.samples = j.get("ornek", 48)
    sc.cycles.use_denoising = True
    sc.view_settings.view_transform = "AgX" if j.get("agx") else "Standard"
    sc.render.resolution_x, sc.render.resolution_y = en, boy
    sc.render.filepath = os.path.abspath(j["cikti"])
    bpy.ops.render.render(write_still=True)
    print("RESIM", j["cikti"], sum(len(o.data.loop_triangles) or sum(len(p.vertices) - 2 for p in o.data.polygons) for o in hepsi))


if "--" in sys.argv:
    with open(sys.argv[sys.argv.index("--") + 1], encoding="utf-8") as f:
        for j in json.load(f):
            is_(j)
