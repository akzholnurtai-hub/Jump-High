# Writes Assets/Shaders/HitFlashLit.shadergraph (Week 13, Juice Pass).
# A URP Lit Shader Graph: the normal Lit look (Base Color, Smoothness, Metallic, Emission)
# plus a hit flash:  Base Color = Lerp(BaseColor, FlashColor, FlashAmount)
#                    Emission   = EmissionColor + FlashColor * FlashAmount   (HDR, so Bloom makes it glow)
# HitFlash.cs sets _FlashAmount 1 -> 0 with a MaterialPropertyBlock when a monster is hit.
# Open the file in Unity (double click) to see / change the graph.
# Run: py -3 Tools/make_hitflash_graph.py   (from the project folder)
import json, os, uuid

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Shaders", "HitFlashLit.shadergraph")
objs = []

def oid():
    return uuid.uuid4().hex

def add(o):
    objs.append(o)
    return o

def ref(o):
    return {"m_Id": o["m_ObjectId"]}

def draw(x, y, w=160.0, h=120.0):
    return {"m_Expanded": True, "m_Position": {"serializedVersion": "2", "x": x, "y": y, "width": w, "height": h}}

def node_common(type_, name, x, y, slots, extra=None):
    o = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph." + type_, "m_ObjectId": oid(),
         "m_Group": {"m_Id": ""}, "m_Name": name, "m_DrawState": draw(x, y),
         "m_Slots": [ref(s) for s in slots], "synonyms": [], "m_Precision": 0,
         "m_PreviewExpanded": False, "m_DismissedVersion": 0, "m_PreviewMode": 0,
         "m_CustomColors": {"m_SerializableColors": []}}
    if extra:
        o.update(extra)
    return add(o)

V4ZERO = {"x": 0.0, "y": 0.0, "z": 0.0, "w": 0.0}
V3ZERO = {"x": 0.0, "y": 0.0, "z": 0.0}

def slot(type_, sid, name, out_name, slot_type, stage=3, **kw):
    o = {"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph." + type_, "m_ObjectId": oid(),
         "m_Id": sid, "m_DisplayName": name, "m_SlotType": slot_type, "m_Hidden": False,
         "m_ShaderOutputName": out_name, "m_StageCapability": stage}
    o.update(kw)
    return add(o)

def dyn_vec(sid, name, slot_type):
    return slot("DynamicVectorMaterialSlot", sid, name, name, slot_type, m_Value=dict(V4ZERO), m_DefaultValue=dict(V4ZERO))

MAT0 = {("e%d%d" % (i, j)): 0.0 for i in range(4) for j in range(4)}
MAT1 = {("e%d%d" % (i, j)): (1.0 if i == j else 0.0) for i in range(4) for j in range(4)}

def dyn_val(sid, name, slot_type):
    return slot("DynamicValueMaterialSlot", sid, name, name, slot_type, m_Value=dict(MAT0), m_DefaultValue=dict(MAT1))

# ---------------- properties ----------------
def prop_common(type_, ver, display, ref_name):
    return {"m_SGVersion": ver, "m_Type": "UnityEditor.ShaderGraph.Internal." + type_, "m_ObjectId": oid(),
            "m_Guid": {"m_GuidSerialized": str(uuid.uuid4())}, "m_Name": display,
            "m_DefaultRefNameVersion": 1, "m_RefNameGeneratedByDisplayName": display,
            "m_DefaultReferenceName": "_" + display.replace(" ", "_"), "m_OverrideReferenceName": ref_name,
            "m_GeneratePropertyBlock": True, "m_UseCustomSlotLabel": False, "m_CustomSlotLabel": "",
            "m_DismissedVersion": 0, "m_Precision": 0, "overrideHLSLDeclaration": False,
            "hlslDeclarationOverride": 0, "m_Hidden": False}

def color_prop(display, ref_name, rgba, hdr=False, main=False):
    o = prop_common("ColorShaderProperty", 3, display, ref_name)
    o.update({"m_PerRendererData": False, "m_customAttributes": [],
              "m_Value": {"r": rgba[0], "g": rgba[1], "b": rgba[2], "a": rgba[3]},
              "isMainColor": main, "m_ColorMode": 1 if hdr else 0})
    return add(o)

def slider_prop(display, ref_name, value):
    o = prop_common("Vector1ShaderProperty", 1, display, ref_name)
    o.update({"m_Value": value, "m_FloatType": 1, "m_RangeValues": {"x": 0.0, "y": 1.0}})
    return add(o)

p_base = color_prop("Base Color", "_BaseColor", (0.5, 0.5, 0.5, 1.0), main=True)
p_smooth = slider_prop("Smoothness", "_Smoothness", 0.3)
p_metal = slider_prop("Metallic", "_Metallic", 0.0)
p_emis = color_prop("Emission Color", "_EmissionColor", (0.0, 0.0, 0.0, 1.0), hdr=True)
p_fcol = color_prop("Flash Color", "_FlashColor", (2.0, 1.9, 1.7, 1.0), hdr=True)   # > 1: Bloom picks it up
p_famt = slider_prop("Flash Amount", "_FlashAmount", 0.0)

def prop_node(p, x, y):
    is_color = p["m_Type"].endswith("ColorShaderProperty")
    if is_color:
        s = slot("Vector4MaterialSlot", 0, p["m_Name"], "Out", 1, m_Value=dict(V4ZERO), m_DefaultValue=dict(V4ZERO), m_Labels=[])
    else:
        s = slot("Vector1MaterialSlot", 0, p["m_Name"], "Out", 1, m_Value=0.0, m_DefaultValue=0.0, m_Labels=[])
    return node_common("PropertyNode", "Property", x, y, [s], {"m_Property": ref(p)})

n_base = prop_node(p_base, -900.0, -200.0)
n_fcol = prop_node(p_fcol, -900.0, -60.0)
n_famt = prop_node(p_famt, -900.0, 80.0)
n_emis = prop_node(p_emis, -900.0, 260.0)
n_smooth = prop_node(p_smooth, -560.0, 420.0)
n_metal = prop_node(p_metal, -560.0, 500.0)

lerp = node_common("LerpNode", "Lerp", -560.0, -180.0,
                   [dyn_vec(0, "A", 0), dyn_vec(1, "B", 0), dyn_vec(2, "T", 0), dyn_vec(3, "Out", 1)],
                   {"synonyms": ["mix", "blend", "linear interpolate"]})
mul = node_common("MultiplyNode", "Multiply", -600.0, 60.0,
                  [dyn_val(0, "A", 0), dyn_val(1, "B", 0), dyn_val(2, "Out", 1)],
                  {"synonyms": ["multiplication", "times", "x"]})
addn = node_common("AddNode", "Add", -360.0, 160.0,
                   [dyn_vec(0, "A", 0), dyn_vec(1, "B", 0), dyn_vec(2, "Out", 1)],
                   {"synonyms": ["addition", "sum", "plus"]})

# ---------------- output blocks ----------------
def block(desc, s, y):
    return node_common("BlockNode", desc, 0.0, y, [s], {"m_SerializedDescriptor": desc, "m_PreviewExpanded": True})

def c3(name, out, color_mode, default):
    return slot("ColorRGBMaterialSlot", 0, name, out, 0, 2, m_Value=dict(V3ZERO), m_DefaultValue=dict(V3ZERO),
                m_Labels=[], m_ColorMode=color_mode,
                m_DefaultColor={"r": default, "g": default, "b": default, "a": 1.0})

v_pos = block("VertexDescription.Position", slot("PositionMaterialSlot", 0, "Position", "Position", 0, 1,
              m_Value=dict(V3ZERO), m_DefaultValue=dict(V3ZERO), m_Labels=[], m_Space=0), 0.0)
v_nrm = block("VertexDescription.Normal", slot("NormalMaterialSlot", 0, "Normal", "Normal", 0, 1,
              m_Value=dict(V3ZERO), m_DefaultValue=dict(V3ZERO), m_Labels=[], m_Space=0), 0.0)
v_tan = block("VertexDescription.Tangent", slot("TangentMaterialSlot", 0, "Tangent", "Tangent", 0, 1,
              m_Value=dict(V3ZERO), m_DefaultValue=dict(V3ZERO), m_Labels=[], m_Space=0), 0.0)
f_base = block("SurfaceDescription.BaseColor", c3("Base Color", "BaseColor", 0, 0.5), 200.0)
f_nrm = block("SurfaceDescription.NormalTS", slot("NormalMaterialSlot", 0, "Normal (Tangent Space)", "NormalTS", 0, 2,
              m_Value=dict(V3ZERO), m_DefaultValue=dict(V3ZERO), m_Labels=[], m_Space=3), 200.0)
f_met = block("SurfaceDescription.Metallic", slot("Vector1MaterialSlot", 0, "Metallic", "Metallic", 0, 2,
              m_Value=0.0, m_DefaultValue=0.0, m_Labels=[]), 200.0)
f_smo = block("SurfaceDescription.Smoothness", slot("Vector1MaterialSlot", 0, "Smoothness", "Smoothness", 0, 2,
              m_Value=0.5, m_DefaultValue=0.5, m_Labels=[]), 200.0)
f_emi = block("SurfaceDescription.Emission", c3("Emission", "Emission", 1, 0.0), 200.0)
f_occ = block("SurfaceDescription.Occlusion", slot("Vector1MaterialSlot", 0, "Ambient Occlusion", "Occlusion", 0, 2,
              m_Value=1.0, m_DefaultValue=1.0, m_Labels=[]), 200.0)

# ---------------- edges ----------------
edges = []
def edge(a, a_slot, b, b_slot):
    edges.append({"m_OutputSlot": {"m_Node": ref(a), "m_SlotId": a_slot},
                  "m_InputSlot": {"m_Node": ref(b), "m_SlotId": b_slot}})

edge(n_base, 0, lerp, 0)
edge(n_fcol, 0, lerp, 1)
edge(n_famt, 0, lerp, 2)
edge(lerp, 3, f_base, 0)
edge(n_fcol, 0, mul, 0)
edge(n_famt, 0, mul, 1)
edge(mul, 2, addn, 0)
edge(n_emis, 0, addn, 1)
edge(addn, 2, f_emi, 0)
edge(n_smooth, 0, f_smo, 0)
edge(n_metal, 0, f_met, 0)

# ---------------- target ----------------
sub = add({"m_SGVersion": 2, "m_Type": "UnityEditor.Rendering.Universal.ShaderGraph.UniversalLitSubTarget",
           "m_ObjectId": oid(), "m_WorkflowMode": 1, "m_NormalDropOffSpace": 0, "m_ClearCoat": False,
           "m_BlendModePreserveSpecular": True})
target = add({"m_SGVersion": 1, "m_Type": "UnityEditor.Rendering.Universal.ShaderGraph.UniversalTarget",
              "m_ObjectId": oid(), "m_Datas": [], "m_ActiveSubTarget": ref(sub), "m_AllowMaterialOverride": False,
              "m_SurfaceType": 0, "m_ZTestMode": 4, "m_ZWriteControl": 0, "m_AlphaMode": 0, "m_RenderFace": 2,
              "m_AlphaClip": False, "m_CastShadows": True, "m_ReceiveShadows": True, "m_DisableTint": False,
              "m_AdditionalMotionVectorMode": 0, "m_AlembicMotionVectors": False, "m_SupportsLODCrossFade": False,
              "m_CustomEditorGUI": "", "m_SupportVFX": False})

props = [p_base, p_smooth, p_metal, p_emis, p_fcol, p_famt]
cat = add({"m_SGVersion": 0, "m_Type": "UnityEditor.ShaderGraph.CategoryData", "m_ObjectId": oid(),
           "m_Name": "", "m_ChildObjectList": [ref(p) for p in props]})

nodes = [v_pos, v_nrm, v_tan, f_base, f_nrm, f_met, f_smo, f_emi, f_occ,
         n_base, n_fcol, n_famt, n_emis, n_smooth, n_metal, lerp, mul, addn]

graph = {"m_SGVersion": 3, "m_Type": "UnityEditor.ShaderGraph.GraphData", "m_ObjectId": oid(),
         "m_Properties": [ref(p) for p in props], "m_Keywords": [], "m_Dropdowns": [],
         "m_CategoryData": [ref(cat)], "m_Nodes": [ref(n) for n in nodes],
         "m_GroupDatas": [], "m_StickyNoteDatas": [], "m_Edges": edges,
         "m_VertexContext": {"m_Position": {"x": 0.0, "y": 0.0}, "m_Blocks": [ref(v_pos), ref(v_nrm), ref(v_tan)]},
         "m_FragmentContext": {"m_Position": {"x": 0.0, "y": 200.0},
                               "m_Blocks": [ref(f_base), ref(f_nrm), ref(f_met), ref(f_smo), ref(f_emi), ref(f_occ)]},
         "m_PreviewData": {"serializedMesh": {"m_SerializedMesh": "{\"mesh\":{\"instanceID\":0}}", "m_Guid": ""},
                           "preventRotation": False},
         "m_Path": "Shader Graphs", "m_GraphPrecision": 1, "m_PreviewMode": 2, "m_OutputNode": {"m_Id": ""},
         "m_SubDatas": [], "m_ActiveTargets": [ref(target)]}

os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "w", encoding="utf-8", newline="\n") as f:
    f.write(json.dumps(graph, indent=4))
    for o in objs:
        f.write("\n\n" + json.dumps(o, indent=4))
    f.write("\n\n")
print("wrote", os.path.abspath(OUT))
